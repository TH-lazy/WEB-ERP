using System.Net.Http.Json;
using System.Text.Json;
using ERP.BuildingBlocks.Caching;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ERP.BuildingBlocks.Tenancy
{
    /// <summary>
    /// Đánh dấu Controller/Action yêu cầu 1 tính năng/module cụ thể trong gói SaaS License của doanh nghiệp.
    /// Ví dụ: [RequireFeature("MODULE_POS_TRADING_GRID")], [RequireFeature("MODULE_FNB_BOM")].
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public sealed class RequireFeatureAttribute : Attribute
    {
        public string FeatureCode { get; }

        public RequireFeatureAttribute(string featureCode)
        {
            FeatureCode = featureCode;
        }
    }

    public sealed class LicenseEntitlementSnapshot
    {
        public Guid OrganizationId { get; set; }
        public string PlanCode { get; set; } = "STARTER";
        public string EffectiveStatus { get; set; } = "ACTIVE";
        public string AccessMode { get; set; } = "FULL"; // FULL | GRACE_WARNING | READ_ONLY | LOCKED
        public string AdminUxMode { get; set; } = "FULL_ERP"; // LITE_CATALOG | RETAIL_STANDARD | FULL_ERP
        public DateTime ExpiresAtUtc { get; set; }
        public int DaysRemaining { get; set; }
        public Dictionary<string, bool> Features { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        public bool IsBlocked =>
            string.Equals(AccessMode, "LOCKED", StringComparison.OrdinalIgnoreCase)
            || string.Equals(EffectiveStatus, "SUSPENDED", StringComparison.OrdinalIgnoreCase)
            || string.Equals(EffectiveStatus, "REVOKED", StringComparison.OrdinalIgnoreCase)
            || string.Equals(EffectiveStatus, "EXPIRED", StringComparison.OrdinalIgnoreCase);

        public bool IsReadOnly =>
            string.Equals(AccessMode, "READ_ONLY", StringComparison.OrdinalIgnoreCase)
            || string.Equals(EffectiveStatus, "READ_ONLY", StringComparison.OrdinalIgnoreCase);

        public bool IsGracePeriod =>
            string.Equals(AccessMode, "GRACE_WARNING", StringComparison.OrdinalIgnoreCase)
            || string.Equals(EffectiveStatus, "GRACE_PERIOD", StringComparison.OrdinalIgnoreCase);

        public bool IsFeatureEnabled(string featureCode)
            => Features.TryGetValue(featureCode, out var enabled) && enabled;
    }

    /// <summary>
    /// Middleware kiểm soát hiệu lực SaaS License & Feature Gating tại Runtime (V12.0).
    /// - Chặn HTTP 402 khi License EXPIRED / SUSPENDED / REVOKED.
    /// - Chặn HTTP 403 khi gọi endpoint gắn [RequireFeature(...)] không có trong gói License.
    /// - Cache 60 giây theo OrganizationId để giữ độ trễ < 1ms trên hot path.
    /// </summary>
    public sealed class LicenseGuardMiddleware
    {
        private static readonly string[] BypassPrefixes =
        {
            "/health", "/metrics", "/swagger", "/.well-known",
            "/api/auth", "/api/tenants/resolve", "/api/organizations",
            "/api/subscriptions/plans", "/api/licenses/me",
            "/api/platform", "/api/internal",
            "/api/storefronts/public", "/api/inquiries/public"
        };

        private readonly RequestDelegate _next;
        private readonly IConfiguration _config;
        private readonly IHttpClientFactory? _httpFactory;
        private readonly IAppCacheService? _cache;
        private readonly ILogger<LicenseGuardMiddleware>? _logger;

        public LicenseGuardMiddleware(
            RequestDelegate next,
            IConfiguration config,
            IHttpClientFactory? httpFactory = null,
            IAppCacheService? cache = null,
            ILogger<LicenseGuardMiddleware>? logger = null)
        {
            _next = next;
            _config = config;
            _httpFactory = httpFactory;
            _cache = cache;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context, TenantContext tenant)
        {
            var path = context.Request.Path.Value ?? string.Empty;
            if (BypassPrefixes.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
            {
                await _next(context);
                return;
            }

            if (tenant.IsPlatformAdmin || tenant.IsSystemBypass || !tenant.OrganizationId.HasValue || tenant.OrganizationId.Value == Guid.Empty)
            {
                await _next(context);
                return;
            }

            // Chỉ áp đặt cứng nếu bật cấu hình Licensing:Enabled (mặc định true)
            if (!_config.GetValue("Licensing:Enabled", true))
            {
                await _next(context);
                return;
            }

            var snapshot = await GetEntitlementSnapshotAsync(tenant.OrganizationId.Value, context.RequestAborted);
            if (snapshot == null)
            {
                var failClosed = _config.GetValue("Licensing:FailClosedOnPlatformError", false);
                if (failClosed)
                {
                    context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                    await context.Response.WriteAsJsonAsync(
                        ApiResponse<object>.Fail("Không thể xác thực trạng thái gói License với PlatformService.", "ERR_LICENSE_SERVICE_UNAVAILABLE"));
                    return;
                }

                await _next(context);
                return;
            }

            if (!string.IsNullOrWhiteSpace(snapshot.AdminUxMode))
                context.Response.Headers["X-Admin-Ux-Mode"] = snapshot.AdminUxMode;

            if (snapshot.IsBlocked)
            {
                context.Response.StatusCode = StatusCodes.Status402PaymentRequired;
                await context.Response.WriteAsJsonAsync(
                    ApiResponse<object>.Fail(
                        $"Gói License ({snapshot.PlanCode}) của doanh nghiệp đang ở trạng thái {snapshot.EffectiveStatus}. Vui lòng liên hệ quản trị nền tảng để gia hạn.",
                        "ERR_LICENSE_EXPIRED"));
                return;
            }

            if (snapshot.IsReadOnly)
            {
                context.Response.Headers["X-License-Status"] = "READ_ONLY";
                context.Response.Headers["X-License-Days-Remaining"] = snapshot.DaysRemaining.ToString();
                var method = context.Request.Method;
                var isReadMethod = HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method);
                var isExportEndpoint = path.Contains("/export", StringComparison.OrdinalIgnoreCase);
                if (!isReadMethod && !isExportEndpoint)
                {
                    context.Response.StatusCode = StatusCodes.Status402PaymentRequired;
                    await context.Response.WriteAsJsonAsync(
                        ApiResponse<object>.Fail(
                            $"Gói License ({snapshot.PlanCode}) đã hết thời gian ân hạn và đang ở chế độ Chỉ đọc (Read-Only). Bạn chỉ có thể xem và xuất dữ liệu; vui lòng gia hạn để tiếp tục ghi/bán hàng.",
                            "ERR_LICENSE_READ_ONLY"));
                    return;
                }
            }
            else if (snapshot.IsGracePeriod)
            {
                context.Response.Headers["X-License-Status"] = "GRACE_PERIOD";
                context.Response.Headers["X-License-Days-Remaining"] = snapshot.DaysRemaining.ToString();
            }
            else if (snapshot.DaysRemaining <= 15)
            {
                context.Response.Headers["X-License-Warning"] = "EXPIRING_SOON";
                context.Response.Headers["X-License-Days-Remaining"] = snapshot.DaysRemaining.ToString();
            }

            var endpoint = context.GetEndpoint();
            var requiredFeatures = endpoint?.Metadata.GetOrderedMetadata<RequireFeatureAttribute>();
            if (requiredFeatures != null && requiredFeatures.Count > 0)
            {
                foreach (var req in requiredFeatures)
                {
                    if (!snapshot.IsFeatureEnabled(req.FeatureCode))
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        await context.Response.WriteAsJsonAsync(
                            ApiResponse<object>.Fail(
                                $"Tính năng '{req.FeatureCode}' không nằm trong gói License '{snapshot.PlanCode}' hiện tại. Vui lòng nâng cấp gói.",
                                "ERR_FEATURE_NOT_IN_PLAN"));
                        return;
                    }
                }
            }

            await _next(context);
        }

        private async Task<LicenseEntitlementSnapshot?> GetEntitlementSnapshotAsync(Guid orgId, CancellationToken ct)
        {
            var cacheKey = $"lic:entitlements:{orgId:N}";
            if (_cache != null)
            {
                var cached = await _cache.GetAsync<LicenseEntitlementSnapshot>(cacheKey);
                if (cached != null) return cached;
            }

            var platformUrl = _config["Services:PlatformServiceUrl"]
                ?? _config["Services:PlatformBaseUrl"]
                ?? "http://localhost:5107";
            try
            {
                using var client = _httpFactory != null ? _httpFactory.CreateClient() : new HttpClient();
                client.Timeout = TimeSpan.FromSeconds(3);
                using var req = new HttpRequestMessage(HttpMethod.Get, $"{platformUrl.TrimEnd('/')}/api/internal/licenses/{orgId}");
                req.Headers.TryAddWithoutValidation(InternalServiceKeyGuard.HeaderName, InternalServiceKeyGuard.ResolveExpectedKey(_config));
                using var res = await client.SendAsync(req, ct);
                if (!res.IsSuccessStatusCode) return null;

                using var doc = await JsonDocument.ParseAsync(await res.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
                if (!doc.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Object)
                    return null;

                var snap = new LicenseEntitlementSnapshot
                {
                    OrganizationId = orgId,
                    PlanCode = data.TryGetProperty("planCode", out var pc) ? pc.GetString() ?? "STARTER" : "STARTER",
                    EffectiveStatus = data.TryGetProperty("effectiveStatus", out var st) ? st.GetString() ?? "ACTIVE" : "ACTIVE",
                    AccessMode = data.TryGetProperty("accessMode", out var am) ? am.GetString() ?? "FULL" : "FULL",
                    AdminUxMode = data.TryGetProperty("adminUxMode", out var ux) ? ux.GetString() ?? "FULL_ERP" : "FULL_ERP",
                    DaysRemaining = data.TryGetProperty("daysRemaining", out var dr) && dr.TryGetInt32(out var d) ? d : 30
                };

                if (data.TryGetProperty("features", out var featObj) && featObj.ValueKind == JsonValueKind.Object)
                {
                    foreach (var prop in featObj.EnumerateObject())
                    {
                        snap.Features[prop.Name] = prop.Value.ValueKind == JsonValueKind.True;
                    }
                }

                if (_cache != null)
                    await _cache.SetAsync(cacheKey, snap, TimeSpan.FromSeconds(60));

                return snap;
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Không thể tải LicenseEntitlementSnapshot cho Org={OrgId} từ {Url}", orgId, platformUrl);
                return null;
            }
        }
    }
}
