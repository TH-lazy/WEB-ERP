using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ERP.BuildingBlocks.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ERP.BuildingBlocks.Tenancy
{
    public sealed record HeadlessStorefrontKeyResult(
        bool IsValid,
        Guid OrganizationId,
        string? ActiveThemeCode,
        string? StorefrontMode,
        IReadOnlyList<string> AllowedCorsOrigins);

    public interface IHeadlessStorefrontKeyVerifier
    {
        Task<HeadlessStorefrontKeyResult?> VerifyAsync(string rawApiKey, CancellationToken ct = default);
    }

    /// <summary>
    /// Middleware xác thực Headless Storefront API Key (IMP-SEC-004):
    /// - Đọc header X-Storefront-Api-Key: sfk_... trên các request Headless/Public Storefront.
    /// - Băm SHA-256 + so sánh thời gian hằng (CryptographicOperations.FixedTimeEquals) qua IHeadlessStorefrontKeyVerifier.
    /// - Gắn TenantContext.OrganizationId nếu hợp lệ; khóa 401 nếu sai khóa; enforce AllowedCorsOriginsJson (403 nếu origin ngoài allowlist).
    /// </summary>
    public sealed class HeadlessStorefrontApiKeyMiddleware
    {
        public const string HeaderName = "X-Storefront-Api-Key";
        private readonly RequestDelegate _next;
        private readonly ILogger<HeadlessStorefrontApiKeyMiddleware>? _logger;

        public HeadlessStorefrontApiKeyMiddleware(RequestDelegate next, ILogger<HeadlessStorefrontApiKeyMiddleware>? logger = null)
        {
            _next = next;
            _logger = logger;
        }

        public static string ComputeApiKeySha256Hex(string rawKey)
            => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawKey.Trim()))).ToLowerInvariant();

        public static bool ConstantTimeHexEquals(string? expectedHex, string? actualHex)
        {
            if (string.IsNullOrWhiteSpace(expectedHex) || string.IsNullOrWhiteSpace(actualHex))
                return false;
            var a = Encoding.ASCII.GetBytes(expectedHex.Trim().ToLowerInvariant());
            var b = Encoding.ASCII.GetBytes(actualHex.Trim().ToLowerInvariant());
            return a.Length == b.Length && CryptographicOperations.FixedTimeEquals(a, b);
        }

        public static IReadOnlyList<string> ParseAllowedOrigins(string? allowedCorsOriginsJson)
        {
            if (string.IsNullOrWhiteSpace(allowedCorsOriginsJson))
                return Array.Empty<string>();
            try
            {
                var parsed = JsonSerializer.Deserialize<List<string>>(allowedCorsOriginsJson);
                return parsed?.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).ToList()
                    ?? (IReadOnlyList<string>)Array.Empty<string>();
            }
            catch
            {
                return Array.Empty<string>();
            }
        }

        public async Task InvokeAsync(HttpContext context, TenantContext tenant)
        {
            if (!context.Request.Headers.TryGetValue(HeaderName, out var rawHeaderVal))
            {
                await _next(context);
                return;
            }

            var rawKey = rawHeaderVal.FirstOrDefault()?.Trim();
            if (string.IsNullOrWhiteSpace(rawKey) || !rawKey.StartsWith("sfk_", StringComparison.Ordinal))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(
                    ApiResponse<object>.Fail("Headless Storefront API Key không hợp lệ.", ErrorCodes.Unauthorized));
                return;
            }

            var verifier = context.RequestServices.GetService<IHeadlessStorefrontKeyVerifier>();
            if (verifier == null)
            {
                _logger?.LogWarning("Header {Header} được gửi nhưng dịch vụ chưa đăng ký IHeadlessStorefrontKeyVerifier.", HeaderName);
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(
                    ApiResponse<object>.Fail("Xác thực Headless Storefront API Key không khả dụng.", ErrorCodes.Unauthorized));
                return;
            }

            var result = await verifier.VerifyAsync(rawKey, context.RequestAborted);
            if (result == null || !result.IsValid || result.OrganizationId == Guid.Empty)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(
                    ApiResponse<object>.Fail("Headless Storefront API Key không đúng hoặc đã bị thu hồi.", ErrorCodes.Unauthorized));
                return;
            }

            // Enforce AllowedCorsOriginsJson nếu có cấu hình danh sách origin cho Headless Storefront
            var origin = context.Request.Headers.Origin.FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(origin) && result.AllowedCorsOrigins.Count > 0)
            {
                var originAllowed = result.AllowedCorsOrigins.Any(o =>
                    o == "*" || string.Equals(o.TrimEnd('/'), origin.TrimEnd('/'), StringComparison.OrdinalIgnoreCase));
                if (!originAllowed)
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    await context.Response.WriteAsJsonAsync(
                        ApiResponse<object>.Fail($"Origin '{origin}' không nằm trong danh sách AllowedCorsOrigins của Headless Storefront.", ErrorCodes.Forbidden));
                    return;
                }
                context.Response.Headers["Access-Control-Allow-Origin"] = origin;
            }

            tenant.OrganizationId = result.OrganizationId;
            context.Items["HeadlessStorefrontVerified"] = true;
            await _next(context);
        }
    }
}
