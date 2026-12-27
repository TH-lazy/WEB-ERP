using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace ERP.BuildingBlocks.Security
{
    /// <summary>
    /// Xác thực S2S nội bộ fail-closed qua header X-Internal-Service-Key bằng so khớp thời gian hằng số (FixedTimeEquals).
    /// Dùng cho các endpoint đồng bộ nội bộ giữa microservices (VD: IdentityService -> CrmService).
    /// </summary>
    public static class InternalServiceKeyGuard
    {
        public const string HeaderName = "X-Internal-Service-Key";

        public static string ResolveExpectedKey(IConfiguration? config)
        {
            var envName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
                          ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");
            return ResolveExpectedKey(config, envName);
        }

        public static string ResolveExpectedKey(IConfiguration? config, string? environmentName)
        {
            var fromConfig = config?["InternalServices:SharedKey"];
            if (!string.IsNullOrWhiteSpace(fromConfig))
                return fromConfig.Trim();

            var fromEnv = Environment.GetEnvironmentVariable("ERP_INTERNAL_SERVICE_KEY");
            if (!string.IsNullOrWhiteSpace(fromEnv))
                return fromEnv.Trim();

            // Fail-closed hoàn toàn trên Production nếu chưa cấu hình khóa S2S thật
            if (!string.Equals(environmentName?.Trim(), "Development", StringComparison.OrdinalIgnoreCase))
                return string.Empty;

            var seed = $"{Environment.MachineName}|s2s-internal|erp-elite-local-dev-only";
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(seed)));
        }

        public static bool IsValid(string? providedKey, string expectedKey)
        {
            if (string.IsNullOrWhiteSpace(providedKey) || string.IsNullOrWhiteSpace(expectedKey))
                return false;

            var providedBytes = Encoding.UTF8.GetBytes(providedKey.Trim());
            var expectedBytes = Encoding.UTF8.GetBytes(expectedKey.Trim());
            if (providedBytes.Length != expectedBytes.Length)
                return false;

            return CryptographicOperations.FixedTimeEquals(providedBytes, expectedBytes);
        }

        public static bool IsValid(string? providedKey, IConfiguration? config)
            => IsValid(providedKey, ResolveExpectedKey(config));

        public static bool IsValid(Microsoft.AspNetCore.Http.HttpRequest request, IConfiguration? config)
            => request.Headers.TryGetValue(HeaderName, out var keyVal)
               && IsValid(keyVal.ToString(), ResolveExpectedKey(config));
    }
}
