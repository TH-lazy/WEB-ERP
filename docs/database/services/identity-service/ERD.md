# IdentityService — 12. Entity Relationship Diagram (ERD)

> Sơ đồ dưới đây chỉ biểu diễn **Khóa ngoại vật lý (Physical Foreign Keys)** nội bộ của `Shop_IdentityDb`. Các tham chiếu logic xuyên service KHÔNG được vẽ thành FK vật lý (xem mục 21 tại [INTEGRATION.md](./INTEGRATION.md)).

```mermaid
erDiagram
    iam_AuditLogs {
        bigint AuditId PK
        uniqueidentifier ActorUserId
        varchar ActionCode
        varchar TargetType
        varchar TargetId
    }
    iam_AuthorizationAuditLogs {
        bigint AuditId PK
        uniqueidentifier OrganizationId
        uniqueidentifier ActorUserId
        varchar ActorUsername
        varchar ActionType
    }
    iam_DataScopes {
        uniqueidentifier DataScopeId PK
        varchar ScopeCode
        nvarchar ScopeName
        int Priority
        nvarchar Description
        bit IsActive
    }
    iam_Ecosystems {
        uniqueidentifier EcosystemId PK
        varchar EcosystemCode
        nvarchar EcosystemName
        bit SharedLoyaltyEnabled
        decimal PointsPerVnd
        bit IsActive
    }
    iam_LoginAuditLogs {
        bigint LoginAuditId PK
        uniqueidentifier UserId
        varchar Username
        datetime2 LoginTimeUtc
        bit IsSuccess
    }
    iam_Menus {
        uniqueidentifier MenuId PK
        uniqueidentifier ParentMenuId FK
        uniqueidentifier ModuleId FK
        varchar MenuCode
        nvarchar MenuName
        bit IsActive
    }
    iam_MigrationHistory {
        bigint MigrationId PK
        varchar MigrationCode
        nvarchar MigrationName
        datetime2 AppliedAtUtc
        varchar AppliedBy
    }
    iam_Modules {
        uniqueidentifier ModuleId PK
        varchar ModuleCode
        nvarchar ModuleName
        nvarchar Description
        int DisplayOrder
        bit IsActive
    }
    iam_OrganizationIndustries {
        uniqueidentifier OrganizationId PK,FK
        varchar IndustryCode PK
        nvarchar IndustryName
        int DisplayOrder
        bit IsActive
    }
    iam_Organizations {
        uniqueidentifier OrganizationId PK
        varchar OrganizationCode
        nvarchar OrganizationName
        varchar Slug
        nvarchar Tagline
        bit IsActive
    }
    iam_PasswordHistories {
        bigint PasswordHistoryId PK
        uniqueidentifier UserId FK
        varchar PasswordHash
        datetime2 CreatedAtUtc
    }
    iam_PasswordResetTokens {
        uniqueidentifier TokenId PK
        uniqueidentifier UserId FK
        varchar TokenHash
        datetime2 ExpiresAtUtc
        datetime2 UsedAtUtc
    }
    iam_Permissions {
        uniqueidentifier PermissionId PK
        varchar PermissionCode
        nvarchar PermissionName
        varchar ModuleCode
        varchar ActionCode
        bit IsActive
    }
    iam_RefreshTokens {
        uniqueidentifier RefreshTokenId PK
        uniqueidentifier UserId FK
        uniqueidentifier SessionId FK
        varchar TokenHash
        datetime2 IssuedAtUtc
    }
    iam_Resources {
        uniqueidentifier ResourceId PK
        varchar ModuleCode
        varchar ResourceCode
        nvarchar ResourceName
        int DisplayOrder
        bit IsActive
    }
    iam_RoleDataScopes {
        uniqueidentifier RoleDataScopeId PK
        uniqueidentifier RoleId FK
        varchar ModuleCode
        varchar ScopeCode FK
        nvarchar CustomFilterJson
        bit IsActive
    }
    iam_RolePermissions {
        uniqueidentifier RolePermissionId PK
        uniqueidentifier RoleId FK
        uniqueidentifier PermissionId FK
        datetime2 AssignedAtUtc
        uniqueidentifier AssignedBy
        bit IsActive
    }
    iam_Roles {
        uniqueidentifier RoleId PK
        varchar RoleCode
        nvarchar RoleName
        nvarchar Description
        bit IsSystemRole
        bit IsActive
        uniqueidentifier OrganizationId
    }
    iam_SecurityPolicies {
        uniqueidentifier PolicyId PK
        varchar PolicyCode
        varchar TenantRef
        int MinPasswordLength
        bit RequireUppercase
        bit IsActive
        timestamp RowVer
    }
    iam_UserBranches {
        uniqueidentifier UserId PK,FK
        uniqueidentifier OrganizationId PK
        varchar BranchCode PK
        nvarchar BranchName
        bit IsActive
    }
    iam_UserDataScopes {
        uniqueidentifier UserDataScopeId PK
        uniqueidentifier UserId FK
        varchar ModuleCode
        varchar ScopeCode FK
        nvarchar CustomFilterJson
        bit IsActive
    }
    iam_UserMfaMethods {
        uniqueidentifier MfaMethodId PK
        uniqueidentifier UserId FK
        varchar MethodType
        varchar SecretBase32
        bit IsEnabled
    }
    iam_UserPermissions {
        uniqueidentifier UserPermissionId PK
        uniqueidentifier UserId FK
        uniqueidentifier PermissionId FK
        varchar Effect
        datetime2 ExpiresAtUtc
        bit IsActive
    }
    iam_UserRecoveryCodes {
        uniqueidentifier RecoveryCodeId PK
        uniqueidentifier UserId FK
        varchar CodeHash
        datetime2 UsedAtUtc
        datetime2 CreatedAtUtc
    }
    iam_UserRoles {
        uniqueidentifier UserRoleId PK
        uniqueidentifier UserId FK
        uniqueidentifier RoleId FK
        datetime2 AssignedAtUtc
        uniqueidentifier AssignedBy
        bit IsActive
    }
    iam_UserRoleScopes {
        uniqueidentifier UserRoleScopeId PK
        uniqueidentifier UserId FK
        uniqueidentifier RoleId FK
        uniqueidentifier OrganizationId
        varchar ModuleCode
        bit IsActive
    }
    iam_Users {
        uniqueidentifier UserId PK
        varchar Username
        varchar NormalizedUsername
        varchar PasswordHash
        varchar PasswordSalt
        bit IsActive
        timestamp RowVer
        uniqueidentifier OrganizationId
    }
    iam_UserSessions {
        uniqueidentifier SessionId PK
        uniqueidentifier UserId FK
        datetime2 LoginAtUtc
        datetime2 LogoutAtUtc
        datetime2 ExpiredAtUtc
    }
    iam_UserTenants {
        uniqueidentifier UserId PK,FK
        uniqueidentifier OrganizationId PK,FK
        bit IsDefault
        bit IsActive
        datetime2 AssignedAtUtc
    }
    iam_UserWarehouses {
        uniqueidentifier UserId PK,FK
        uniqueidentifier OrganizationId PK
        varchar WarehouseRef PK
        bit IsActive
        datetime2 AssignedAtUtc
    }
    msg_OutboxMessages {
        uniqueidentifier OutboxId PK
        varchar EventType
        varchar AggregateId
        nvarchar PayloadJson
        varchar Status
    }
    iam_Modules ||--}| iam_Menus : "ModuleId"
    iam_Menus ||--o{ iam_Menus : "ParentMenuId"
    iam_Organizations ||--}| iam_OrganizationIndustries : "OrganizationId"
    iam_Users ||--}| iam_PasswordHistories : "UserId"
    iam_Users ||--}| iam_PasswordResetTokens : "UserId"
    iam_UserSessions ||--}| iam_RefreshTokens : "SessionId"
    iam_Users ||--}| iam_RefreshTokens : "UserId"
    iam_Roles ||--}| iam_RoleDataScopes : "RoleId"
    iam_DataScopes ||--}| iam_RoleDataScopes : "ScopeCode"
    iam_Permissions ||--}| iam_RolePermissions : "PermissionId"
    iam_Roles ||--}| iam_RolePermissions : "RoleId"
    iam_Users ||--}| iam_UserBranches : "UserId"
    iam_DataScopes ||--}| iam_UserDataScopes : "ScopeCode"
    iam_Users ||--}| iam_UserDataScopes : "UserId"
    iam_Users ||--}| iam_UserMfaMethods : "UserId"
    iam_Permissions ||--}| iam_UserPermissions : "PermissionId"
    iam_Users ||--}| iam_UserPermissions : "UserId"
    iam_Users ||--}| iam_UserRecoveryCodes : "UserId"
    iam_Roles ||--}| iam_UserRoles : "RoleId"
    iam_Users ||--}| iam_UserRoles : "UserId"
    iam_Roles ||--}| iam_UserRoleScopes : "RoleId"
    iam_Users ||--}| iam_UserRoleScopes : "UserId"
    iam_Users ||--}| iam_UserSessions : "UserId"
    iam_Organizations ||--}| iam_UserTenants : "OrganizationId"
    iam_Users ||--}| iam_UserTenants : "UserId"
    iam_Users ||--}| iam_UserWarehouses : "UserId"
```

## Danh sách Quan hệ Khóa ngoại Vật lý (26 quan hệ)

| Source Table | Source Columns | Target Table | Target Columns | Cardinality | Optional | Kind | Delete Behavior |
| --- | --- | --- | --- | --- | --- | --- | --- |
| iam.Menus | ModuleId | iam.Modules | ModuleId | 1..N : 1 | No | Physical FK | NO_ACTION |
| iam.Menus | ParentMenuId | iam.Menus | MenuId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
| iam.OrganizationIndustries | OrganizationId | iam.Organizations | OrganizationId | 1..N : 1 | No | Physical FK | NO_ACTION |
| iam.PasswordHistories | UserId | iam.Users | UserId | 1..N : 1 | No | Physical FK | NO_ACTION |
| iam.PasswordResetTokens | UserId | iam.Users | UserId | 1..N : 1 | No | Physical FK | NO_ACTION |
| iam.RefreshTokens | SessionId | iam.UserSessions | SessionId | 1..N : 1 | No | Physical FK | NO_ACTION |
| iam.RefreshTokens | UserId | iam.Users | UserId | 1..N : 1 | No | Physical FK | NO_ACTION |
| iam.RoleDataScopes | RoleId | iam.Roles | RoleId | 1..N : 1 | No | Physical FK | NO_ACTION |
| iam.RoleDataScopes | ScopeCode | iam.DataScopes | ScopeCode | 1..N : 1 | No | Physical FK | NO_ACTION |
| iam.RolePermissions | PermissionId | iam.Permissions | PermissionId | 1..N : 1 | No | Physical FK | NO_ACTION |
| iam.RolePermissions | RoleId | iam.Roles | RoleId | 1..N : 1 | No | Physical FK | NO_ACTION |
| iam.UserBranches | UserId | iam.Users | UserId | 1..N : 1 | No | Physical FK | NO_ACTION |
| iam.UserDataScopes | ScopeCode | iam.DataScopes | ScopeCode | 1..N : 1 | No | Physical FK | NO_ACTION |
| iam.UserDataScopes | UserId | iam.Users | UserId | 1..N : 1 | No | Physical FK | NO_ACTION |
| iam.UserMfaMethods | UserId | iam.Users | UserId | 1..N : 1 | No | Physical FK | NO_ACTION |
| iam.UserPermissions | PermissionId | iam.Permissions | PermissionId | 1..N : 1 | No | Physical FK | NO_ACTION |
| iam.UserPermissions | UserId | iam.Users | UserId | 1..N : 1 | No | Physical FK | NO_ACTION |
| iam.UserRecoveryCodes | UserId | iam.Users | UserId | 1..N : 1 | No | Physical FK | NO_ACTION |
| iam.UserRoles | RoleId | iam.Roles | RoleId | 1..N : 1 | No | Physical FK | NO_ACTION |
| iam.UserRoles | UserId | iam.Users | UserId | 1..N : 1 | No | Physical FK | NO_ACTION |
| iam.UserRoleScopes | RoleId | iam.Roles | RoleId | 1..N : 1 | No | Physical FK | NO_ACTION |
| iam.UserRoleScopes | UserId | iam.Users | UserId | 1..N : 1 | No | Physical FK | NO_ACTION |
| iam.UserSessions | UserId | iam.Users | UserId | 1..N : 1 | No | Physical FK | NO_ACTION |
| iam.UserTenants | OrganizationId | iam.Organizations | OrganizationId | 1..N : 1 | No | Physical FK | NO_ACTION |
| iam.UserTenants | UserId | iam.Users | UserId | 1..N : 1 | No | Physical FK | NO_ACTION |
| iam.UserWarehouses | UserId | iam.Users | UserId | 1..N : 1 | No | Physical FK | NO_ACTION |
