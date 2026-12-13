using System.Data;
using Dapper;
using ERP.BuildingBlocks.Common;
using IdentityService.Data;
using IdentityService.Models;

namespace IdentityService.Repositories
{
    public class IamAdminRepository
    {
        private readonly IdentityDbContext _db;

        public IamAdminRepository(IdentityDbContext db)
        {
            _db = db;
        }

        public async Task<IamOverviewDto> GetOverviewAsync(Guid? organizationId)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<IamOverviewDto>(
                "iam.usp_Admin_GetOverview",
                new { OrganizationId = organizationId },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<List<IamUserItemDto>> GetUsersAsync(Guid? organizationId, string? search)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<IamUserItemDto>(
                "iam.usp_User_GetAll",
                new { OrganizationId = organizationId, Search = search },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<Guid> CreateUserAsync(
            Guid userId,
            CreateIamUserRequest req,
            string passwordHash,
            Guid? actorUserId,
            string? actorUsername)
        {
            using var conn = _db.CreateConnection();
            return await conn.ExecuteScalarAsync<Guid>(
                "iam.usp_User_Create",
                new
                {
                    UserId = userId,
                    req.Username,
                    PasswordHash = passwordHash,
                    req.DisplayName,
                    req.Email,
                    req.PhoneNumber,
                    req.OrganizationId,
                    req.AccountType,
                    ActorUserId = actorUserId,
                    ActorUsername = actorUsername
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task SetUserStatusAsync(Guid userId, bool isActive, bool isLocked, Guid? actorUserId, string? actorUsername, string? correlationId)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "iam.usp_User_SetStatus",
                new
                {
                    UserId = userId,
                    IsActive = isActive,
                    IsLocked = isLocked,
                    ActorUserId = actorUserId,
                    ActorUsername = actorUsername,
                    CorrelationId = correlationId
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<int> UpdateUserRolesAsync(Guid userId, IEnumerable<Guid> roleIds, Guid? actorUserId, string? actorUsername)
        {
            var tvp = new DataTable();
            tvp.Columns.Add("Id", typeof(Guid));
            foreach (var id in roleIds.Distinct())
                tvp.Rows.Add(id);

            var p = new DynamicParameters();
            p.Add("@UserId", userId);
            p.Add("@RoleIds", tvp.AsTableValuedParameter("iam.tt_GuidList"));
            p.Add("@ActorUserId", actorUserId);
            p.Add("@ActorUsername", actorUsername);

            using var conn = _db.CreateConnection();
            var res = await conn.QueryFirstAsync<dynamic>(
                "iam.usp_User_UpdateRoles",
                p,
                commandType: CommandType.StoredProcedure);
            return (int)res.PermissionVersion;
        }

        public async Task<int> SetUserPermissionOverrideAsync(
            Guid userId,
            SetUserPermissionOverrideRequest req,
            Guid? actorUserId,
            string? actorUsername)
        {
            using var conn = _db.CreateConnection();
            var res = await conn.QueryFirstAsync<dynamic>(
                "iam.usp_User_SetPermissionOverride",
                new
                {
                    UserId = userId,
                    req.PermissionCode,
                    req.Effect,
                    req.ExpiresAtUtc,
                    req.Reason,
                    ActorUserId = actorUserId,
                    ActorUsername = actorUsername
                },
                commandType: CommandType.StoredProcedure);
            return (int)res.PermissionVersion;
        }

        public async Task<int> UpdateUserScopeTargetsAsync(
            Guid userId,
            Guid organizationId,
            UpdateUserScopeTargetsRequest req,
            Guid? actorUserId,
            string? actorUsername)
        {
            var whTvp = new DataTable();
            whTvp.Columns.Add("Code", typeof(string));
            whTvp.Columns.Add("DisplayName", typeof(string));
            foreach (var w in req.Warehouses.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase))
                whTvp.Rows.Add(w.Trim(), w.Trim());

            var brTvp = new DataTable();
            brTvp.Columns.Add("Code", typeof(string));
            brTvp.Columns.Add("DisplayName", typeof(string));
            var seenBranches = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var b in req.Branches.Where(x => x != null && !string.IsNullOrWhiteSpace(x.Code)))
            {
                var code = b.Code.Trim();
                if (seenBranches.Add(code))
                    brTvp.Rows.Add(code, string.IsNullOrWhiteSpace(b.DisplayName) ? code : b.DisplayName.Trim());
            }

            var p = new DynamicParameters();
            p.Add("@UserId", userId);
            p.Add("@OrganizationId", organizationId);
            p.Add("@Warehouses", whTvp.AsTableValuedParameter("iam.tt_CodeList"));
            p.Add("@Branches", brTvp.AsTableValuedParameter("iam.tt_CodeList"));
            p.Add("@ActorUserId", actorUserId);
            p.Add("@ActorUsername", actorUsername);

            using var conn = _db.CreateConnection();
            var res = await conn.QueryFirstAsync<dynamic>(
                "iam.usp_User_UpdateScopeTargets",
                p,
                commandType: CommandType.StoredProcedure);
            return (int)res.PermissionVersion;
        }

        public async Task<EffectiveAuthorizationDto?> GetEffectiveAuthorizationAsync(Guid userId)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "iam.usp_User_GetEffectiveAuthorization",
                new { UserId = userId },
                commandType: CommandType.StoredProcedure);

            var user = await multi.ReadFirstOrDefaultAsync<EffectiveAuthorizationDto>();
            if (user == null) return null;

            var perms = await multi.ReadAsync<PermissionCatalogDto>();
            user.Permissions = perms.Select(x => x.PermissionCode).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            var scopes = await multi.ReadAsync<RoleDataScopeItemDto>();
            foreach (var s in scopes)
            {
                if (!string.IsNullOrWhiteSpace(s.ModuleCode))
                    user.ModuleDataScopes[s.ModuleCode] = s.ScopeCode;
            }

            var targets = await multi.ReadAsync<dynamic>();
            foreach (var t in targets)
            {
                string type = (string)t.TargetType;
                string code = (string)t.Code;
                if (type == "WAREHOUSE") user.AllowedWarehouses.Add(code);
                else if (type == "BRANCH") user.AllowedBranches.Add(code);
            }

            return user;
        }

        public async Task<List<IamRoleItemDto>> GetRolesAsync(Guid? organizationId = null, bool isPlatformAdmin = false)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<IamRoleItemDto>(
                "iam.usp_Role_GetAll",
                new { OrganizationId = organizationId, IsPlatformAdmin = isPlatformAdmin },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<Guid> CreateRoleAsync(Guid roleId, CreateRoleRequest req, Guid? organizationId, Guid? actorUserId, string? actorUsername)
        {
            using var conn = _db.CreateConnection();
            return await conn.ExecuteScalarAsync<Guid>(
                "iam.usp_Role_Create",
                new
                {
                    RoleId = roleId,
                    req.RoleCode,
                    req.RoleName,
                    req.Description,
                    OrganizationId = organizationId,
                    ActorUserId = actorUserId,
                    ActorUsername = actorUsername
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<RoleMatrixDto> GetRoleMatrixAsync(Guid roleId)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "iam.usp_Role_GetMatrix",
                new { RoleId = roleId },
                commandType: CommandType.StoredProcedure);

            var role = await multi.ReadFirstAsync<IamRoleItemDto>();
            var perms = (await multi.ReadAsync<string>()).ToList();
            var scopes = (await multi.ReadAsync<RoleDataScopeItemDto>()).ToList();

            return new RoleMatrixDto
            {
                Role = role,
                GrantedPermissions = perms,
                DataScopes = scopes
            };
        }

        public async Task<(int PermissionVersion, int GrantedCount)> UpdateRolePermissionsAsync(
            Guid roleId,
            IEnumerable<string> permissionCodes,
            Guid? organizationId,
            Guid? actorUserId,
            string? actorUsername)
        {
            var tvp = new DataTable();
            tvp.Columns.Add("PermissionCode", typeof(string));
            foreach (var code in permissionCodes.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase))
                tvp.Rows.Add(code.Trim());

            var p = new DynamicParameters();
            p.Add("@RoleId", roleId);
            p.Add("@Permissions", tvp.AsTableValuedParameter("iam.tt_PermissionCodeList"));
            p.Add("@OrganizationId", organizationId);
            p.Add("@ActorUserId", actorUserId);
            p.Add("@ActorUsername", actorUsername);

            using var conn = _db.CreateConnection();
            var res = await conn.QueryFirstAsync<dynamic>(
                "iam.usp_Role_UpdatePermissions",
                p,
                commandType: CommandType.StoredProcedure);

            return ((int)res.PermissionVersion, (int)res.GrantedCount);
        }

        public async Task UpdateRoleDataScopesAsync(
            Guid roleId,
            IEnumerable<RoleDataScopeItemDto> scopes,
            Guid? organizationId,
            Guid? actorUserId,
            string? actorUsername)
        {
            var tvp = new DataTable();
            tvp.Columns.Add("ModuleCode", typeof(string));
            tvp.Columns.Add("ScopeCode", typeof(string));
            var seenModules = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var s in scopes.Where(x => x != null && !string.IsNullOrWhiteSpace(x.ModuleCode) && !string.IsNullOrWhiteSpace(x.ScopeCode)))
            {
                var modCode = s.ModuleCode.Trim().ToUpperInvariant();
                if (seenModules.Add(modCode))
                    tvp.Rows.Add(modCode, s.ScopeCode.Trim().ToUpperInvariant());
            }

            var p = new DynamicParameters();
            p.Add("@RoleId", roleId);
            p.Add("@Scopes", tvp.AsTableValuedParameter("iam.tt_RoleDataScopeList"));
            p.Add("@OrganizationId", organizationId);
            p.Add("@ActorUserId", actorUserId);
            p.Add("@ActorUsername", actorUsername);

            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "iam.usp_Role_UpdateDataScopes",
                p,
                commandType: CommandType.StoredProcedure);
        }

        public async Task<List<PermissionCatalogDto>> GetPermissionsCatalogAsync()
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<PermissionCatalogDto>(
                "iam.usp_Permission_GetAll",
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<List<DataScopeCatalogDto>> GetDataScopesCatalogAsync()
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<DataScopeCatalogDto>(
                "iam.usp_DataScope_GetAll",
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<PagedResult<AuthorizationAuditLogDto>> GetAuditLogsPagedAsync(
            Guid? organizationId, string? actionType, int page, int pageSize)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "iam.usp_AuditLog_GetPaged",
                new { OrganizationId = organizationId, ActionType = actionType, Page = page, PageSize = pageSize },
                commandType: CommandType.StoredProcedure);

            var items = (await multi.ReadAsync<AuthorizationAuditLogDto>()).ToList();
            var total = await multi.ReadFirstAsync<int>();
            return new PagedResult<AuthorizationAuditLogDto> { Items = items, Page = page, PageSize = pageSize, TotalCount = total };
        }
    }
}
