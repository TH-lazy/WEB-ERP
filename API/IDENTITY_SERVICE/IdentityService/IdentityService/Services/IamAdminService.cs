using ERP.BuildingBlocks.Caching;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Security.Authorization;
using IdentityService.Infrastructure.Security;
using IdentityService.Models;
using IdentityService.Repositories;
using Microsoft.Data.SqlClient;

namespace IdentityService.Services
{
    public class IamAdminService
    {
        private readonly IamAdminRepository _repo;
        private readonly IAppCacheService _cache;
        private readonly SaaSAppService? _saas;

        public IamAdminService(IamAdminRepository repo, IAppCacheService cache, SaaSAppService? saas = null)
        {
            _repo = repo;
            _cache = cache;
            _saas = saas;
        }

        public Task<IamOverviewDto> GetOverviewAsync(Guid? organizationId) =>
            _repo.GetOverviewAsync(organizationId);

        public Task<List<IamUserItemDto>> GetUsersAsync(Guid? organizationId, string? search) =>
            _repo.GetUsersAsync(organizationId, search);

        public async Task<Guid> CreateUserAsync(CreateIamUserRequest req, Guid? actorUserId, string? actorUsername)
        {
            if (string.IsNullOrWhiteSpace(req.Username) || string.IsNullOrWhiteSpace(req.Password))
                throw new BusinessException("Username và Password không được để trống.");
            if (req.Password.Length < 6)
                throw new BusinessException("Mật khẩu tối thiểu 6 ký tự.");

            // V12.0 Quota Enforcement: kiểm tra hạn mức MaxUsers theo gói License trước khi tạo nhân viên mới
            if (_saas != null && req.OrganizationId.HasValue && req.OrganizationId.Value != Guid.Empty
                && string.Equals(req.AccountType, "STAFF", StringComparison.OrdinalIgnoreCase))
            {
                await _saas.EnforceQuotaOrThrowAsync(req.OrganizationId.Value, "USERS", 1);
            }

            var userId = Guid.NewGuid();
            var hash = JwtTokenService.HashPassword(req.Password);

            bool userCreated = false;
            try
            {
                await _repo.CreateUserAsync(userId, req, hash, actorUserId, actorUsername);
                userCreated = true;
                if (req.RoleIds.Count > 0)
                    await _repo.UpdateUserRolesAsync(userId, req.RoleIds, actorUserId, actorUsername);
                if (_saas != null && req.OrganizationId.HasValue && (req.DepartmentId.HasValue || req.BranchId.HasValue))
                {
                    await _saas.AssignUserOrgUnitAsync(req.OrganizationId.Value, userId, new AssignUserOrgUnitRequest
                    {
                        DepartmentId = req.DepartmentId,
                        BranchId = req.BranchId
                    });
                }
                return userId;
            }
            catch (SqlException ex)
            {
                if (userCreated)
                {
                    try { await _repo.SetUserStatusAsync(userId, isActive: false, isLocked: true, actorUserId, actorUsername, "rollback-create-user"); }
                    catch { /* Best-effort disable orphan account */ }
                }
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task SetUserStatusAsync(Guid userId, bool isActive, bool isLocked, Guid? actorUserId, string? actorUsername, string? correlationId)
        {
            try
            {
                await _repo.SetUserStatusAsync(userId, isActive, isLocked, actorUserId, actorUsername, correlationId);
                await InvalidateUserPermissionCacheAsync(userId);
            }
            catch (SqlException ex) when (ex.Number == 50001)
            {
                throw new NotFoundException(ex.Message);
            }
            catch (SqlException ex) when (ex.Number == 50002)
            {
                throw new BusinessException(ex.Message);
            }
        }

        public async Task<int> UpdateUserRolesAsync(
            Guid userId,
            UpdateUserRolesRequest req,
            Guid? actorUserId,
            string? actorUsername,
            IReadOnlyList<string>? actorRoles = null,
            IReadOnlyList<string>? actorPermissions = null)
        {
            if (actorRoles != null && actorPermissions != null)
            {
                var (allowed, reason) = PermissionEvaluator.EvaluatePrivilegeCeiling(
                    actorUserId, userId, actorRoles, actorPermissions, Array.Empty<string>());
                if (!allowed)
                    throw new ForbiddenException(reason ?? "Không được tự thay đổi vai trò của bản thân.");
            }

            try
            {
                var ver = await _repo.UpdateUserRolesAsync(userId, req.RoleIds, actorUserId, actorUsername);
                await InvalidateUserPermissionCacheAsync(userId);
                return ver;
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<int> SetUserPermissionOverrideAsync(
            Guid userId,
            SetUserPermissionOverrideRequest req,
            Guid? actorUserId,
            string? actorUsername,
            IReadOnlyList<string>? actorRoles = null,
            IReadOnlyList<string>? actorPermissions = null)
        {
            if (actorRoles != null && actorPermissions != null && string.Equals(req.Effect, "ALLOW", StringComparison.OrdinalIgnoreCase))
            {
                var (allowed, reason) = PermissionEvaluator.EvaluatePrivilegeCeiling(
                    actorUserId, userId, actorRoles, actorPermissions, new[] { req.PermissionCode });
                if (!allowed)
                    throw new ForbiddenException(reason ?? "Không thể cấp quyền vượt quá phạm vi của bạn.");
            }

            try
            {
                var ver = await _repo.SetUserPermissionOverrideAsync(userId, req, actorUserId, actorUsername);
                await InvalidateUserPermissionCacheAsync(userId);
                return ver;
            }
            catch (SqlException ex) when (ex.Number == 50001)
            {
                throw new NotFoundException(ex.Message);
            }
            catch (SqlException ex) when (ex.Number == 50002)
            {
                throw new BusinessException(ex.Message);
            }
        }

        public async Task<int> UpdateUserScopeTargetsAsync(
            Guid userId, Guid organizationId, UpdateUserScopeTargetsRequest req, Guid? actorUserId, string? actorUsername)
        {
            try
            {
                var ver = await _repo.UpdateUserScopeTargetsAsync(userId, organizationId, req, actorUserId, actorUsername);
                await InvalidateUserPermissionCacheAsync(userId);
                return ver;
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<EffectiveAuthorizationDto> GetEffectiveAuthorizationAsync(Guid userId)
        {
            var data = await _repo.GetEffectiveAuthorizationAsync(userId)
                ?? throw new NotFoundException("Không tìm thấy tài khoản người dùng.");

            await _cache.SetAsync($"iam:perm:{userId:N}", new EffectivePermissionSnapshot
            {
                UserId = data.UserId,
                PermissionVersion = data.PermissionVersion,
                AllowedPermissions = new HashSet<string>(data.Permissions, StringComparer.OrdinalIgnoreCase),
                ModuleDataScopes = data.ModuleDataScopes,
                AllowedWarehouses = data.AllowedWarehouses,
                AllowedBranches = data.AllowedBranches
            }, TimeSpan.FromMinutes(10));

            return data;
        }

        public Task<List<IamRoleItemDto>> GetRolesAsync(Guid? organizationId = null, bool isPlatformAdmin = false) =>
            _repo.GetRolesAsync(organizationId, isPlatformAdmin);

        public async Task<Guid> CreateRoleAsync(CreateRoleRequest req, Guid? organizationId, Guid? actorUserId, string? actorUsername)
        {
            if (string.IsNullOrWhiteSpace(req.RoleCode) || string.IsNullOrWhiteSpace(req.RoleName))
                throw new BusinessException("RoleCode và RoleName không được để trống.");

            try
            {
                return await _repo.CreateRoleAsync(Guid.NewGuid(), req, organizationId, actorUserId, actorUsername);
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<RoleMatrixDto> GetRoleMatrixAsync(Guid roleId)
        {
            try
            {
                return await _repo.GetRoleMatrixAsync(roleId);
            }
            catch (SqlException ex) when (ex.Number == 50001)
            {
                throw new NotFoundException(ex.Message);
            }
        }

        public async Task<(int PermissionVersion, int GrantedCount)> UpdateRolePermissionsAsync(
            Guid roleId,
            UpdateRolePermissionsRequest req,
            Guid? organizationId,
            Guid? actorUserId,
            string? actorUsername,
            IReadOnlyList<string>? actorRoles = null,
            IReadOnlyList<string>? actorPermissions = null)
        {
            if (actorRoles != null && actorPermissions != null)
            {
                var (allowed, reason) = PermissionEvaluator.EvaluatePrivilegeCeiling(
                    actorUserId, Guid.Empty, actorRoles, actorPermissions, req.PermissionCodes);
                if (!allowed)
                    throw new ForbiddenException(reason ?? "Không thể gán quyền cho vai trò vượt quá quyền hạn của bạn.");
            }

            try
            {
                var matrix = await _repo.GetRoleMatrixAsync(roleId);
                var isPlatformSuper = actorRoles?.Any(r => string.Equals(r, "SYS_ADMIN", StringComparison.OrdinalIgnoreCase)) ?? false;
                if (matrix.Role.IsSystemRole && !isPlatformSuper)
                    throw new ForbiddenException("Chỉ Quản trị Nền tảng (SYS_ADMIN) mới được phép chỉnh sửa Vai trò Hệ thống (IsSystemRole).");

                var res = await _repo.UpdateRolePermissionsAsync(roleId, req.PermissionCodes, organizationId, actorUserId, actorUsername);
                await _cache.RemoveAsync("iam:permissions:catalog");
                return res;
            }
            catch (SqlException ex) when (ex.Number == 50001)
            {
                throw new NotFoundException(ex.Message);
            }
        }

        public async Task UpdateRoleDataScopesAsync(
            Guid roleId, UpdateRoleDataScopesRequest req, Guid? organizationId, Guid? actorUserId, string? actorUsername)
        {
            try
            {
                await _repo.UpdateRoleDataScopesAsync(roleId, req.Scopes, organizationId, actorUserId, actorUsername);
            }
            catch (SqlException ex) when (ex.Number == 50001)
            {
                throw new NotFoundException(ex.Message);
            }
        }

        public async Task<List<PermissionCatalogDto>> GetPermissionsCatalogAsync() =>
            await _cache.GetOrSetAsync("iam:permissions:catalog", () => _repo.GetPermissionsCatalogAsync(), TimeSpan.FromMinutes(10))
            ?? new List<PermissionCatalogDto>();

        public async Task<List<DataScopeCatalogDto>> GetDataScopesCatalogAsync() =>
            await _cache.GetOrSetAsync("iam:datascopes:catalog", () => _repo.GetDataScopesCatalogAsync(), TimeSpan.FromMinutes(30))
            ?? new List<DataScopeCatalogDto>();

        public Task<PagedResult<AuthorizationAuditLogDto>> GetAuditLogsPagedAsync(
            Guid? organizationId, string? actionType, int page, int pageSize) =>
            _repo.GetAuditLogsPagedAsync(organizationId, actionType, page, pageSize);

        private Task InvalidateUserPermissionCacheAsync(Guid userId) =>
            _cache.RemoveAsync($"iam:perm:{userId:N}");
    }
}
