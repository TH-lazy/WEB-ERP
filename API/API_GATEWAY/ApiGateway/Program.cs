using System.Collections.Concurrent;
using System.Threading.RateLimiting;
using ERP.BuildingBlocks.Caching;
using ERP.BuildingBlocks.Middleware;
using ERP.BuildingBlocks.Observability;
using ERP.BuildingBlocks.Security;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddErpDistributedCache(builder.Configuration);
builder.Services.AddErpObservability(builder.Configuration, "erp-api-gateway");
builder.Services.AddErpForwardedHeaders(builder.Configuration, trustLoopbackProxyByDefault: false);

builder.Services.AddHttpClient("Proxy", client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
});

var configuredOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
var allowedOriginSet = new HashSet<string>(configuredOrigins, StringComparer.OrdinalIgnoreCase);

builder.Services.AddCors(o => o.AddPolicy("AllowFrontend", p =>
    p.SetIsOriginAllowed(origin =>
        allowedOriginSet.Contains(origin)
        || (Uri.TryCreate(origin, UriKind.Absolute, out var uri)
            && (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                || uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)
                || uri.Host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase)
                || uri.Host.EndsWith(".erp-elite.vn", StringComparison.OrdinalIgnoreCase))))
     .AllowAnyHeader()
     .AllowAnyMethod()
     .WithExposedHeaders("X-Total-Count", "X-Page", "X-Page-Size", "X-Total-Pages", "X-Correlation-Id", "X-Upstream-Node", "X-License-Status", "X-Admin-Ux-Mode")));

// Rate Limiting đa tầng theo IP thực (hỗ trợ CF-Connecting-IP / X-Forwarded-For sau Reverse Proxy)
var generalLimit = builder.Configuration.GetValue("RateLimiting:PermitLimitPerMinute", 240);
var authenticatedGeneralLimit = builder.Configuration.GetValue("RateLimiting:AuthenticatedPermitLimitPerMinute", 900);
var authLimit = builder.Configuration.GetValue("RateLimiting:AuthLoginPermitLimitPerMinute", 20);
var registerLimit = builder.Configuration.GetValue("RateLimiting:RegisterCustomerPermitLimitPerMinute", 5);
var orderCreateLimit = builder.Configuration.GetValue("RateLimiting:OrderCreatePermitLimitPerMinute", 30);
var qrMenuLimit = builder.Configuration.GetValue("RateLimiting:QrMenuPermitLimitPerMinute", 30);

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (ctx, token) =>
    {
        ctx.HttpContext.Response.ContentType = "application/json";
        await ctx.HttpContext.Response.WriteAsJsonAsync(new
        {
            success = false,
            errorCode = "ERR_RATE_LIMIT",
            message = "Quá nhiều yêu cầu trong thời gian ngắn. Vui lòng thử lại sau ít giây."
        }, token);
    };

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
    {
        // DEF-V17-005 & IMP-SEC-004: Tuyệt đối chỉ dùng ClientIpResolver (chống spoof CF-Connecting-IP / X-Forwarded-For)
        var ip = ClientIpResolver.Resolve(ctx);

        var isAuthLogin = ctx.Request.Path.StartsWithSegments("/api/auth/login", StringComparison.OrdinalIgnoreCase);
        var isRegister = ctx.Request.Path.StartsWithSegments("/api/auth/register-customer", StringComparison.OrdinalIgnoreCase);
        var isOrderPost = HttpMethods.IsPost(ctx.Request.Method) && ctx.Request.Path.Equals("/api/orders", StringComparison.OrdinalIgnoreCase);
        var isQrMenu = ctx.Request.Path.StartsWithSegments("/api/public/qr-menu", StringComparison.OrdinalIgnoreCase);

        var hasBearerAuth = ctx.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase);

        var (key, limit) = isRegister
            ? ($"reg:{ip}", registerLimit)
            : isAuthLogin
                ? ($"auth:{ip}", authLimit)
                : isOrderPost
                    ? ($"ord:{ip}", orderCreateLimit)
                    : isQrMenu
                        ? ($"qr:{ip}", qrMenuLimit)
                        : hasBearerAuth
                            ? ($"api-auth:{ip}", authenticatedGeneralLimit)
                            : ($"api:{ip}", generalLimit);

        return RateLimitPartition.GetSlidingWindowLimiter(key, _ => new SlidingWindowRateLimiterOptions
        {
            PermitLimit = limit,
            Window = TimeSpan.FromMinutes(1),
            SegmentsPerWindow = 4,
            QueueLimit = 0
        });
    });
});

// Nạp cấu hình Cluster cho Round-Robin Load Balancer kèm Passive Health Failover
var clusters = new Dictionary<string, ClusterConfig>(StringComparer.OrdinalIgnoreCase);
builder.Configuration.GetSection("Clusters").Bind(clusters);

var roundRobinCounters = new ConcurrentDictionary<string, int>(StringComparer.OrdinalIgnoreCase);
var unhealthyNodes = new ConcurrentDictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

var app = builder.Build();
app.UseForwardedHeaders();
app.UseErpMetrics("api-gateway");
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();

// OWASP Security Headers cho toàn bộ response đi qua Gateway
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["X-Frame-Options"] = "DENY";
    ctx.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    ctx.Response.Headers["Permissions-Policy"] = "geolocation=(), microphone=()";
    await next();
});

app.UseCors("AllowFrontend");
app.UseRateLimiter();
app.UseMiddleware<RedisTenantRateLimiterMiddleware>();

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "ERP-ELITE API Gateway (Round-Robin LB + Rate Limiter + CorrelationId)",
    timestampUtc = DateTime.UtcNow,
    clusters = clusters.ToDictionary(
        kv => kv.Key,
        kv => new
        {
            prefixes = kv.Value.Prefixes,
            destinations = kv.Value.Destinations,
            unhealthy = kv.Value.Destinations.Where(d => unhealthyNodes.TryGetValue(d, out var until) && until > DateTime.UtcNow).ToArray()
        })
}));

app.Map("/{**catchAll}", async (HttpContext ctx, IHttpClientFactory factory) =>
{
    var path = ctx.Request.Path.Value ?? "/";

    // Chặn tuyệt đối truy cập từ bên ngoài vào các endpoint Internal Event Bridge qua Gateway
    if (path.StartsWith("/api/events", StringComparison.OrdinalIgnoreCase)
        || path.Contains("/events/", StringComparison.OrdinalIgnoreCase)
        || path.EndsWith("/events", StringComparison.OrdinalIgnoreCase))
    {
        ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
        await ctx.Response.WriteAsJsonAsync(new { success = false, errorCode = "ERR_INTERNAL_ROUTE_BLOCKED", message = "Endpoint sự kiện nội bộ không cho phép truy cập qua API Gateway công khai." });
        return;
    }

    var matched = clusters.FirstOrDefault(c =>
        c.Value.Prefixes.Any(pref => path.StartsWith(pref, StringComparison.OrdinalIgnoreCase)));

    if (matched.Value == null || matched.Value.Destinations.Count == 0)
    {
        ctx.Response.StatusCode = StatusCodes.Status404NotFound;
        await ctx.Response.WriteAsJsonAsync(new { success = false, message = $"Gateway không tìm thấy route cho '{path}'." });
        return;
    }

    // Chống OOM DoS: giới hạn kích thước request body tối đa 15MB khi buffer failover
    const long maxGatewayBodyBytes = 15 * 1024 * 1024;
    if (ctx.Request.ContentLength.HasValue && ctx.Request.ContentLength.Value > maxGatewayBodyBytes)
    {
        ctx.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
        await ctx.Response.WriteAsJsonAsync(new { success = false, errorCode = "ERR_PAYLOAD_TOO_LARGE", message = "Kích thước dữ liệu gửi lên vượt quá giới hạn 15 MB của API Gateway." });
        return;
    }

    // Round-Robin chọn node khỏe mạnh; nếu node vừa lỗi < 20s sẽ tự failover sang node kế tiếp
    var allNodes = matched.Value.Destinations.Where(d => !string.IsNullOrWhiteSpace(d)).ToList();
    if (allNodes.Count == 0)
    {
        ctx.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        await ctx.Response.WriteAsJsonAsync(new { success = false, errorCode = "ERR_UPSTREAM_UNAVAILABLE", message = $"Cụm dịch vụ '{matched.Key}' chưa có destination hợp lệ." });
        return;
    }
    var healthyNodes = allNodes.Where(d => !unhealthyNodes.TryGetValue(d, out var until) || until <= DateTime.UtcNow).ToList();
    var candidates = healthyNodes.Count > 0 ? healthyNodes : allNodes;

    var counter = roundRobinCounters.AddOrUpdate(matched.Key, 0, (_, prev) => unchecked(prev + 1));
    var startIdx = (int)((uint)counter % (uint)candidates.Count);
    var client = factory.CreateClient("Proxy");
    var logger = ctx.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("ApiGateway");

    HttpResponseMessage? proxyRes = null;
    string? usedNode = null;
    Exception? lastEx = null;
    var timedOut = false;

    // Buffer request body có kiểm soát giới hạn 15MB cho cả Transfer-Encoding: chunked
    byte[]? bodyBytes = null;
    if (ctx.Request.ContentLength > 0 || ctx.Request.Headers.ContainsKey("Transfer-Encoding"))
    {
        try
        {
            using var ms = new MemoryStream();
            var buf = new byte[81920];
            long totalRead = 0;
            int read;
            while ((read = await ctx.Request.Body.ReadAsync(buf.AsMemory(0, buf.Length), ctx.RequestAborted)) > 0)
            {
                totalRead += read;
                if (totalRead > maxGatewayBodyBytes)
                {
                    ctx.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
                    await ctx.Response.WriteAsJsonAsync(new
                    {
                        success = false,
                        errorCode = "ERR_PAYLOAD_TOO_LARGE",
                        message = "Kích thước dữ liệu gửi lên vượt quá giới hạn 15 MB của API Gateway."
                    });
                    return;
                }
                ms.Write(buf, 0, read);
            }
            bodyBytes = ms.ToArray();
        }
        catch (OperationCanceledException) when (ctx.RequestAborted.IsCancellationRequested)
        {
            return;
        }
        catch (BadHttpRequestException ex)
        {
            var code = ex.StatusCode is >= 400 and < 500 ? ex.StatusCode : StatusCodes.Status400BadRequest;
            ctx.Response.StatusCode = code;
            await ctx.Response.WriteAsJsonAsync(new
            {
                success = false,
                errorCode = code == StatusCodes.Status413PayloadTooLarge ? "ERR_PAYLOAD_TOO_LARGE" : "ERR_VALIDATION",
                message = "Dữ liệu request gửi tới API Gateway không hợp lệ hoặc vượt giới hạn."
            });
            return;
        }
        catch (IOException ex)
        {
            logger.LogWarning(ex, "Client disconnected while reading request body at Gateway (Path={Path})", path);
            return;
        }
    }

    var uriPath = ctx.Request.Path.ToUriComponent();
    for (var attempt = 0; attempt < candidates.Count; attempt++)
    {
        var node = candidates[(startIdx + attempt) % candidates.Count];
        if (!Uri.TryCreate($"{node.TrimEnd('/')}{uriPath}{ctx.Request.QueryString}", UriKind.Absolute, out var targetUri))
        {
            lastEx = new UriFormatException($"Destination URI không hợp lệ: '{node}'");
            unhealthyNodes[node] = DateTime.UtcNow.AddSeconds(20);
            continue;
        }

        using var proxyReq = new HttpRequestMessage(new HttpMethod(ctx.Request.Method), targetUri);

        if (bodyBytes != null)
        {
            proxyReq.Content = new ByteArrayContent(bodyBytes);
            if (!string.IsNullOrEmpty(ctx.Request.ContentType))
                proxyReq.Content.Headers.TryAddWithoutValidation("Content-Type", ctx.Request.ContentType);
        }

        foreach (var header in ctx.Request.Headers)
        {
            if (header.Key.Equals("Host", StringComparison.OrdinalIgnoreCase) ||
                header.Key.Equals("Content-Type", StringComparison.OrdinalIgnoreCase) ||
                header.Key.Equals("Content-Length", StringComparison.OrdinalIgnoreCase) ||
                header.Key.Equals("CF-Connecting-IP", StringComparison.OrdinalIgnoreCase) ||
                header.Key.Equals("X-Forwarded-For", StringComparison.OrdinalIgnoreCase))
                continue;
            proxyReq.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray());
        }

        // DEF-V17-005: Chuyển tiếp duy nhất IP client đã xác thực bởi Gateway xuống downstream (loại bỏ header spoof từ client)
        var verifiedClientIp = ClientIpResolver.Resolve(ctx);
        if (!string.IsNullOrWhiteSpace(verifiedClientIp) && !string.Equals(verifiedClientIp, "unknown", StringComparison.OrdinalIgnoreCase))
        {
            proxyReq.Headers.TryAddWithoutValidation("X-Forwarded-For", verifiedClientIp);
        }

        // Luôn chuyển tiếp X-Correlation-Id xuống downstream service
        var cid = ctx.Items[CorrelationIdMiddleware.HeaderName]?.ToString();
        if (!string.IsNullOrEmpty(cid))
        {
            proxyReq.Headers.Remove(CorrelationIdMiddleware.HeaderName);
            proxyReq.Headers.TryAddWithoutValidation(CorrelationIdMiddleware.HeaderName, cid);
        }

        try
        {
            proxyRes = await client.SendAsync(proxyReq, HttpCompletionOption.ResponseHeadersRead, ctx.RequestAborted);
            usedNode = node;
            unhealthyNodes.TryRemove(node, out _);
            break;
        }
        catch (OperationCanceledException) when (ctx.RequestAborted.IsCancellationRequested)
        {
            return;
        }
        catch (TaskCanceledException ex)
        {
            lastEx = ex;
            timedOut = true;
            unhealthyNodes[node] = DateTime.UtcNow.AddSeconds(20);
            logger.LogWarning(ex, "Upstream timeout on node {Node} for {Path}", node, path);
        }
        catch (HttpRequestException ex)
        {
            lastEx = ex;
            unhealthyNodes[node] = DateTime.UtcNow.AddSeconds(20); // Passive Health Circuit 20s
        }
    }

    if (proxyRes == null)
    {
        ctx.Response.StatusCode = timedOut ? StatusCodes.Status504GatewayTimeout : StatusCodes.Status503ServiceUnavailable;
        await ctx.Response.WriteAsJsonAsync(new
        {
            success = false,
            errorCode = timedOut ? "ERR_UPSTREAM_TIMEOUT" : "ERR_UPSTREAM_UNAVAILABLE",
            message = timedOut
                ? $"Dịch vụ downstream '{matched.Key}' quá thời gian phản hồi."
                : $"Dịch vụ downstream '{matched.Key}' tạm thời không phản hồi: {lastEx?.Message}"
        });
        return;
    }

    using (proxyRes)
    {
        ctx.Response.StatusCode = (int)proxyRes.StatusCode;
        foreach (var h in proxyRes.Headers)
            ctx.Response.Headers[h.Key] = h.Value.ToArray();
        foreach (var h in proxyRes.Content.Headers)
            ctx.Response.Headers[h.Key] = h.Value.ToArray();
        ctx.Response.Headers.Remove("transfer-encoding");
        if (usedNode != null)
            ctx.Response.Headers["X-Upstream-Node"] = usedNode;

        try
        {
            await proxyRes.Content.CopyToAsync(ctx.Response.Body, ctx.RequestAborted);
        }
        catch (OperationCanceledException) when (ctx.RequestAborted.IsCancellationRequested)
        {
            logger.LogDebug("Client aborted while streaming proxy response (Path={Path})", path);
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or TaskCanceledException)
        {
            if (usedNode != null)
                unhealthyNodes[usedNode] = DateTime.UtcNow.AddSeconds(20);
            logger.LogWarning(ex, "Upstream stream interrupted from {Node} (Path={Path})", usedNode, path);
            if (!ctx.Response.HasStarted)
            {
                ctx.Response.Clear();
                ctx.Response.StatusCode = ex is TaskCanceledException
                    ? StatusCodes.Status504GatewayTimeout
                    : StatusCodes.Status502BadGateway;
                await ctx.Response.WriteAsJsonAsync(new
                {
                    success = false,
                    errorCode = ex is TaskCanceledException ? "ERR_UPSTREAM_TIMEOUT" : "ERR_UPSTREAM_STREAM",
                    message = $"Kết nối truyền tải dữ liệu từ '{matched.Key}' bị gián đoạn."
                });
            }
            else
            {
                ctx.Abort();
            }
        }
    }
});

app.Run();

sealed class ClusterConfig
{
    public List<string> Prefixes { get; set; } = new();
    public List<string> Destinations { get; set; } = new();
}
