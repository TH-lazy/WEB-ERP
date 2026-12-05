using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Tenancy;

namespace ERP.BuildingBlocks.Security.Authorization
{
    public sealed record ResolvedCatalogScope(Guid OrganizationId, string? BranchCode);

    /// <summary>
    /// Bộ kiểm soát phạm vi Tổ chức & Chi nhánh (Fail-Closed) trước khi mở trùng mã đa cửa hàng:
    /// - STAFF: luôn lấy OrganizationId từ JWT; từ chối (403) nếu truyền OrganizationId khác tổ chức hoặc thiếu org_id.
    /// - STAFF có DataScope = BRANCH: bắt buộc chỉ truy cập các BranchCode nằm trong br_scope;
    ///   chặn sửa dữ liệu dùng chung cấp tổ chức nếu requireBranchWriteScope = true mà không có BranchCode hợp lệ.
    /// - CUSTOMER / Storefront ẩn danh: bắt buộc xác định OrganizationId (qua X-Organization-Id hoặc query) khi tra mã hoặc truy cập theo ID.
    /// </summary>
    public static class CatalogScopeGuard
    {
        public static ResolvedCatalogScope ResolveAndAuthorize(
            TenantContext tenant,
            CurrentUserContext current,
            Guid? requestedOrganizationId = null,
            string? requestedBranchCode = null,
            bool requireOrganization = true,
            bool isOrgLevelMutation = false,
            bool requireExplicitBranch = false,
            string moduleCode = "PRODUCT")
        {
            Guid? effectiveOrg;
            var isStaff = current.IsAuthenticated && current.IsStaff;
            var isSystem = current.IsAuthenticated && current.IsSystem;

            if (isSystem)
            {
                effectiveOrg = requestedOrganizationId ?? tenant.OrganizationId;
            }
            else if (isStaff)
            {
                var jwtOrg = current.OrganizationId ?? tenant.OrganizationId;
                if (!jwtOrg.HasValue || jwtOrg.Value == Guid.Empty)
                    throw new ForbiddenException("Phiên nhân viên không có thông tin tổ chức (org_id) hợp lệ.");

                if (requestedOrganizationId.HasValue && requestedOrganizationId.Value != Guid.Empty && requestedOrganizationId.Value != jwtOrg.Value)
                    throw new ForbiddenException("Không được phép truy cập hoặc thao tác dữ liệu của tổ chức khác.");

                effectiveOrg = jwtOrg.Value;
            }
            else
            {
                effectiveOrg = tenant.OrganizationId ?? requestedOrganizationId;
            }

            if (requireOrganization && (!effectiveOrg.HasValue || effectiveOrg.Value == Guid.Empty))
                throw new BusinessException("Bắt buộc xác định tổ chức (OrganizationId / X-Organization-Id) trong phạm vi yêu cầu.");

            var normalizedBranch = NormalizeBranch(requestedBranchCode) ?? NormalizeBranch(tenant.BranchCode);

            if (isStaff && !isSystem)
            {
                var scope = current.GetModuleScope(moduleCode);
                if (string.Equals(scope, "BRANCH", StringComparison.OrdinalIgnoreCase))
                {
                    if (current.AllowedBranches.Count == 0)
                        throw new ForbiddenException("Tài khoản phạm vi chi nhánh chưa được phân công chi nhánh hợp lệ.");

                    if (isOrgLevelMutation && string.IsNullOrWhiteSpace(normalizedBranch))
                        throw new ForbiddenException("Tài khoản phạm vi chi nhánh không được phép chỉnh sửa danh mục dùng chung cấp tổ chức.");

                    if (string.IsNullOrWhiteSpace(normalizedBranch))
                    {
                        if (requireExplicitBranch)
                            throw new ForbiddenException("Bắt buộc chỉ định chi nhánh (BranchCode / X-Branch-Code) trong phạm vi được phân công.");

                        if (current.AllowedBranches.Count == 1)
                            normalizedBranch = NormalizeBranch(current.AllowedBranches[0]);
                    }
                    else if (!PermissionEvaluator.CanAccessBranch(scope, current.AllowedBranches, normalizedBranch, requireExplicitBranch: true))
                    {
                        throw new ForbiddenException($"Bạn không có quyền truy cập hoặc thao tác trên chi nhánh '{normalizedBranch}'.");
                    }
                }
            }

            if (requireExplicitBranch && string.IsNullOrWhiteSpace(normalizedBranch))
                throw new BusinessException("Bắt buộc truyền mã chi nhánh (BranchCode / X-Branch-Code).");

            return new ResolvedCatalogScope(effectiveOrg ?? Guid.Empty, normalizedBranch);
        }

        public static string? NormalizeBranch(string? branchCode)
            => string.IsNullOrWhiteSpace(branchCode) ? null : branchCode.Trim().ToUpperInvariant();
    }
}
