using ERP.BuildingBlocks.Caching;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace ERP.BuildingBlocks.Security;

/// <summary>
/// V18.0 (GAP-P12): Distributed Per-Tenant Rate Limiting Middleware dùng IAtomicCounterStore (Redis Lua).
/// Cô lập hạn mức RPM theo từng OrganizationId để chống hiệu ứng noisy-neighbor giữa các tenant trên cùng Gateway.
/// </summary>
public sealed class RedisTenantRateLimiterMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IConfiguration _config;

    public RedisTenantRateLimiterMiddleware(RequestDelegate next, IConfiguration config)
    {
        _next = next;
        _config = config;
    }

    public async Task InvokeAsync(HttpContext context, IAtomicCounterStore counterStore)
    {
        // DEF-V20-002: Khi đã xác thực JWT, CHỈ tin claim org_id (cấm giả mạo header X-Organization-Id).
        var isAuthenticated = context.User?.Identity?.IsAuthenticated == true;
        var jwtOrgId = context.User?.FindFirst("org_id")?.Value;
        var orgId = isAuthenticated
            ? jwtOrgId
            : context.Request.Headers["X-Organization-Id"].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(orgId))
        {
            await _next(context);
            return;
        }

        // DEF-V20-002: TUYỆT ĐỐI KHÔNG đọc X-Tenant-Rate-Limit-Rpm từ header client.
        // Hạn mức RPM chỉ được lấy từ cấu hình server-side theo gói thuê bao / cấu hình tenant.
        var normalizedOrg = orgId.Trim().ToLowerInvariant();
        var defaultRpm = _config.GetValue("RateLimiting:DefaultTenantRpm", 600);
        var configuredTenantRpm = _config.GetValue<int?>($"RateLimiting:TenantRpm:{normalizedOrg}");
        var effectiveRpm = Math.Clamp(configuredTenantRpm ?? defaultRpm, 1, 10000);

        var minuteBucket = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 60;
        var key = $"rl:tenant:{normalizedOrg}:{minuteBucket}";
        var currentCount = await counterStore.IncrementAsync(key, TimeSpan.FromMinutes(1), 1, context.RequestAborted);

        context.Response.Headers["X-Tenant-RateLimit-Limit"] = effectiveRpm.ToString();
        context.Response.Headers["X-Tenant-RateLimit-Remaining"] = Math.Max(0, effectiveRpm - currentCount).ToString();

        if (currentCount > effectiveRpm)
        {
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.Response.Headers["Retry-After"] = "60";
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new
            {
                success = false,
                errorCode = "ERR_TENANT_RATE_LIMIT",
                message = "Doanh nghiệp đã vượt quá hạn mức API/phút của gói thuê bao. Vui lòng thử lại sau."
            }, context.RequestAborted);
            return;
        }

        await _next(context);
    }
}
