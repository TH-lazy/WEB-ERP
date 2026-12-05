using Microsoft.AspNetCore.Http;

namespace ERP.BuildingBlocks.Tenancy
{
    public class TenantContext
    {
        public const string HeaderName = "X-Organization-Id";
        public const string BranchHeaderName = "X-Branch-Code";
        public Guid? OrganizationId { get; set; }
        public string? BranchCode { get; set; }
        public string? AccountType { get; set; }
    }

    /// <summary>
    /// Middleware xác định OrganizationId hiện hành (Multi-Tenant Isolation):
    /// - Nếu request đã xác thực JWT chứa claim 'org_id' (luồng Quản trị Staff) -> ưu tiên tuyệt đối claim JWT để chống giả mạo header.
    /// - Nếu là luồng Storefront công khai -> đọc từ header 'X-Organization-Id'.
    /// </summary>
    public class TenantContextMiddleware
    {
        private readonly RequestDelegate _next;

        public TenantContextMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, TenantContext tenant)
        {
            var claimOrg = context.User?.FindFirst("org_id")?.Value;
            var claimAccType = context.User?.FindFirst("account_type")?.Value;
            var hasJwtOrg = Guid.TryParse(claimOrg, out var jwtOrgId);
            Guid headerOrgId = Guid.Empty;
            var hasHeaderOrg =
                context.Request.Headers.TryGetValue(TenantContext.HeaderName, out var headerVal) &&
                Guid.TryParse(headerVal.ToString().Trim(), out headerOrgId);

            var isCustomer = string.Equals(claimAccType, "CUSTOMER", StringComparison.OrdinalIgnoreCase);

            if (hasJwtOrg && !isCustomer)
            {
                // Luồng Quản trị (STAFF): ưu tiên tuyệt đối org_id trong JWT để chống giả mạo header
                tenant.OrganizationId = jwtOrgId;
                tenant.AccountType = claimAccType;
            }
            else if (hasHeaderOrg)
            {
                // Luồng Storefront (khách vãng lai hoặc CUSTOMER): luôn lấy đúng cửa hàng khách đang duyệt
                tenant.OrganizationId = headerOrgId;
                tenant.AccountType = claimAccType;
            }
            else if (hasJwtOrg)
            {
                tenant.OrganizationId = jwtOrgId;
                tenant.AccountType = claimAccType;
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
