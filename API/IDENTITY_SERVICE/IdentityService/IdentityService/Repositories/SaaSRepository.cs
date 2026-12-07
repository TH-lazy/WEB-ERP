using System.Data;
using Dapper;
using IdentityService.Data;
using IdentityService.Models;

namespace IdentityService.Repositories
{
    public class SaaSRepository
    {
        private readonly IdentityDbContext _db;

        public SaaSRepository(IdentityDbContext db) => _db = db;

        public async Task<(dynamic? Tenant, IReadOnlyList<dynamic> Industries)> ResolveTenantByHostOrSlugAsync(string? hostname, string? slug)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "iam.usp_Tenant_ResolveByHostOrSlug",
                new { Hostname = hostname, Slug = slug },
                commandType: CommandType.StoredProcedure);
            var tenant = await multi.ReadFirstOrDefaultAsync<dynamic>();
            if (tenant == null) return (null, Array.Empty<dynamic>());
            var industries = (await multi.ReadAsync<dynamic>()).ToList();
            return (tenant, industries);
        }

        public async Task<(IReadOnlyList<dynamic> Items, int TotalCount)> GetOrganizationsPagedAsync(
            string? keyword, string? industryCode, string? lifecycleStatus, int page, int pageSize)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "iam.usp_Organization_GetPaged",
                new { Keyword = keyword, IndustryCode = industryCode, LifecycleStatus = lifecycleStatus, Page = page, PageSize = pageSize },
                commandType: CommandType.StoredProcedure);
            var items = (await multi.ReadAsync<dynamic>()).ToList();
            var total = await multi.ReadFirstOrDefaultAsync<int>();
            return (items, total);
        }

        public async Task<dynamic?> CreateOrganizationWithAdminAsync(
            Guid orgId, Guid adminUserId, string passwordHash, ProvisionOrganizationRequest req, string defaultWhCode, string actor)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "iam.usp_Organization_CreateWithAdmin",
                new
                {
                    OrganizationId = orgId,
                    req.OrganizationCode,
                    req.OrganizationName,
                    req.Slug,
                    req.PrimaryIndustryCode,
                    IndustryName = req.IndustryName ?? req.PrimaryIndustryCode,
                    req.StorefrontMode,
                    req.PrimaryColor,
                    req.Hotline,
                    req.Headquarters,
                    req.OwnerEmail,
                    req.OwnerPhone,
                    req.TaxCode,
                    AdminUserId = adminUserId,
                    req.AdminUsername,
                    AdminPasswordHash = passwordHash,
                    AdminDisplayName = string.IsNullOrWhiteSpace(req.AdminDisplayName) ? $"Admin {req.OrganizationName}" : req.AdminDisplayName,
                    DefaultWarehouseCode = defaultWhCode,
                    Actor = actor
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> UpdateOrganizationStatusAsync(Guid orgId, UpdateOrganizationStatusRequest req)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "iam.usp_Organization_UpdateStatus",
                new
                {
                    OrganizationId = orgId,
                    req.LifecycleStatus,
                    req.StorefrontMode,
                    req.SuspendedReason,
                    req.OrganizationName,
                    req.PrimaryColor
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IReadOnlyList<dynamic>> GetDepartmentsAsync(Guid organizationId)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<dynamic>(
                "iam.usp_Department_GetAll",
                new { OrganizationId = organizationId },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<dynamic?> UpsertDepartmentAsync(Guid organizationId, UpsertDepartmentRequest req)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "iam.usp_Department_Upsert",
                new
                {
                    req.DepartmentId,
                    OrganizationId = organizationId,
                    req.BranchId,
                    req.DepartmentCode,
                    req.DepartmentName,
                    req.DefaultRoleId,
                    req.DefaultDataScope,
                    req.Description,
                    req.IsActive
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<int> DeleteDepartmentAsync(Guid organizationId, Guid departmentId)
        {
            using var conn = _db.CreateConnection();
            var res = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "iam.usp_Department_Delete",
                new { DepartmentId = departmentId, OrganizationId = organizationId },
                commandType: CommandType.StoredProcedure);
            return res != null ? Convert.ToInt32(res.AffectedRows) : 0;
        }

        public async Task<IReadOnlyList<dynamic>> GetBranchesAsync(Guid organizationId)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<dynamic>(
                "iam.usp_Branch_GetAll",
                new { OrganizationId = organizationId },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<dynamic?> UpsertBranchAsync(Guid organizationId, UpsertBranchRequest req)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "iam.usp_Branch_Upsert",
                new
                {
                    req.BranchId,
                    OrganizationId = organizationId,
                    req.BranchCode,
                    req.BranchName,
                    req.AddressLine,
                    req.PhoneNumber,
                    req.DefaultWarehouseRef,
                    req.IsHeadquarters,
                    req.IsActive
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IReadOnlyList<dynamic>> GetTenantDomainsAsync(Guid organizationId)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<dynamic>(
                "iam.usp_TenantDomain_GetByOrg",
                new { OrganizationId = organizationId },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<dynamic?> UpsertTenantDomainAsync(Guid organizationId, UpsertTenantDomainRequest req)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "iam.usp_TenantDomain_Upsert",
                new
                {
                    OrganizationId = organizationId,
                    req.DomainType,
                    req.Hostname,
                    req.IsPrimary
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> AssignUserOrgUnitAsync(Guid organizationId, Guid userId, AssignUserOrgUnitRequest req)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "iam.usp_User_AssignOrgUnit",
                new
                {
                    UserId = userId,
                    OrganizationId = organizationId,
                    req.DepartmentId,
                    req.BranchId
                },
                commandType: CommandType.StoredProcedure);
        }
    }
}
