using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace ERP.BuildingBlocks.Security
{
    /// <summary>
    /// Mã hóa đối xứng AES-256-GCM cho bí mật lưu trong DB (VD: iam.UserMfaMethods.SecretBase32, API keys).
    /// - Định dạng lưu trữ: "ENCv1:{base64Nonce}:{base64Tag}:{base64Cipher}".
    /// - Tương thích ngược 100%: nếu đọc phải chuỗi legacy chưa mã hóa (không có tiền tố ENCv1:), trả nguyên chuỗi gốc.
    /// - Khóa master đọc từ ENV/Config "Security:DataEncryptionKey" (tuyệt đối không hardcode mật khẩu thật cho PROD).
    /// </summary>
    public static class EnvelopeSecretProtector
    {
        private const string Prefix = "ENCv1:";

        public static byte[] ResolveKeyBytes(IConfiguration? config)
        {
            var raw = config?["Security:DataEncryptionKey"]
                ?? Environment.GetEnvironmentVariable("ERP_DATA_ENCRYPTION_KEY")
                ?? config?["Jwt:SecretKey"]
                ?? "ERP-ELITE-LOCAL-DEV-ENVELOPE-KEY-CHANGE-IN-PROD";
            return SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        }

        public static string Protect(string plaintext, IConfiguration? config)
        {
            if (string.IsNullOrWhiteSpace(plaintext)) return string.Empty;
            if (plaintext.StartsWith(Prefix, StringComparison.Ordinal)) return plaintext;

            var key = ResolveKeyBytes(config);
            var nonce = RandomNumberGenerator.GetBytes(12);
            var plainBytes = Encoding.UTF8.GetBytes(plaintext);
            var cipherBytes = new byte[plainBytes.Length];
            var tag = new byte[16];

            using var aes = new AesGcm(key, 16);
            aes.Encrypt(nonce, plainBytes, cipherBytes, tag);

            return $"{Prefix}{Convert.ToBase64String(nonce)}:{Convert.ToBase64String(tag)}:{Convert.ToBase64String(cipherBytes)}";
        }

        public static string Unprotect(string? storedValue, IConfiguration? config)
        {
            if (string.IsNullOrWhiteSpace(storedValue)) return string.Empty;
            if (!storedValue.StartsWith(Prefix, StringComparison.Ordinal))
                return storedValue; // Tương thích ngược với legacy plaintext Base32

            var payload = storedValue[Prefix.Length..];
            var parts = payload.Split(':');
            if (parts.Length != 3)
                throw new CryptographicException("Định dạng dữ liệu mã hóa ENCv1 không hợp lệ.");

            var key = ResolveKeyBytes(config);
            var nonce = Convert.FromBase64String(parts[0]);
            var tag = Convert.FromBase64String(parts[1]);
            var cipherBytes = Convert.FromBase64String(parts[2]);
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
            var fullCandidate = Path.IsPathRooted(candidatePath)
                ? Path.GetFullPath(candidatePath)
                : Path.GetFullPath(Path.Combine(fullRoot, candidatePath));

            if (!fullCandidate.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException("Phát hiện truy cập vượt phạm vi thư mục lưu trữ cho phép (Path Traversal Blocked).");

            return fullCandidate;
        }
    }
}
