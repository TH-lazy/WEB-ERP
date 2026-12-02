# IdentityService — 15. Index Specification (`Shop_IdentityDb`)

> Tổng số Index đã xác minh: **68** (`VERIFIED_RUNTIME`).
> *Lưu ý phân tích hiệu năng:* Không có thống kê workload production / execution plan tại môi trường local; mọi nhận định tối ưu được đánh dấu là `Static Analysis / Performance Risk Candidate`.

| Index Name | Table | Key Columns | Included Columns | Sort Order | Unique | Filter | Query Purpose | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| PK_IAM_AuditLogs | iam.AuditLogs | AuditId | - | AuditId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_IAM_AuditLogs_Target | iam.AuditLogs | TargetType, TargetId, CreatedAtUtc | - | TargetType ASC, TargetId ASC, CreatedAtUtc DESC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_IAM_AuditLogs_Actor | iam.AuditLogs | ActorUserId, CreatedAtUtc | - | ActorUserId ASC, CreatedAtUtc DESC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_IAM_AuditLogs_Scope | iam.AuditLogs | TenantRef, ScopeType, ScopeRef, CreatedAtUtc | - | TenantRef ASC, ScopeType ASC, ScopeRef ASC, CreatedAtUtc DESC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_AuthAuditLogs | iam.AuthorizationAuditLogs | AuditId | - | AuditId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_IAM_AuthAuditLogs_Org_Created | iam.AuthorizationAuditLogs | OrganizationId, CreatedAtUtc | - | OrganizationId ASC, CreatedAtUtc DESC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_DataScopes | iam.DataScopes | DataScopeId | - | DataScopeId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_IAM_DataScopes_Code | iam.DataScopes | ScopeCode | - | ScopeCode ASC | YES | - | Unique Constraint Enforcement | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_iam_Ecosystems | iam.Ecosystems | EcosystemId | - | EcosystemId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| UQ_iam_Ecosystems_Code | iam.Ecosystems | EcosystemCode | - | EcosystemCode ASC | YES | - | Unique Constraint Enforcement | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_LoginAuditLogs | iam.LoginAuditLogs | LoginAuditId | - | LoginAuditId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_IAM_LoginAuditLogs_Username_LoginTime | iam.LoginAuditLogs | Username, LoginTimeUtc | - | Username ASC, LoginTimeUtc DESC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_Menus | iam.Menus | MenuId | - | MenuId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_IAM_Menus_MenuCode | iam.Menus | MenuCode | - | MenuCode ASC | YES | - | Query Acceleration / FK & Filter Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_MigrationHistory | iam.MigrationHistory | MigrationId | - | MigrationId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_IAM_MigrationHistory_MigrationCode | iam.MigrationHistory | MigrationCode | - | MigrationCode ASC | YES | - | Query Acceleration / FK & Filter Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_Modules | iam.Modules | ModuleId | - | ModuleId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_IAM_Modules_ModuleCode | iam.Modules | ModuleCode | - | ModuleCode ASC | YES | - | Query Acceleration / FK & Filter Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_iam_OrganizationIndustries | iam.OrganizationIndustries | OrganizationId, IndustryCode | - | OrganizationId ASC, IndustryCode ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_iam_Organizations | iam.Organizations | OrganizationId | - | OrganizationId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| UQ_iam_Organizations_Slug | iam.Organizations | Slug | - | Slug ASC | YES | - | Unique Constraint Enforcement | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| UQ_iam_Organizations_Code | iam.Organizations | OrganizationCode | - | OrganizationCode ASC | YES | - | Unique Constraint Enforcement | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_PasswordHistories | iam.PasswordHistories | PasswordHistoryId | - | PasswordHistoryId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_IAM_PasswordHistories_User_Created | iam.PasswordHistories | UserId, CreatedAtUtc | - | UserId ASC, CreatedAtUtc DESC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_PwdReset | iam.PasswordResetTokens | TokenId | - | TokenId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_IAM_PwdReset_Hash | iam.PasswordResetTokens | TokenHash | - | TokenHash ASC | YES | - | Unique Constraint Enforcement | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_Permissions | iam.Permissions | PermissionId | - | PermissionId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_IAM_Permissions_PermissionCode | iam.Permissions | PermissionCode | - | PermissionCode ASC | YES | - | Query Acceleration / FK & Filter Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_IAM_Permissions_ModuleCode | iam.Permissions | ModuleCode | - | ModuleCode ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_RefreshTokens | iam.RefreshTokens | RefreshTokenId | - | RefreshTokenId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_IAM_RefreshTokens_Session_Revoked | iam.RefreshTokens | SessionId, IsRevoked, ExpiresAtUtc | - | SessionId ASC, IsRevoked ASC, ExpiresAtUtc ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_IAM_RefreshTokens_User_Session | iam.RefreshTokens | UserId, SessionId, ExpiresAtUtc | - | UserId ASC, SessionId ASC, ExpiresAtUtc ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_IAM_RefreshTokens_TokenHash | iam.RefreshTokens | TokenHash | - | TokenHash ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_Resources | iam.Resources | ResourceId | - | ResourceId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_IAM_Resources_Module_Code | iam.Resources | ModuleCode, ResourceCode | - | ModuleCode ASC, ResourceCode ASC | YES | - | Unique Constraint Enforcement | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_RoleDataScopes | iam.RoleDataScopes | RoleDataScopeId | - | RoleDataScopeId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_IAM_RoleDataScopes_Role_Module | iam.RoleDataScopes | RoleId, ModuleCode | - | RoleId ASC, ModuleCode ASC | YES | - | Unique Constraint Enforcement | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_RolePermissions | iam.RolePermissions | RolePermissionId | - | RolePermissionId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_IAM_RolePermissions_Role_Permission | iam.RolePermissions | RoleId, PermissionId | - | RoleId ASC, PermissionId ASC | YES | - | Query Acceleration / FK & Filter Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_IAM_RolePermissions_Role_Permission_Active | iam.RolePermissions | RoleId, PermissionId | - | RoleId ASC, PermissionId ASC | YES | ([IsActive]=(1)) | Filtered Unique / Partial Index | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_Roles | iam.Roles | RoleId | - | RoleId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_IAM_Roles_RoleCode | iam.Roles | RoleCode | - | RoleCode ASC | YES | - | Query Acceleration / FK & Filter Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_SecurityPolicies | iam.SecurityPolicies | PolicyId | - | PolicyId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_IAM_SecurityPolicies_Code_Tenant | iam.SecurityPolicies | PolicyCode, TenantRef | - | PolicyCode ASC, TenantRef ASC | YES | ([IsActive]=(1)) | Filtered Unique / Partial Index | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_UserBranches | iam.UserBranches | UserId, OrganizationId, BranchCode | - | UserId ASC, OrganizationId ASC, BranchCode ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_UserDataScopes | iam.UserDataScopes | UserDataScopeId | - | UserDataScopeId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_IAM_UserDataScopes_User_Module | iam.UserDataScopes | UserId, ModuleCode | - | UserId ASC, ModuleCode ASC | YES | - | Unique Constraint Enforcement | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_UserMfa | iam.UserMfaMethods | MfaMethodId | - | MfaMethodId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_IAM_UserMfa_UserMethod | iam.UserMfaMethods | UserId, MethodType | - | UserId ASC, MethodType ASC | YES | - | Unique Constraint Enforcement | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_UserPermissions | iam.UserPermissions | UserPermissionId | - | UserPermissionId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_IAM_UserPermissions_User_Perm | iam.UserPermissions | UserId, PermissionId | - | UserId ASC, PermissionId ASC | YES | - | Unique Constraint Enforcement | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_RecoveryCodes | iam.UserRecoveryCodes | RecoveryCodeId | - | RecoveryCodeId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_IAM_RecoveryCodes_User | iam.UserRecoveryCodes | UserId, UsedAtUtc | - | UserId ASC, UsedAtUtc ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_UserRoles | iam.UserRoles | UserRoleId | - | UserRoleId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_IAM_UserRoles_User_Role_Scope_Active | iam.UserRoles | UserId, RoleId, ScopeType, ScopeRef | - | UserId ASC, RoleId ASC, ScopeType ASC, ScopeRef ASC | YES | ([IsActive]=(1)) | Filtered Unique / Partial Index | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_IAM_UserRoles_User_Scope | iam.UserRoles | UserId, ScopeType, ScopeRef, IsActive | - | UserId ASC, ScopeType ASC, ScopeRef ASC, IsActive ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_IAM_UserRoles_User_Role | iam.UserRoles | UserId, RoleId | - | UserId ASC, RoleId ASC | YES | - | Query Acceleration / FK & Filter Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_UserRoleScopes | iam.UserRoleScopes | UserRoleScopeId | - | UserRoleScopeId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_IAM_UserRoleScopes | iam.UserRoleScopes | UserId, RoleId, OrganizationId, ModuleCode, ScopeType, TargetCode | - | UserId ASC, RoleId ASC, OrganizationId ASC, ModuleCode ASC, ScopeType ASC, TargetCode ASC | YES | - | Unique Constraint Enforcement | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_IAM_UserRoleScopes_User | iam.UserRoleScopes | UserId, IsActive | - | UserId ASC, IsActive ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_Users | iam.Users | UserId | - | UserId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_IAM_Users_NormalizedUsername | iam.Users | NormalizedUsername | - | NormalizedUsername ASC | YES | - | Query Acceleration / FK & Filter Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_IAM_Users_NormalizedEmail | iam.Users | NormalizedEmail | - | NormalizedEmail ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_UserSessions | iam.UserSessions | SessionId | - | SessionId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_IAM_UserSessions_User_Revoked | iam.UserSessions | UserId, IsRevoked, ExpiredAtUtc | - | UserId ASC, IsRevoked ASC, ExpiredAtUtc ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_UserTenants | iam.UserTenants | UserId, OrganizationId | - | UserId ASC, OrganizationId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_UserWarehouses | iam.UserWarehouses | UserId, OrganizationId, WarehouseRef | - | UserId ASC, OrganizationId ASC, WarehouseRef ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_IAM_OutboxMessages | msg.OutboxMessages | OutboxId | - | OutboxId ASC | YES | - | Primary Key Clustered/Lookup | Shop_IdentityDb.sys.indexes (VERIFIED_RUNTIME) |
