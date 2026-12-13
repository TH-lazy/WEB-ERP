using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;
using IdentityService.Models;
using IdentityService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityService.Controllers
{
    [ApiController]
    [Route("api/users")]
    public class UsersController : ControllerBase
    {
        private readonly IamAdminService _svc;
        private readonly AuthService _authSvc;
        private readonly TenantContext _tenant;
        private readonly CurrentUserContext _current;

        public UsersController(IamAdminService svc, AuthService authSvc, TenantContext tenant, CurrentUserContext current)
        {
            _svc = svc;
            _authSvc = authSvc;
            _tenant = tenant;
            _current = current;
        }

        [HttpGet]
        [Authorize(Policy = "identity.users.manage")]
        public async Task<IActionResult> GetAll([FromQuery] string? search = null)
        {
            var data = await _svc.GetUsersAsync(_tenant.OrganizationId, search);
            return Ok(ApiResponse<List<IamUserItemDto>>.Ok(data, "Lấy danh sách tài khoản thành công."));
        }

        [HttpPost]
        [Authorize(Policy = "identity.users.manage")]
        public async Task<IActionResult> Create([FromBody] CreateIamUserRequest req)
        {
            req.OrganizationId ??= _tenant.OrganizationId;
            var id = await _svc.CreateUserAsync(req, _current.UserId, _current.Username);
            return Ok(ApiResponse<object>.Ok(new { userId = id }, "Tạo tài khoản thành công."));
        }

        [HttpPatch("{id:guid}/status")]
        [Authorize(Policy = "identity.users.manage")]
        public async Task<IActionResult> SetStatus(Guid id, [FromBody] UpdateUserStatusRequest req)
        {
            var cid = HttpContext.Items[ERP.BuildingBlocks.Middleware.CorrelationIdMiddleware.HeaderName]?.ToString();
            await _svc.SetUserStatusAsync(id, req.IsActive, req.IsLocked, _current.UserId, _current.Username, cid);
            return Ok(ApiResponse<object>.Ok(new { userId = id, req.IsActive, req.IsLocked }, "Cập nhật trạng thái tài khoản thành công."));
        }

        [HttpPost("{id:guid}/sessions/revoke-all")]
        [Authorize(Policy = "identity.sessions.manage")]
        public async Task<IActionResult> ForceLogoutUser(Guid id)
        {
            var cid = HttpContext.Items[ERP.BuildingBlocks.Middleware.CorrelationIdMiddleware.HeaderName]?.ToString();
            var count = await _authSvc.RevokeAllSessionsAsync(id, _current.UserId, _current.Username, cid);
            return Ok(ApiResponse<object>.Ok(new { userId = id, revokedCount = count }, "Đã cưỡng bức đăng xuất toàn bộ phiên của người dùng."));
        }

        [HttpPut("{id:guid}/roles")]
        [Authorize(Policy = "identity.users.manage")]
        public async Task<IActionResult> UpdateRoles(Guid id, [FromBody] UpdateUserRolesRequest req)
        {
            var ver = await _svc.UpdateUserRolesAsync(id, req, _current.UserId, _current.Username, _current.Roles, _current.Permissions);
            return Ok(ApiResponse<object>.Ok(new { userId = id, permissionVersion = ver }, "Cập nhật vai trò người dùng thành công."));
        }

        [HttpPut("{id:guid}/permissions/override")]
        [Authorize(Policy = "identity.permissions.manage")]
        public async Task<IActionResult> SetPermissionOverride(Guid id, [FromBody] SetUserPermissionOverrideRequest req)
        {
            var ver = await _svc.SetUserPermissionOverrideAsync(id, req, _current.UserId, _current.Username, _current.Roles, _current.Permissions);
            return Ok(ApiResponse<object>.Ok(new { userId = id, permissionVersion = ver }, "Cập nhật quyền ngoại lệ thành công."));
        }

        [HttpPut("{id:guid}/scopes")]
        [Authorize(Policy = "identity.permissions.manage")]
        public async Task<IActionResult> UpdateScopeTargets(Guid id, [FromBody] UpdateUserScopeTargetsRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu ngữ cảnh OrganizationId hợp lệ.", ErrorCodes.ValidationError));
            var ver = await _svc.UpdateUserScopeTargetsAsync(id, _tenant.OrganizationId.Value, req, _current.UserId, _current.Username);
            return Ok(ApiResponse<object>.Ok(new { userId = id, permissionVersion = ver }, "Cập nhật phạm vi Kho/Chi nhánh thành công."));
        }

        [HttpGet("{id:guid}/effective-authorization")]
        [Authorize(Policy = "identity.users.manage")]
        public async Task<IActionResult> GetEffective(Guid id)
        {
            var data = await _svc.GetEffectiveAuthorizationAsync(id);
            return Ok(ApiResponse<EffectiveAuthorizationDto>.Ok(data, "Lấy quyền & phạm vi hiệu lực thành công."));
        }
    }

    [ApiController]
    [Route("api/roles")]
    public class RolesController : ControllerBase
    {
        private readonly IamAdminService _svc;
        private readonly TenantContext _tenant;
        private readonly CurrentUserContext _current;

        public RolesController(IamAdminService svc, TenantContext tenant, CurrentUserContext current)
        {
            _svc = svc;
            _tenant = tenant;
            _current = current;
        }

        [HttpGet]
        [Authorize(Policy = "identity.roles.manage")]
        public async Task<IActionResult> GetAll()
        {
            var data = await _svc.GetRolesAsync(_tenant.OrganizationId, _tenant.IsPlatformAdmin);
            return Ok(ApiResponse<List<IamRoleItemDto>>.Ok(data, "Lấy danh sách vai trò thành công."));
        }

        [HttpPost]
        [Authorize(Policy = "identity.roles.manage")]
        public async Task<IActionResult> Create([FromBody] CreateRoleRequest req)
        {
            var id = await _svc.CreateRoleAsync(req, _tenant.OrganizationId, _current.UserId, _current.Username);
            return Ok(ApiResponse<object>.Ok(new { roleId = id }, "Tạo vai trò thành công."));
        }

        [HttpGet("{id:guid}/matrix")]
        [Authorize(Policy = "identity.roles.manage")]
        public async Task<IActionResult> GetMatrix(Guid id)
        {
            var data = await _svc.GetRoleMatrixAsync(id);
            return Ok(ApiResponse<RoleMatrixDto>.Ok(data, "Lấy ma trận phân quyền thành công."));
        }

        [HttpPut("{id:guid}/permissions")]
        [Authorize(Policy = "identity.permissions.manage")]
        public async Task<IActionResult> UpdatePermissions(Guid id, [FromBody] UpdateRolePermissionsRequest req)
        {
            var (ver, count) = await _svc.UpdateRolePermissionsAsync(id, req, _tenant.OrganizationId, _current.UserId, _current.Username, _current.Roles, _current.Permissions);
            return Ok(ApiResponse<object>.Ok(new { roleId = id, permissionVersion = ver, grantedCount = count }, "Cập nhật quyền vai trò thành công."));
        }

        [HttpPut("{id:guid}/data-scopes")]
        [Authorize(Policy = "identity.permissions.manage")]
        public async Task<IActionResult> UpdateDataScopes(Guid id, [FromBody] UpdateRoleDataScopesRequest req)
        {
            await _svc.UpdateRoleDataScopesAsync(id, req, _tenant.OrganizationId, _current.UserId, _current.Username);
            return Ok(ApiResponse<object>.Ok(new { roleId = id }, "Cập nhật phạm vi dữ liệu vai trò thành công."));
        }
    }

    [ApiController]
    public class PermissionsAndMeController : ControllerBase
    {
        private readonly IamAdminService _svc;
        private readonly TenantContext _tenant;
        private readonly CurrentUserContext _current;

        public PermissionsAndMeController(IamAdminService svc, TenantContext tenant, CurrentUserContext current)
        {
            _svc = svc;
            _tenant = tenant;
            _current = current;
        }

        [HttpGet("/api/permissions")]
        [Authorize(Policy = "identity.roles.manage")]
        public async Task<IActionResult> GetPermissionCatalog()
        {
            var data = await _svc.GetPermissionsCatalogAsync();
            return Ok(ApiResponse<List<PermissionCatalogDto>>.Ok(data, "Lấy danh mục quyền chuẩn thành công."));
        }

        [HttpGet("/api/data-scopes")]
        [Authorize(Policy = "identity.roles.manage")]
        public async Task<IActionResult> GetDataScopes()
        {
            var data = await _svc.GetDataScopesCatalogAsync();
            return Ok(ApiResponse<List<DataScopeCatalogDto>>.Ok(data, "Lấy danh mục phạm vi dữ liệu thành công."));
        }

        [HttpGet("/api/iam/overview")]
        [Authorize(Policy = "identity.roles.manage")]
        public async Task<IActionResult> GetOverview()
        {
            var data = await _svc.GetOverviewAsync(_tenant.OrganizationId);
            return Ok(ApiResponse<IamOverviewDto>.Ok(data, "Lấy tổng quan phân quyền thành công."));
        }

        [HttpGet("/api/me/permissions")]
        [Authorize]
        public async Task<IActionResult> GetMyPermissions()
        {
            if (!_current.UserId.HasValue)
                return Unauthorized(ApiResponse<object>.Fail("Chưa xác thực người dùng."));
            var data = await _svc.GetEffectiveAuthorizationAsync(_current.UserId.Value);
            return Ok(ApiResponse<EffectiveAuthorizationDto>.Ok(data, "Lấy quyền hiệu lực hiện tại thành công."));
        }

        [HttpGet("/api/me/navigation")]
        [Authorize]
        public async Task<IActionResult> GetMyNavigation()
        {
            if (!_current.UserId.HasValue)
                return Unauthorized(ApiResponse<object>.Fail("Chưa xác thực người dùng."));

            var eff = await _svc.GetEffectiveAuthorizationAsync(_current.UserId.Value);
            var set = new HashSet<string>(eff.Permissions, StringComparer.OrdinalIgnoreCase);

            var groups = new List<string>();
            if (set.Any(p => p.StartsWith("purchase.", StringComparison.OrdinalIgnoreCase)) || set.Contains("inventory.stock.receipt"))
                groups.Add("PURCHASE");
            if (set.Any(p => p.StartsWith("product.", StringComparison.OrdinalIgnoreCase) || p.StartsWith("inventory.", StringComparison.OrdinalIgnoreCase) || p.StartsWith("identity.", StringComparison.OrdinalIgnoreCase) || p.StartsWith("settings.", StringComparison.OrdinalIgnoreCase)))
                groups.Add("MANAGE");
            if (set.Any(p => p.StartsWith("report.", StringComparison.OrdinalIgnoreCase)))
                groups.Add("REPORT");
            if (set.Any(p => p.StartsWith("order.", StringComparison.OrdinalIgnoreCase) || p.StartsWith("crm.", StringComparison.OrdinalIgnoreCase)))
                groups.Add("SALES");

            return Ok(ApiResponse<object>.Ok(new
            {
                groups,
                permissions = eff.Permissions,
                moduleDataScopes = eff.ModuleDataScopes,
                allowedWarehouses = eff.AllowedWarehouses,
                allowedBranches = eff.AllowedBranches
            }, "Lấy cấu trúc điều hướng theo phân quyền thành công."));
        }

        [HttpGet("/api/audit-logs")]
        [Authorize(Policy = "identity.audit.view")]
        public async Task<IActionResult> GetAuditLogs([FromQuery] string? actionType = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 30)
        {
            var data = await _svc.GetAuditLogsPagedAsync(_tenant.OrganizationId, actionType, page, pageSize);
            return Ok(ApiResponse<PagedResult<AuthorizationAuditLogDto>>.Ok(data, "Lấy nhật ký thay đổi phân quyền thành công."));
        }
    }
}
