using ERP.BuildingBlocks.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ERP.BuildingBlocks.Middleware
{
    /// <summary>
    /// Middleware tạo/kế thừa X-Correlation-Id cho mọi HTTP request để truy vết tập trung xuyên Microservices.
    /// </summary>
    public class CorrelationIdMiddleware
    {
        public const string HeaderName = "X-Correlation-Id";
        private readonly RequestDelegate _next;
        private readonly ILogger<CorrelationIdMiddleware> _logger;

        public CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public static string SanitizeOrCreate(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return Guid.NewGuid().ToString("N");

            var trimmed = raw.Trim();
            if (trimmed.Length > 64)
                return Guid.NewGuid().ToString("N");

            foreach (var ch in trimmed)
            {
                if (!((ch >= 'A' && ch <= 'Z') || (ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9') || ch is '-' or '_' or '.'))
                    return Guid.NewGuid().ToString("N");
            }
            return trimmed;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var raw = context.Request.Headers.TryGetValue(HeaderName, out var existing) ? existing.ToString() : null;
            var correlationId = SanitizeOrCreate(raw);

            context.Items[HeaderName] = correlationId;
            context.TraceIdentifier = correlationId;
            context.Response.OnStarting(() =>
            {
                context.Response.Headers[HeaderName] = correlationId;
                return Task.CompletedTask;
            });

            using (_logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
            {
                await _next(context);
            }
        }
    }

    /// <summary>
    /// DelegatingHandler tự động chuyển tiếp X-Correlation-Id khi service này gọi HTTP sang service khác (Saga).
    /// </summary>
    public class CorrelationIdDelegatingHandler : DelegatingHandler
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration _configuration;

        public CorrelationIdDelegatingHandler(IHttpContextAccessor httpContextAccessor, IConfiguration configuration)
        {
            _httpContextAccessor = httpContextAccessor;
            _configuration = configuration;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var http = _httpContextAccessor.HttpContext;
            var cid = http?.Items[CorrelationIdMiddleware.HeaderName]?.ToString() ?? Guid.NewGuid().ToString("N");
            if (!request.Headers.Contains(CorrelationIdMiddleware.HeaderName))
                request.Headers.TryAddWithoutValidation(CorrelationIdMiddleware.HeaderName, cid);

            var hasForwardedAuth = false;
            if (http != null)
            {
                if (http.Request.Headers.TryGetValue("Authorization", out var auth) && !string.IsNullOrWhiteSpace(auth))
                {
                    if (!request.Headers.Contains("Authorization"))
                        request.Headers.TryAddWithoutValidation("Authorization", auth.ToString());
                    hasForwardedAuth = true;
                }

                if (http.Request.Headers.TryGetValue("X-Organization-Id", out var org) && !request.Headers.Contains("X-Organization-Id"))
                    request.Headers.TryAddWithoutValidation("X-Organization-Id", org.ToString());

                if (http.Request.Headers.TryGetValue("X-Branch-Code", out var branch) && !request.Headers.Contains("X-Branch-Code"))
                    request.Headers.TryAddWithoutValidation("X-Branch-Code", branch.ToString());
            }

            // Khi chạy từ Background Worker (không có HttpContext) hoặc nội bộ không có user token -> tự cấp System Service JWT ngắn hạn
            if (!hasForwardedAuth && !request.Headers.Contains("Authorization"))
            {
                var sysJwt = InternalServiceTokenHelper.GenerateSystemToken(_configuration);
                request.Headers.TryAddWithoutValidation("Authorization", $"Bearer {sysJwt}");
            }

            return base.SendAsync(request, cancellationToken);
        }
    }

    /// <summary>
    /// DelegatingHandler cho các lời gọi Saga nội bộ Service-to-Service (VD: OrderService -> InventoryService/ProductService/SettingsService).
    /// Luôn chuyển tiếp X-Correlation-Id, X-Organization-Id, X-Branch-Code để giữ cô lập Tenant,
    /// nhưng xác thực bằng System Service JWT (Least Privilege) thay vì JWT của user cuối để tránh 403 ngầm với SALE_STAFF/CUSTOMER (DEF-V7-003).
    /// </summary>
    public class InternalSystemAuthDelegatingHandler : DelegatingHandler
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IConfiguration _configuration;
        private readonly string _serviceClientName;

        public InternalSystemAuthDelegatingHandler(
            IHttpContextAccessor httpContextAccessor,
            IConfiguration configuration,
            string serviceClientName = "order-saga")
        {
            _httpContextAccessor = httpContextAccessor;
            _configuration = configuration;
            _serviceClientName = serviceClientName;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var http = _httpContextAccessor.HttpContext;
            var cid = http?.Items[CorrelationIdMiddleware.HeaderName]?.ToString() ?? Guid.NewGuid().ToString("N");
            if (!request.Headers.Contains(CorrelationIdMiddleware.HeaderName))
                request.Headers.TryAddWithoutValidation(CorrelationIdMiddleware.HeaderName, cid);

            if (http != null)
            {
                if (http.Request.Headers.TryGetValue("X-Organization-Id", out var org) && !string.IsNullOrWhiteSpace(org) && !request.Headers.Contains("X-Organization-Id"))
                    request.Headers.TryAddWithoutValidation("X-Organization-Id", org.ToString());

                if (http.Request.Headers.TryGetValue("X-Branch-Code", out var branch) && !string.IsNullOrWhiteSpace(branch) && !request.Headers.Contains("X-Branch-Code"))
                    request.Headers.TryAddWithoutValidation("X-Branch-Code", branch.ToString());
            }

            var sysJwt = InternalServiceTokenHelper.GenerateSystemToken(_configuration, _serviceClientName);
            request.Headers.Remove("Authorization");
            request.Headers.TryAddWithoutValidation("Authorization", $"Bearer {sysJwt}");

            return base.SendAsync(request, cancellationToken);
        }
    }
}
