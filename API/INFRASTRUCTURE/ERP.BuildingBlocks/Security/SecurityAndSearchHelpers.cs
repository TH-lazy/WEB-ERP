using System.Security.Cryptography;
using System.Text;

namespace ERP.BuildingBlocks.Security
{
    public static class HmacSignatureHelper
    {
        public static string ComputeHmacSha256Hex(string payload, string secretKey)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secretKey));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        public static bool VerifyHmacSha256(string payload, string providedSignature, string secretKey)
        {
            if (string.IsNullOrWhiteSpace(providedSignature) || string.IsNullOrWhiteSpace(secretKey))
                return false;

            var expected = ComputeHmacSha256Hex(payload, secretKey);
            var cleanProvided = providedSignature.Trim().ToLowerInvariant();
            if (cleanProvided.StartsWith("sha256="))
                cleanProvided = cleanProvided["sha256=".Length..];

            var expectedBytes = Encoding.UTF8.GetBytes(expected);
            var providedBytes = Encoding.UTF8.GetBytes(cleanProvided);
            return expectedBytes.Length == providedBytes.Length &&
                   CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes);
        }
    }

    public static class VietnameseTextNormalizer
    {
        private const string Diacritics = "áàảãạăắằẳẵặâấầẩẫậéèẻẽẹêếềểễệíìỉĩịóòỏõọôốồổỗộơớờởỡợúùủũụưứừửữựýỳỷỹỵđ";
        private const string Replacements = "aaaaaaaaaaaaaaaaaeeeeeeeeeeeiiiiiooooooooooooooooouuuuuuuuuuuyyyyyd";

        public static string Normalize(string? input)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;
            var lower = input.Trim().ToLowerInvariant();
            var sb = new StringBuilder(lower.Length);
            foreach (var ch in lower)
            {
                var idx = Diacritics.IndexOf(ch);
                sb.Append(idx >= 0 ? Replacements[idx] : ch);
            }
            return sb.ToString();
        }
    }
}
