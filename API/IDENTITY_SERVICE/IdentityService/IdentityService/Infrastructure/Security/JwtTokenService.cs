using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace IdentityService.Infrastructure.Security
{
    public class JwtTokenService
    {
        private readonly IConfiguration _config;
        private readonly RSA _rsaKey;
        private readonly string _rsaKeyId;

        public JwtTokenService(IConfiguration config)
        {
            _config = config;
            _rsaKeyId = config["Jwt:KeyId"] ?? "erp-rs256-v1";
            var pem = config["Jwt:RsaPrivateKeyPem"];
            _rsaKey = RSA.Create(2048);
            if (!string.IsNullOrWhiteSpace(pem))
            {
                _rsaKey.ImportFromPem(pem);
            }
        }

        public (string Token, DateTime ExpiresAtUtc) GenerateAccessToken(
            Guid userId,
            string username,
            string? email,
            IEnumerable<string> roles,
            IEnumerable<string> permissions,
            Guid? organizationId = null,
            string? organizationCode = null,
            string accountType = "STAFF",
            IEnumerable<string>? industries = null,
            int permissionVersion = 1,
            IDictionary<string, string>? moduleDataScopes = null,
            IEnumerable<string>? allowedWarehouses = null,
            IEnumerable<string>? allowedBranches = null,
            Guid? ecosystemId = null,
            string? customerAuthMode = null,
            Guid? sessionId = null,
            bool isPlatformAdmin = false,
            Guid? departmentId = null,
            string? planCode = null)
        {
            var issuer = _config["Jwt:Issuer"] ?? "ERP.ELITE.Identity";
            var audience = _config["Jwt:Audience"] ?? "ERP.ELITE.Clients";
            var minutes = int.TryParse(_config["Jwt:AccessTokenMinutes"], out var m) ? m : 15;

            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new(JwtRegisteredClaimNames.UniqueName, username),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new("account_type", string.IsNullOrWhiteSpace(accountType) ? "STAFF" : accountType),
                new("perm_ver", permissionVersion.ToString())
            };

            if (sessionId.HasValue && sessionId.Value != Guid.Empty)
                claims.Add(new Claim("sid", sessionId.Value.ToString()));
            if (isPlatformAdmin)
                claims.Add(new Claim("is_platform_admin", "true"));
            if (departmentId.HasValue && departmentId.Value != Guid.Empty)
                claims.Add(new Claim("dept_id", departmentId.Value.ToString()));
            if (!string.IsNullOrWhiteSpace(planCode))
                claims.Add(new Claim("plan_code", planCode));
            if (organizationId.HasValue && organizationId.Value != Guid.Empty)
                claims.Add(new Claim("org_id", organizationId.Value.ToString()));
            if (!string.IsNullOrWhiteSpace(organizationCode))
                claims.Add(new Claim("org_code", organizationCode));
            if (ecosystemId.HasValue && ecosystemId.Value != Guid.Empty)
                claims.Add(new Claim("eco_id", ecosystemId.Value.ToString()));
            if (!string.IsNullOrWhiteSpace(customerAuthMode))
                claims.Add(new Claim("auth_mode", customerAuthMode));
            if (!string.IsNullOrWhiteSpace(email))
                claims.Add(new Claim(JwtRegisteredClaimNames.Email, email));

            foreach (var role in roles.Distinct())
                claims.Add(new Claim(ClaimTypes.Role, role));

            foreach (var perm in permissions.Distinct())
                claims.Add(new Claim("perm", perm));

            if (industries != null)
            {
                foreach (var ind in industries.Distinct())
                    claims.Add(new Claim("industry", ind));
            }

            if (moduleDataScopes != null)
            {
                foreach (var kv in moduleDataScopes)
                    claims.Add(new Claim("data_scope", $"{kv.Key}:{kv.Value}"));
            }

            if (allowedWarehouses != null)
            {
                foreach (var wh in allowedWarehouses.Distinct(StringComparer.OrdinalIgnoreCase))
                    claims.Add(new Claim("wh_scope", wh));
            }

            if (allowedBranches != null)
            {
                foreach (var br in allowedBranches.Distinct(StringComparer.OrdinalIgnoreCase))
                    claims.Add(new Claim("br_scope", br));
            }

            SigningCredentials creds;
            var useRsa = _config.GetValue("Jwt:UseRsaSigning", false);
            if (useRsa)
            {
                var rsaSecKey = new RsaSecurityKey(_rsaKey) { KeyId = _rsaKeyId };
                creds = new SigningCredentials(rsaSecKey, SecurityAlgorithms.RsaSha256);
            }
            else
            {
                const string devFallbackKey = "ERP_ELITE_DEV_SECRET_KEY_CHANGE_IN_PRODUCTION_32CHARS_MIN!";
                var secret = _config["Jwt:SecretKey"]
                    ?? Environment.GetEnvironmentVariable("ERP_JWT_SECRET")
                    ?? devFallbackKey;
                var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)) { KeyId = "erp-hs256-v1" };
                creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            }

            var expires = DateTime.UtcNow.AddMinutes(minutes);
            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                notBefore: DateTime.UtcNow,
                expires: expires,
                signingCredentials: creds
            );

            return (new JwtSecurityTokenHandler().WriteToken(token), expires);
        }

        /// <summary>
        /// Xuất tập khóa công khai JWKS chuẩn RFC 7517 (phục vụ xác thực RS256 không cần chia sẻ private key).
        /// </summary>
        public object GetJwksDocument()
        {
            var p = _rsaKey.ExportParameters(false);
            return new
            {
                keys = new[]
                {
                    new
                    {
                        kty = "RSA",
                        use = "sig",
                        alg = "RS256",
                        kid = _rsaKeyId,
                        n = Base64UrlEncoder.Encode(p.Modulus),
                        e = Base64UrlEncoder.Encode(p.Exponent)
                    }
                }
            };
        }

        public static string GenerateRefreshToken()
        {
            var bytes = RandomNumberGenerator.GetBytes(64);
            return Convert.ToBase64String(bytes);
        }

        public static string HashSha256(string input)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
            return Convert.ToHexString(bytes);
        }

        public static string HashPassword(string password)
        {
            var salt = RandomNumberGenerator.GetBytes(16);
            var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
            return $"PBKDF2${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
        }

        /// <summary>
        /// Xác minh mật khẩu chuẩn PBKDF2-HMAC-SHA256 (100,000 iterations, FixedTimeEquals).
        /// Nhánh legacy seed chỉ được phép bật trong môi trường Development, tuyệt đối tắt ở Production.
        /// </summary>
        public static bool VerifyPassword(string password, string storedHash, bool allowDevLegacyFallback = false)
        {
            if (string.IsNullOrWhiteSpace(storedHash) || string.IsNullOrWhiteSpace(password))
                return false;

            if (storedHash.StartsWith("PBKDF2$", StringComparison.Ordinal))
            {
                var parts = storedHash.Split('$');
                if (parts.Length != 3) return false;
                byte[] salt;
                byte[] expected;
                try
                {
                    salt = Convert.FromBase64String(parts[1]);
                    expected = Convert.FromBase64String(parts[2]);
                }
                catch (FormatException)
                {
                    return false;
                }
                if (salt.Length == 0 || expected.Length == 0) return false;
                var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, expected.Length);
                return CryptographicOperations.FixedTimeEquals(actual, expected);
            }

            if (!allowDevLegacyFallback)
                return false;

            return string.Equals(storedHash, HashSha256(password), StringComparison.OrdinalIgnoreCase);
        }
    }
}
