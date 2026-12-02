using System.Collections.Concurrent;
using System.Threading.RateLimiting;
using ERP.BuildingBlocks.Middleware;
using ERP.BuildingBlocks.Observability;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpClient("Proxy", client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddCors(o => o.AddPolicy("AllowFrontend", p =>
    p.SetIsOriginAllowed(origin =>
        Uri.TryCreate(origin, UriKind.Absolute, out var uri)
        && (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)))
     .AllowAnyHeader()
     .AllowAnyMethod()
     .WithExposedHeaders("X-Total-Count", "X-Page", "X-Page-Size", "X-Total-Pages", "X-Correlation-Id", "X-Upstream-Node")));

// Rate Limiting (Sliding Window theo IP) bảo vệ toàn cụm Microservices
var generalLimit = builder.Configuration.GetValue("RateLimiting:PermitLimitPerMinute", 180);
var authLimit = builder.Configuration.GetValue("RateLimiting:AuthLoginPermitLimitPerMinute", 20);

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
        var ip = ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var isAuthLogin = ctx.Request.Path.StartsWithSegments("/api/auth/login", StringComparison.OrdinalIgnoreCase);
        var key = isAuthLogin ? $"auth:{ip}" : $"api:{ip}";
        var limit = isAuthLogin ? authLimit : generalLimit;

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
    var allNodes = matched.Value.Destinations;
    var healthyNodes = allNodes.Where(d => !unhealthyNodes.TryGetValue(d, out var until) || until <= DateTime.UtcNow).ToList();
    var candidates = healthyNodes.Count > 0 ? healthyNodes : allNodes;

    var startIdx = Math.Abs(roundRobinCounters.AddOrUpdate(matched.Key, 0, (_, prev) => unchecked(prev + 1))) % candidates.Count;
    var client = factory.CreateClient("Proxy");

    HttpResponseMessage? proxyRes = null;
    string? usedNode = null;
    Exception? lastEx = null;

    // Buffer request body nếu có nhiều node để hỗ trợ failover retry an toàn
    byte[]? bodyBytes = null;
    if (ctx.Request.ContentLength > 0 || ctx.Request.Headers.ContainsKey("Transfer-Encoding"))
    {
        using var ms = new MemoryStream();
        await ctx.Request.Body.CopyToAsync(ms, ctx.RequestAborted);
        bodyBytes = ms.ToArray();
    }

    for (var attempt = 0; attempt < candidates.Count; attempt++)
    {
        var node = candidates[(startIdx + attempt) % candidates.Count];
        var targetUri = new Uri($"{node.TrimEnd('/')}{path}{ctx.Request.QueryString}");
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
                header.Key.Equals("Content-Length", StringComparison.OrdinalIgnoreCase))
                continue;
            proxyReq.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray());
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
        catch (HttpRequestException ex)
        {
            lastEx = ex;
            unhealthyNodes[node] = DateTime.UtcNow.AddSeconds(20); // Passive Health Circuit 20s
        }
    }

    if (proxyRes == null)
    {
        ctx.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        await ctx.Response.WriteAsJsonAsync(new
        {
            success = false,
            errorCode = "ERR_UPSTREAM_UNAVAILABLE",
            message = $"Dịch vụ downstream '{matched.Key}' tạm thời không phản hồi: {lastEx?.Message}"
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

        await proxyRes.Content.CopyToAsync(ctx.Response.Body, ctx.RequestAborted);
    }
});

app.Run();

sealed class ClusterConfig
{
    public List<string> Prefixes { get; set; } = new();
    public List<string> Destinations { get; set; } = new();
}
