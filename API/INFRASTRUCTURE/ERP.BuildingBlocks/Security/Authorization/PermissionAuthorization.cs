using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using ERP.BuildingBlocks.Caching;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace ERP.BuildingBlocks.Security.Authorization
{
    public sealed class PermissionRequirement : IAuthorizationRequirement
    {
        public string PermissionCode { get; }

        public PermissionRequirement(string permissionCode)
        {
            PermissionCode = permissionCode;
        }
    }

    public sealed class EffectivePermissionSnapshot
    {
        public Guid UserId { get; set; }
        public int PermissionVersion { get; set; } = 1;
        public HashSet<string> AllowedPermissions { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> DeniedPermissions { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> ModuleDataScopes { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public List<string> AllowedWarehouses { get; set; } = new();
        public List<string> AllowedBranches { get; set; } = new();
    }

    /// <summary>
    /// Quyền gắn kèm phạm vi theo từng RoleAssignment (triệt tiêu lỗi T05: Sales tại A + Accountant tại B).
    /// </summary>
    public sealed record RoleAssignmentGrant(
        string RoleCode,
        IReadOnlyCollection<string> Permissions,
        IReadOnlyCollection<string> AllowedTargets);

    /// <summary>
    /// Bộ đánh giá quyền thuần túy (Unit-testable):
    /// - Default Deny: không có trong danh sách Allow => từ chối.
    /// - Explicit Deny > Allow: nếu bị chặn rõ ràng ở UserPermissions(DENY) => luôn từ chối dù Role có quyền.
    /// - Tenant Boundary: Staff chỉ được thao tác trong OrganizationId khớp với JWT org_id.
    /// - RoleAssignment Scope: kiểm tra cặp (Permission + Target) nằm trong CÙNG 1 RoleAssignment (chống T05).
    /// - Privilege Ceiling: chống quản trị viên tự nâng quyền hoặc cấp quyền vượt quá tập quyền mình đang sở hữu (T08).
    /// </summary>
    public static class PermissionEvaluator
    {
        public static bool IsAuthorized(
            string requiredPermission,
            IEnumerable<string> grantedPermissions,
            IEnumerable<string>? explicitlyDeniedPermissions = null,
            Guid? userOrganizationId = null,
            Guid? targetOrganizationId = null)
        {
            if (string.IsNullOrWhiteSpace(requiredPermission))
                return false;

            if (userOrganizationId.HasValue && targetOrganizationId.HasValue &&
                userOrganizationId.Value != Guid.Empty && targetOrganizationId.Value != Guid.Empty &&
                userOrganizationId.Value != targetOrganizationId.Value)
            {
                return false;
            }

            if (explicitlyDeniedPermissions != null &&
                explicitlyDeniedPermissions.Any(p => string.Equals(p, requiredPermission, StringComparison.OrdinalIgnoreCase)))
            {
                return false;
            }

            return grantedPermissions.Any(p => string.Equals(p, requiredPermission, StringComparison.OrdinalIgnoreCase));
        }

        public static bool IsTokenVersionValid(int tokenPermissionVersion, int latestPermissionVersion)
            => tokenPermissionVersion >= latestPermissionVersion;

        /// <summary>
        /// Kiểm tra quyền gắn với phạm vi mục tiêu (Branch/Warehouse) trên CÙNG một RoleAssignment (chống lỗi T05).
        /// </summary>
        public static bool IsAuthorizedForTargetScope(
            string requiredPermission,
            string targetCode,
            IEnumerable<RoleAssignmentGrant> roleGrants,
            IEnumerable<string>? explicitlyDeniedPermissions = null)
        {
            if (string.IsNullOrWhiteSpace(requiredPermission) || string.IsNullOrWhiteSpace(targetCode))
                return false;

            if (explicitlyDeniedPermissions != null &&
                explicitlyDeniedPermissions.Any(p => string.Equals(p, requiredPermission, StringComparison.OrdinalIgnoreCase)))
            {
                return false;
            }

            foreach (var grant in roleGrants)
            {
                var hasPerm = grant.Permissions.Any(p => string.Equals(p, requiredPermission, StringComparison.OrdinalIgnoreCase));
                var hasTarget = grant.AllowedTargets.Any(t =>
                    string.Equals(t, "*", StringComparison.Ordinal) ||
                    string.Equals(t, targetCode, StringComparison.OrdinalIgnoreCase));
                if (hasPerm && hasTarget)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Privilege Ceiling (T08): Chặn admin cấp quyền vượt quá tập quyền mình có (trừ SYS_ADMIN) hoặc tự nâng quyền bản thân.
        /// </summary>
        public static (bool Allowed, string? Reason) EvaluatePrivilegeCeiling(
            Guid? actorUserId,
            Guid targetUserId,
            IEnumerable<string> actorRoles,
            IEnumerable<string> actorPermissions,
            IEnumerable<string> requestedPermissions)
        {
            var isSuperAdmin = actorRoles.Any(r => string.Equals(r, "SYS_ADMIN", StringComparison.OrdinalIgnoreCase));
            if (isSuperAdmin) return (true, null);

            if (actorUserId.HasValue && actorUserId.Value == targetUserId)
                return (false, "Không được phép tự chỉnh sửa quyền hoặc vai trò của chính tài khoản đang đăng nhập (chống Self-Escalation).");

            var actorSet = new HashSet<string>(actorPermissions, StringComparer.OrdinalIgnoreCase);
            var exceeded = requestedPermissions.Where(p => !actorSet.Contains(p)).Distinct().ToList();
            if (exceeded.Count > 0)
                return (false, $"Không thể cấp quyền vượt quá phạm vi ủy quyền của bạn: {string.Join(", ", exceeded.Take(5))}.");

            return (true, null);
        }

        /// <summary>
        /// Fail-Closed Warehouse Scope check: khi scope là WAREHOUSE mà không được gán kho nào => DENY.
        /// </summary>
        public static bool CanAccessWarehouse(string moduleScope, IReadOnlyList<string> allowedWarehouses, string? requestedWarehouseRef)
        {
            if (!string.Equals(moduleScope, "WAREHOUSE", StringComparison.OrdinalIgnoreCase))
                return true;

            if (allowedWarehouses == null || allowedWarehouses.Count == 0)
                return false; // Fail-closed: tuyệt đối không mở toàn bộ kho khi danh sách rỗng!

            if (string.IsNullOrWhiteSpace(requestedWarehouseRef))
                return true;

            return allowedWarehouses.Contains(requestedWarehouseRef, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Fail-Closed Branch Scope check:
        /// - Khi moduleScope = BRANCH mà danh sách chi nhánh được gán rỗng => DENY (fail-closed).
        /// - Khi moduleScope = BRANCH mà requestedBranchCode không nằm trong allowedBranches => DENY.
        /// - Khi moduleScope = BRANCH và requireExplicitBranch = true mà requestedBranchCode rỗng => DENY (chặn ghi đè dữ liệu chung cấp tổ chức).
        /// </summary>
        public static bool CanAccessBranch(
            string moduleScope,
            IReadOnlyList<string> allowedBranches,
            string? requestedBranchCode,
            bool requireExplicitBranch = false)
        {
            if (!string.Equals(moduleScope, "BRANCH", StringComparison.OrdinalIgnoreCase))
                return true;

            if (allowedBranches == null || allowedBranches.Count == 0)
                return false;

            if (string.IsNullOrWhiteSpace(requestedBranchCode))
                return !requireExplicitBranch;

            return allowedBranches.Contains(requestedBranchCode.Trim(), StringComparer.OrdinalIgnoreCase);
        }
    }

    public sealed class DynamicPermissionPolicyProvider : IAuthorizationPolicyProvider
    {
        private readonly DefaultAuthorizationPolicyProvider _fallback;

        public DynamicPermissionPolicyProvider(IOptions<AuthorizationOptions> options)
        {
            _fallback = new DefaultAuthorizationPolicyProvider(options);
        }

        public Task<AuthorizationPolicy> GetDefaultPolicyAsync() => _fallback.GetDefaultPolicyAsync();
        public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() => _fallback.GetFallbackPolicyAsync();

        public async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
        {
            var existing = await _fallback.GetPolicyAsync(policyName);
            if (existing != null)
                return existing;

            if (!string.IsNullOrWhiteSpace(policyName) && policyName.Contains('.'))
            {
                var policy = new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme)
                    .RequireAuthenticatedUser()
                    .AddRequirements(new PermissionRequirement(policyName))
                    .Build();
                return policy;
            }

            return null;
        }
    }

    /// <summary>
    /// AuthorizationHandler kiểm tra quyền + thu hồi phiên (sid) + PermissionVersion (Redis/HybridCache) + policy nội bộ.
    /// </summary>
    public sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
    {
        private readonly IAppCacheService? _cache;

        public PermissionAuthorizationHandler(IAppCacheService? cache = null)
        {
            _cache = cache;
        }

        protected override async Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            PermissionRequirement requirement)
        {
            if (context.User?.Identity?.IsAuthenticated != true)
                return;

            var accountType = context.User.FindFirstValue("account_type") ?? "ANONYMOUS";
            var sid = context.User.FindFirstValue("sid");

            // 1. Kiểm tra thu hồi phiên tức thời qua Redis/HybridCache (UserSessionRevoked)
            if (_cache != null && !string.IsNullOrWhiteSpace(sid))
            {
                var isRevoked = await _cache.GetAsync<bool>($"iam:revoked_sid:{sid}");
                if (isRevoked)
                    return;
            }

            // 2. Chỉ SYSTEM hoặc quản trị nền tảng được phép vượt tenant tại endpoint nội bộ.
            if (string.Equals(requirement.PermissionCode, "internal.system", StringComparison.OrdinalIgnoreCase))
            {
                if (string.Equals(accountType, "SYSTEM", StringComparison.OrdinalIgnoreCase)
                    || (!string.Equals(accountType, "CUSTOMER", StringComparison.OrdinalIgnoreCase)
                        && context.User.IsInRole("SYS_ADMIN")))
                {
                    context.Succeed(requirement);
                }
                return;
            }

            // 3. Policy đặc biệt: staff.only (chặn tuyệt đối CUSTOMER truy cập endpoint Backoffice)
            if (string.Equals(requirement.PermissionCode, "staff.only", StringComparison.OrdinalIgnoreCase))
            {
                if (!string.Equals(accountType, "CUSTOMER", StringComparison.OrdinalIgnoreCase))
                    context.Succeed(requirement);
                return;
            }

            var userIdStr = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                            ?? context.User.FindFirstValue("sub");

            // 4. Kiểm tra cache PermissionSnapshot (khi Admin vừa đổi quyền/thu hồi)
            if (_cache != null && Guid.TryParse(userIdStr, out var userId))
            {
                var snapshot = await _cache.GetAsync<EffectivePermissionSnapshot>($"iam:perm:{userId:N}");
                if (snapshot != null)
                {
                    var tokenVerStr = context.User.FindFirstValue("perm_ver");
                    if (int.TryParse(tokenVerStr, out var tokenVer) &&
                        !PermissionEvaluator.IsTokenVersionValid(tokenVer, snapshot.PermissionVersion))
                    {
                        if (PermissionEvaluator.IsAuthorized(requirement.PermissionCode, snapshot.AllowedPermissions, snapshot.DeniedPermissions))
                            context.Succeed(requirement);
                        return;
                    }

                    if (PermissionEvaluator.IsAuthorized(requirement.PermissionCode, snapshot.AllowedPermissions, snapshot.DeniedPermissions))
                    {
                        context.Succeed(requirement);
                        return;
                    }
                    return;
                }
            }

            var perms = context.User.FindAll("perm").Select(c => c.Value);
            var denied = context.User.FindAll("perm_deny").Select(c => c.Value);

            if (PermissionEvaluator.IsAuthorized(requirement.PermissionCode, perms, denied))
            {
                context.Succeed(requirement);
            }
        }
    }

    public sealed class CurrentUserContext
    {
        private readonly IHttpContextAccessor _http;

        public CurrentUserContext(IHttpContextAccessor http)
        {
            _http = http;
        }

        private ClaimsPrincipal? Principal => _http.HttpContext?.User;

        public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

        public Guid? UserId
        {
            get
            {
                var raw = Principal?.FindFirstValue(ClaimTypes.NameIdentifier) ?? Principal?.FindFirstValue("sub");
                return Guid.TryParse(raw, out var id) ? id : null;
            }
        }

        public string? SessionId => Principal?.FindFirstValue("sid");

        public string? Username =>
            Principal?.Identity?.Name ?? Principal?.FindFirstValue("unique_name");

        public Guid? OrganizationId
        {
            get
            {
                var raw = Principal?.FindFirstValue("org_id");
                return Guid.TryParse(raw, out var id) ? id : null;
            }
        }

        public string AccountType => Principal?.FindFirstValue("account_type") ?? "ANONYMOUS";
        public bool IsCustomer => string.Equals(AccountType, "CUSTOMER", StringComparison.OrdinalIgnoreCase);
        public bool IsStaff => string.Equals(AccountType, "STAFF", StringComparison.OrdinalIgnoreCase);
        public bool IsSystem => string.Equals(AccountType, "SYSTEM", StringComparison.OrdinalIgnoreCase);

        public IReadOnlyList<string> Roles =>
            Principal?.FindAll(ClaimTypes.Role).Select(c => c.Value).Distinct().ToList() ?? new List<string>();

        public IReadOnlyList<string> Permissions =>
            Principal?.FindAll("perm").Select(c => c.Value).Distinct().ToList() ?? new List<string>();

        public IReadOnlyList<string> AllowedWarehouses =>
            Principal?.FindAll("wh_scope").Select(c => c.Value).Distinct().ToList() ?? new List<string>();

        public IReadOnlyList<string> AllowedBranches =>
            Principal?.FindAll("br_scope").Select(c => c.Value).Distinct().ToList() ?? new List<string>();

        public string GetModuleScope(string moduleCode)
        {
            var claim = Principal?.FindAll("data_scope")
                .Select(c => c.Value)
                .FirstOrDefault(v => v.StartsWith($"{moduleCode}:", StringComparison.OrdinalIgnoreCase));
            return claim != null ? claim.Split(':', 2)[1] : "TENANT";
        }

        public bool CanAccessWarehouse(string? warehouseRef) =>
            PermissionEvaluator.CanAccessWarehouse(GetModuleScope("INVENTORY"), AllowedWarehouses, warehouseRef);

        public bool CanAccessBranch(string? branchCode, string moduleCode = "PRODUCT", bool requireExplicitBranch = false) =>
            PermissionEvaluator.CanAccessBranch(GetModuleScope(moduleCode), AllowedBranches, branchCode, requireExplicitBranch);

        public bool HasPermission(string permissionCode) =>
            PermissionEvaluator.IsAuthorized(permissionCode, Permissions);
    }

    public static class ErpSecurityExtensions
    {
        private static string ComputeLocalDevKey(string scope)
        {
            var seed = $"{Environment.MachineName}|{scope}|erp-elite-local-dev-only";
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(seed)));
        }

        public static string ResolveJwtSigningSecret(
            IConfiguration configuration,
            string? environmentName = null,
            bool allowEmptyWhenRsaConfigured = false)
        {
            var envName = environmentName
                ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
                ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
                ?? "Production";

            var cfgSecret = configuration["Jwt:SecretKey"];
            if (!string.IsNullOrWhiteSpace(cfgSecret))
                return cfgSecret.Trim();

            var envSecret = Environment.GetEnvironmentVariable("ERP_JWT_SECRET");
            if (!string.IsNullOrWhiteSpace(envSecret))
                return envSecret.Trim();

            var isDev = string.Equals(envName.Trim(), "Development", StringComparison.OrdinalIgnoreCase);
            if (!isDev)
            {
                if (allowEmptyWhenRsaConfigured && !string.IsNullOrWhiteSpace(configuration["Jwt:RsaPublicKeyPem"]))
                    return string.Empty;

                throw new InvalidOperationException(
                    "JWT signing secret is required outside Development. Configure Jwt:SecretKey, ERP_JWT_SECRET, or Jwt:RsaPublicKeyPem.");
            }

            return ComputeLocalDevKey("jwt-hs256");
        }

        public static IServiceCollection AddErpSecurity(this IServiceCollection services, IConfiguration configuration)
        {
            var jwtSecret = ResolveJwtSigningSecret(configuration, allowEmptyWhenRsaConfigured: true);
            if (!string.IsNullOrEmpty(jwtSecret) && Encoding.UTF8.GetByteCount(jwtSecret) < 16)
                throw new InvalidOperationException("JWT SecretKey phải dài tối thiểu 16 bytes (128-bit) để ký HS256 an toàn.");

            var issuer = configuration["Jwt:Issuer"] ?? "ERP.ELITE.Identity";
            var audience = configuration["Jwt:Audience"] ?? "ERP.ELITE.Clients";
            var validAudiences = new[] { audience, "erp.internal" };

            var signingKeys = new List<SecurityKey>();
            if (!string.IsNullOrEmpty(jwtSecret))
            {
                signingKeys.Add(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)) { KeyId = "erp-hs256-v1" });
            }

            var rsaPem = configuration["Jwt:RsaPublicKeyPem"];
            if (!string.IsNullOrWhiteSpace(rsaPem))
            {
                var rsa = RSA.Create();
                try
                {
                    rsa.ImportFromPem(rsaPem);
                    signingKeys.Add(new RsaSecurityKey(rsa) { KeyId = configuration["Jwt:KeyId"] ?? "erp-rs256-v1" });
                }
                catch (Exception ex)
                {
                    rsa.Dispose();
                    throw new InvalidOperationException("Cấu hình Jwt:RsaPublicKeyPem không hợp lệ hoặc bị hỏng định dạng PEM.", ex);
                }
            }

            services.AddHttpContextAccessor();
            services.AddErpForwardedHeaders(configuration);
            services.AddErpDistributedCache(configuration);
            ERP.BuildingBlocks.Observability.ErpObservabilityExtensions.AddErpObservability(services, configuration);
            services.AddSingleton<AntiAbuseGuardEngine>();
            services.AddScoped<TenantContext>();
            services.AddScoped<CurrentUserContext>();

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ClockSkew = TimeSpan.FromSeconds(30),
                        ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256, SecurityAlgorithms.RsaSha256 },
                        ValidIssuer = issuer,
                        ValidAudiences = validAudiences,
                        IssuerSigningKeys = signingKeys
                    };
                });

            services.AddAuthorization();
            services.AddSingleton<IAuthorizationPolicyProvider, DynamicPermissionPolicyProvider>();
            services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

            return services;
        }
    }
}
