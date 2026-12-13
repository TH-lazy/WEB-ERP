namespace IdentityService.Models
{
    public class IamOverviewDto
    {
        public int TotalStaffUsers { get; set; }
        public int ActiveStaffUsers { get; set; }
        public int TotalRoles { get; set; }
        public int TotalPermissions { get; set; }
        public int TotalBranches { get; set; }
        public int TotalWarehouses { get; set; }
        public int TotalAuditLogs { get; set; }
    }

    public class IamUserItemDto
    {
        public Guid UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public Guid? OrganizationId { get; set; }
        public string? OrganizationCode { get; set; }
        public string? OrganizationName { get; set; }
        public Guid? DepartmentId { get; set; }
        public string? DepartmentCode { get; set; }
        public string? DepartmentName { get; set; }
        public Guid? BranchId { get; set; }
        public string? BranchCode { get; set; }
        public string? BranchName { get; set; }
        public bool MustChangePassword { get; set; }
        public string AccountType { get; set; } = "STAFF";
        public bool IsActive { get; set; }
        public bool IsLocked { get; set; }
        public int PermissionVersion { get; set; }
        public DateTime? LastLoginAtUtc { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public string? RoleCodes { get; set; }
        public string? WarehouseRefs { get; set; }
        public string? BranchCodes { get; set; }
    }

    public class CreateIamUserRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public Guid? OrganizationId { get; set; }
        public string AccountType { get; set; } = "STAFF";
        public Guid? DepartmentId { get; set; }
        public Guid? BranchId { get; set; }
        public List<Guid> RoleIds { get; set; } = new();
    }

    public class UpdateUserRolesRequest
    {
        public List<Guid> RoleIds { get; set; } = new();
    }

    public class SetUserPermissionOverrideRequest
    {
        public string PermissionCode { get; set; } = string.Empty;
        public string Effect { get; set; } = "DENY"; // ALLOW | DENY | REMOVE
        public DateTime? ExpiresAtUtc { get; set; }
        public string? Reason { get; set; }
    }

    public class UpdateUserScopeTargetsRequest
    {
        public List<string> Warehouses { get; set; } = new();
        public List<BranchTargetDto> Branches { get; set; } = new();
    }

    public class BranchTargetDto
    {
        public string Code { get; set; } = string.Empty;
        public string? DisplayName { get; set; }
    }

    public class IamRoleItemDto
    {
        public Guid RoleId { get; set; }
        public string RoleCode { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsSystemRole { get; set; }
        public bool IsActive { get; set; }
        public int PermissionVersion { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public int UserCount { get; set; }
        public int PermissionCount { get; set; }
    }

    public class CreateRoleRequest
    {
        public string RoleCode { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;
        public string? Description { get; set; }
    }

    public class UpdateRolePermissionsRequest
    {
        public List<string> PermissionCodes { get; set; } = new();
    }

    public class RoleDataScopeItemDto
    {
        public string ModuleCode { get; set; } = string.Empty;
        public string ScopeCode { get; set; } = "TENANT";
        public string? ScopeName { get; set; }
    }

    public class UpdateRoleDataScopesRequest
    {
        public List<RoleDataScopeItemDto> Scopes { get; set; } = new();
    }

    public class RoleMatrixDto
    {
        public IamRoleItemDto Role { get; set; } = new();
        public List<string> GrantedPermissions { get; set; } = new();
        public List<RoleDataScopeItemDto> DataScopes { get; set; } = new();
    }

    public class PermissionCatalogDto
    {
        public Guid PermissionId { get; set; }
        public string PermissionCode { get; set; } = string.Empty;
        public string PermissionName { get; set; } = string.Empty;
        public string ModuleCode { get; set; } = string.Empty;
        public string ModuleName { get; set; } = string.Empty;
        public string ResourceCode { get; set; } = string.Empty;
        public string ActionCode { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsSystemPermission { get; set; }
    }

    public class DataScopeCatalogDto
    {
        public Guid DataScopeId { get; set; }
        public string ScopeCode { get; set; } = string.Empty;
        public string ScopeName { get; set; } = string.Empty;
        public int Priority { get; set; }
        public string? Description { get; set; }
    }

    public class EffectiveAuthorizationDto
    {
        public Guid UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? DisplayName { get; set; }
        public Guid? OrganizationId { get; set; }
        public string AccountType { get; set; } = "STAFF";
        public int PermissionVersion { get; set; } = 1;
        public List<string> Permissions { get; set; } = new();
        public Dictionary<string, string> ModuleDataScopes { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public List<string> AllowedWarehouses { get; set; } = new();
        public List<string> AllowedBranches { get; set; } = new();
    }

    public class AuthorizationAuditLogDto
    {
        public long AuditId { get; set; }
        public Guid? OrganizationId { get; set; }
        public Guid? ActorUserId { get; set; }
        public string? ActorUsername { get; set; }
        public string ActionType { get; set; } = string.Empty;
        public string TargetType { get; set; } = string.Empty;
        public string TargetId { get; set; } = string.Empty;
        public string? TargetName { get; set; }
        public string? BeforeJson { get; set; }
        public string? AfterJson { get; set; }
        public string? IpAddress { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }
}
