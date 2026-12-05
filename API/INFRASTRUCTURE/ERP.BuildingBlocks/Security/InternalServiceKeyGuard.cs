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
        private const string DevFallbackKey = "ERP_ELITE_INTERNAL_S2S_DEV_KEY_CHANGE_IN_PROD";

        public static string ResolveExpectedKey(IConfiguration? config)
        {
            var fromConfig = config?["InternalServices:SharedKey"];
            if (!string.IsNullOrWhiteSpace(fromConfig))
                return fromConfig.Trim();

            var fromEnv = Environment.GetEnvironmentVariable("ERP_INTERNAL_SERVICE_KEY");
            if (!string.IsNullOrWhiteSpace(fromEnv))
                return fromEnv.Trim();

            return DevFallbackKey;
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
    }
}
