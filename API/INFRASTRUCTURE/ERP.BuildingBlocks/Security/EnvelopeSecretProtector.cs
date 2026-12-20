using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace ERP.BuildingBlocks.Security
{
    /// <summary>
    /// Mã hóa đối xứng AES-256-GCM cho bí mật lưu trong DB (VD: iam.UserMfaMethods.SecretBase32, API keys).
    /// - Định dạng mới (IMP-SEC-004): "ENCv2:{keyId}:{base64Nonce}:{base64Tag}:{base64Cipher}" hỗ trợ xoay khóa không gián đoạn.
    /// - Tương thích ngược 100%: giải mã được cả định dạng "ENCv1:{nonce}:{tag}:{cipher}" và chuỗi legacy plaintext Base32.
    /// - Fail-Closed tại Production: BẮT BUỘC cấu hình độc lập Security:DataEncryptionKey (hoặc ENV ERP_DATA_ENCRYPTION_KEY),
    ///   tuyệt đối KHÔNG fallback sang Jwt:SecretKey hay chuỗi hardcode công khai.
    /// </summary>
    public static class EnvelopeSecretProtector
    {
        private const string PrefixV1 = "ENCv1:";
        private const string PrefixV2 = "ENCv2:";
        private const string DefaultKeyId = "k1";
        private const string DevOnlyFallbackKey = "ERP-ELITE-DEV-ONLY-ENVELOPE-KEY-DO-NOT-USE-IN-PROD";

        public static bool IsProductionEnvironment(IConfiguration? config)
        {
            var env = config?["ASPNETCORE_ENVIRONMENT"]
                ?? config?["DOTNET_ENVIRONMENT"]
                ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
                ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");
            return string.Equals(env, "Production", StringComparison.OrdinalIgnoreCase);
        }

        public static void ValidateConfiguration(IConfiguration? config, bool? forceProduction = null)
        {
            var isProd = forceProduction ?? IsProductionEnvironment(config);
            _ = ResolveKeyBytes(config, keyId: null, isProductionOverride: isProd);
        }

        public static string ResolveActiveKeyId(IConfiguration? config)
        {
            var kid = config?["Security:DataEncryptionKeyId"]
                ?? Environment.GetEnvironmentVariable("ERP_DATA_ENCRYPTION_KEY_ID");
            return string.IsNullOrWhiteSpace(kid) ? DefaultKeyId : kid.Trim();
        }

        public static byte[] ResolveKeyBytes(IConfiguration? config, string? keyId = null, bool? isProductionOverride = null)
        {
            var isProd = isProductionOverride ?? IsProductionEnvironment(config);

            string? raw = null;
            if (!string.IsNullOrWhiteSpace(keyId) && !string.Equals(keyId, ResolveActiveKeyId(config), StringComparison.OrdinalIgnoreCase))
            {
                raw = config?[$"Security:LegacyDataEncryptionKeys:{keyId}"]
                    ?? Environment.GetEnvironmentVariable($"ERP_DATA_ENCRYPTION_KEY_{keyId.ToUpperInvariant()}");
            }

            raw ??= config?["Security:DataEncryptionKey"]
                ?? Environment.GetEnvironmentVariable("ERP_DATA_ENCRYPTION_KEY");

            if (string.IsNullOrWhiteSpace(raw))
            {
                if (isProd)
                {
                    throw new InvalidOperationException(
                        "FAIL-CLOSED: Thiếu khóa mã hóa dữ liệu độc lập Security:DataEncryptionKey (hoặc ERP_DATA_ENCRYPTION_KEY) trong môi trường Production.");
                }
                raw = DevOnlyFallbackKey;
            }
            else if (isProd && raw.Trim().Length < 24)
            {
                throw new InvalidOperationException(
                    "FAIL-CLOSED: Security:DataEncryptionKey trong môi trường Production phải có độ dài tối thiểu 24 ký tự.");
            }

            return SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        }

        public static string Protect(string plaintext, IConfiguration? config)
        {
            if (string.IsNullOrWhiteSpace(plaintext)) return string.Empty;
            if (plaintext.StartsWith(PrefixV2, StringComparison.Ordinal) || plaintext.StartsWith(PrefixV1, StringComparison.Ordinal))
                return plaintext;

            var keyId = ResolveActiveKeyId(config);
            var key = ResolveKeyBytes(config, keyId);
            var nonce = RandomNumberGenerator.GetBytes(12);
            var plainBytes = Encoding.UTF8.GetBytes(plaintext);
            var cipherBytes = new byte[plainBytes.Length];
            var tag = new byte[16];

            using var aes = new AesGcm(key, 16);
            aes.Encrypt(nonce, plainBytes, cipherBytes, tag);

            return $"{PrefixV2}{keyId}:{Convert.ToBase64String(nonce)}:{Convert.ToBase64String(tag)}:{Convert.ToBase64String(cipherBytes)}";
        }

        public static string Unprotect(string? storedValue, IConfiguration? config)
        {
            if (string.IsNullOrWhiteSpace(storedValue)) return string.Empty;

            if (storedValue.StartsWith(PrefixV2, StringComparison.Ordinal))
            {
                var payload = storedValue[PrefixV2.Length..];
                var parts = payload.Split(':');
                if (parts.Length != 4)
                    throw new CryptographicException("Định dạng dữ liệu mã hóa ENCv2 không hợp lệ.");

                var keyId = parts[0];
                var key = ResolveKeyBytes(config, keyId);
                return DecryptAesGcm(key, parts[1], parts[2], parts[3]);
            }

            if (storedValue.StartsWith(PrefixV1, StringComparison.Ordinal))
            {
                var payload = storedValue[PrefixV1.Length..];
                var parts = payload.Split(':');
                if (parts.Length != 3)
                    throw new CryptographicException("Định dạng dữ liệu mã hóa ENCv1 không hợp lệ.");

                // Thử giải mã bằng khóa hiện hành trước; nếu xoay khóa thì thử Security:LegacyDataEncryptionKey
                var primaryKey = ResolveKeyBytes(config);
                try
                {
                    return DecryptAesGcm(primaryKey, parts[0], parts[1], parts[2]);
                }
                catch (CryptographicException)
                {
                    var legacyRaw = config?["Security:LegacyDataEncryptionKey"]
                        ?? Environment.GetEnvironmentVariable("ERP_LEGACY_DATA_ENCRYPTION_KEY");
                    if (!string.IsNullOrWhiteSpace(legacyRaw))
                    {
                        var legacyKey = SHA256.HashData(Encoding.UTF8.GetBytes(legacyRaw));
                        return DecryptAesGcm(legacyKey, parts[0], parts[1], parts[2]);
                    }
                    throw;
                }
            }

            return storedValue; // Tương thích ngược với legacy plaintext Base32
        }

        private static string DecryptAesGcm(byte[] key, string nonceB64, string tagB64, string cipherB64)
        {
            var nonce = Convert.FromBase64String(nonceB64);
            var tag = Convert.FromBase64String(tagB64);
            var cipherBytes = Convert.FromBase64String(cipherB64);
            var plainBytes = new byte[cipherBytes.Length];

            using var aes = new AesGcm(key, 16);
            aes.Decrypt(nonce, cipherBytes, tag, plainBytes);
            return Encoding.UTF8.GetString(plainBytes);
        }

        /// <summary>
        /// Kiểm tra chống Path Traversal khi tải tệp từ đĩa cục bộ (khắc phục FND-009).
        /// </summary>
        public static string EnsurePathWithinRoot(string rootDirectory, string candidatePath)
        {
            if (string.IsNullOrWhiteSpace(rootDirectory) || string.IsNullOrWhiteSpace(candidatePath))
                throw new UnauthorizedAccessException("Đường dẫn lưu trữ tệp không hợp lệ.");

            var fullRoot = Path.GetFullPath(rootDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            candidatePath = candidatePath.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar);
            var fullCandidate = Path.IsPathRooted(candidatePath)
                ? Path.GetFullPath(candidatePath)
                : Path.GetFullPath(Path.Combine(fullRoot, candidatePath));

            if (!fullCandidate.StartsWith(fullRoot, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
                throw new UnauthorizedAccessException("Phát hiện truy cập vượt phạm vi thư mục lưu trữ cho phép (Path Traversal Blocked).");

            return fullCandidate;
        }
    }
}
