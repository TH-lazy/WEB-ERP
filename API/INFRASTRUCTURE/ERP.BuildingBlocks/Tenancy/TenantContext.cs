using ERP.BuildingBlocks.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace ERP.BuildingBlocks.Tenancy
{
    public class TenantContext
    {
        public const string HeaderName = "X-Organization-Id";
        public const string BranchHeaderName = "X-Branch-Code";

        public Guid? OrganizationId { get; set; }
        public string? BranchCode { get; set; }
        public string? AccountType { get; set; }
        public bool IsPlatformAdmin { get; set; }
        public bool IsSystemBypass { get; set; }
        public Guid? DepartmentId { get; set; }
        public string? PlanCode { get; set; }
    }

    /// <summary>
    /// Middleware xác định ngữ cảnh Multi-Tenant (V12.0):
    /// - Platform SuperAdmin (claim is_platform_admin=true hoặc role SYS_ADMIN): có quyền IsPlatformAdmin = true, có thể truyền X-Organization-Id để tác nghiệp trên 1 Org cụ thể.
    /// - Nhân viên doanh nghiệp (STAFF): ưu tiên tuyệt đối org_id trong JWT để chống giả mạo header.
    /// - Storefront công khai / CUSTOMER: đọc từ header X-Organization-Id (đã được TenantHostResolver phân giải).
    /// - Internal S2S call có X-Internal-Service-Key hợp lệ: cho phép đọc X-Organization-Id hoặc IsSystemBypass.
    /// </summary>
    public class TenantContextMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IConfiguration? _config;

        public TenantContextMiddleware(RequestDelegate next, IConfiguration? config = null)
        {
            _next = next;
            _config = config;
        }

        public async Task InvokeAsync(HttpContext context, TenantContext tenant)
        {
            var claimOrg = context.User?.FindFirst("org_id")?.Value;
            var claimAccType = context.User?.FindFirst("account_type")?.Value;
            var claimDept = context.User?.FindFirst("dept_id")?.Value;
            var claimPlan = context.User?.FindFirst("plan_code")?.Value;
            var claimPlatformAdmin = context.User?.FindFirst("is_platform_admin")?.Value;

            var isPlatformAdmin =
                string.Equals(claimPlatformAdmin, "true", StringComparison.OrdinalIgnoreCase)
                || (context.User?.IsInRole("SYS_ADMIN") == true);

            var isSystemToken = string.Equals(claimAccType, "SYSTEM", StringComparison.OrdinalIgnoreCase);
            var isInternalKeyValid = _config != null && InternalServiceKeyGuard.IsValid(context.Request, _config);

            var hasJwtOrg = Guid.TryParse(claimOrg, out var jwtOrgId);
            Guid headerOrgId = Guid.Empty;
            var hasHeaderOrg =
                context.Request.Headers.TryGetValue(TenantContext.HeaderName, out var headerVal) &&
                Guid.TryParse(headerVal.ToString().Trim(), out headerOrgId);

            var isCustomer = string.Equals(claimAccType, "CUSTOMER", StringComparison.OrdinalIgnoreCase);

            tenant.AccountType = claimAccType;
            tenant.IsPlatformAdmin = isPlatformAdmin;
            tenant.IsSystemBypass = isPlatformAdmin || isSystemToken || isInternalKeyValid;
            tenant.PlanCode = claimPlan;
            if (Guid.TryParse(claimDept, out var deptId) && deptId != Guid.Empty)
                tenant.DepartmentId = deptId;

            if (isPlatformAdmin)
            {
                // Platform SuperAdmin: có thể chọn target Org qua header hoặc thao tác toàn nền tảng (null)
                tenant.OrganizationId = hasHeaderOrg ? headerOrgId : (hasJwtOrg ? jwtOrgId : null);
            }
            else if (hasJwtOrg && !isCustomer)
            {
                // Luồng Quản trị doanh nghiệp (STAFF): khóa tuyệt đối theo org_id trong JWT để chống giả mạo header
                tenant.OrganizationId = jwtOrgId;
            }
            else if (hasHeaderOrg)
            {
                // Luồng Storefront (khách vãng lai / CUSTOMER) hoặc S2S internal call
                tenant.OrganizationId = headerOrgId;
            }
            else if (hasJwtOrg)
            {
                tenant.OrganizationId = jwtOrgId;
            }

            if (context.Request.Headers.TryGetValue(TenantContext.BranchHeaderName, out var branchVal))
            {
                var cleanBranch = branchVal.ToString().Trim();
                if (!string.IsNullOrWhiteSpace(cleanBranch))
                    tenant.BranchCode = cleanBranch.ToUpperInvariant();
            }

            await _next(context);
        }
    }
}
