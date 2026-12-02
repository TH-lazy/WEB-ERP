# IdentityService — 14. Constraint Specification (`Shop_IdentityDb`)

> Tổng số ràng buộc đã xác minh: **177** (PK: 31, FK: 26, UNIQUE: 11, CHECK: 2, DEFAULT: 107).

| Constraint Name | Type | Table | Columns | Referenced Table | Referenced Columns | Delete Behavior | Update Behavior | Rule | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| PK_IAM_AuditLogs | PK | iam.AuditLogs | AuditId | - | - | - | - | PK (AuditId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_AuthAuditLogs | PK | iam.AuthorizationAuditLogs | AuditId | - | - | - | - | PK (AuditId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_DataScopes | PK | iam.DataScopes | DataScopeId | - | - | - | - | PK (DataScopeId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UX_IAM_DataScopes_Code | UNIQUE | iam.DataScopes | ScopeCode | - | - | - | - | UNIQUE (ScopeCode) [NONCLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_iam_Ecosystems | PK | iam.Ecosystems | EcosystemId | - | - | - | - | PK (EcosystemId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UQ_iam_Ecosystems_Code | UNIQUE | iam.Ecosystems | EcosystemCode | - | - | - | - | UNIQUE (EcosystemCode) [NONCLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_LoginAuditLogs | PK | iam.LoginAuditLogs | LoginAuditId | - | - | - | - | PK (LoginAuditId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_Menus | PK | iam.Menus | MenuId | - | - | - | - | PK (MenuId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_MigrationHistory | PK | iam.MigrationHistory | MigrationId | - | - | - | - | PK (MigrationId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_Modules | PK | iam.Modules | ModuleId | - | - | - | - | PK (ModuleId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_iam_OrganizationIndustries | PK | iam.OrganizationIndustries | OrganizationId, IndustryCode | - | - | - | - | PK (OrganizationId, IndustryCode) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_iam_Organizations | PK | iam.Organizations | OrganizationId | - | - | - | - | PK (OrganizationId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UQ_iam_Organizations_Code | UNIQUE | iam.Organizations | OrganizationCode | - | - | - | - | UNIQUE (OrganizationCode) [NONCLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UQ_iam_Organizations_Slug | UNIQUE | iam.Organizations | Slug | - | - | - | - | UNIQUE (Slug) [NONCLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_PasswordHistories | PK | iam.PasswordHistories | PasswordHistoryId | - | - | - | - | PK (PasswordHistoryId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_PwdReset | PK | iam.PasswordResetTokens | TokenId | - | - | - | - | PK (TokenId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UX_IAM_PwdReset_Hash | UNIQUE | iam.PasswordResetTokens | TokenHash | - | - | - | - | UNIQUE (TokenHash) [NONCLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_Permissions | PK | iam.Permissions | PermissionId | - | - | - | - | PK (PermissionId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_RefreshTokens | PK | iam.RefreshTokens | RefreshTokenId | - | - | - | - | PK (RefreshTokenId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_Resources | PK | iam.Resources | ResourceId | - | - | - | - | PK (ResourceId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UX_IAM_Resources_Module_Code | UNIQUE | iam.Resources | ModuleCode, ResourceCode | - | - | - | - | UNIQUE (ModuleCode, ResourceCode) [NONCLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_RoleDataScopes | PK | iam.RoleDataScopes | RoleDataScopeId | - | - | - | - | PK (RoleDataScopeId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UX_IAM_RoleDataScopes_Role_Module | UNIQUE | iam.RoleDataScopes | RoleId, ModuleCode | - | - | - | - | UNIQUE (RoleId, ModuleCode) [NONCLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_RolePermissions | PK | iam.RolePermissions | RolePermissionId | - | - | - | - | PK (RolePermissionId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_Roles | PK | iam.Roles | RoleId | - | - | - | - | PK (RoleId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_SecurityPolicies | PK | iam.SecurityPolicies | PolicyId | - | - | - | - | PK (PolicyId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_UserBranches | PK | iam.UserBranches | UserId, OrganizationId, BranchCode | - | - | - | - | PK (UserId, OrganizationId, BranchCode) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_UserDataScopes | PK | iam.UserDataScopes | UserDataScopeId | - | - | - | - | PK (UserDataScopeId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UX_IAM_UserDataScopes_User_Module | UNIQUE | iam.UserDataScopes | UserId, ModuleCode | - | - | - | - | UNIQUE (UserId, ModuleCode) [NONCLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_UserMfa | PK | iam.UserMfaMethods | MfaMethodId | - | - | - | - | PK (MfaMethodId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UX_IAM_UserMfa_UserMethod | UNIQUE | iam.UserMfaMethods | UserId, MethodType | - | - | - | - | UNIQUE (UserId, MethodType) [NONCLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_UserPermissions | PK | iam.UserPermissions | UserPermissionId | - | - | - | - | PK (UserPermissionId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UX_IAM_UserPermissions_User_Perm | UNIQUE | iam.UserPermissions | UserId, PermissionId | - | - | - | - | UNIQUE (UserId, PermissionId) [NONCLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_RecoveryCodes | PK | iam.UserRecoveryCodes | RecoveryCodeId | - | - | - | - | PK (RecoveryCodeId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_UserRoles | PK | iam.UserRoles | UserRoleId | - | - | - | - | PK (UserRoleId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_UserRoleScopes | PK | iam.UserRoleScopes | UserRoleScopeId | - | - | - | - | PK (UserRoleScopeId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UX_IAM_UserRoleScopes | UNIQUE | iam.UserRoleScopes | UserId, RoleId, OrganizationId, ModuleCode, ScopeType, TargetCode | - | - | - | - | UNIQUE (UserId, RoleId, OrganizationId, ModuleCode, ScopeType, TargetCode) [NONCLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_Users | PK | iam.Users | UserId | - | - | - | - | PK (UserId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_UserSessions | PK | iam.UserSessions | SessionId | - | - | - | - | PK (SessionId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_UserTenants | PK | iam.UserTenants | UserId, OrganizationId | - | - | - | - | PK (UserId, OrganizationId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_UserWarehouses | PK | iam.UserWarehouses | UserId, OrganizationId, WarehouseRef | - | - | - | - | PK (UserId, OrganizationId, WarehouseRef) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_IAM_OutboxMessages | PK | msg.OutboxMessages | OutboxId | - | - | - | - | PK (OutboxId) [CLUSTERED] | Shop_IdentityDb.sys.key_constraints (VERIFIED_RUNTIME) |
| FK_IAM_Menus_Modules | FK | iam.Menus | ModuleId | iam.Modules | ModuleId | NO_ACTION | NO_ACTION | FOREIGN KEY (ModuleId) REFERENCES iam.Modules(ModuleId) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_IAM_Menus_ParentMenu | FK | iam.Menus | ParentMenuId | iam.Menus | MenuId | NO_ACTION | NO_ACTION | FOREIGN KEY (ParentMenuId) REFERENCES iam.Menus(MenuId) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_iam_OrgInd_Org | FK | iam.OrganizationIndustries | OrganizationId | iam.Organizations | OrganizationId | NO_ACTION | NO_ACTION | FOREIGN KEY (OrganizationId) REFERENCES iam.Organizations(OrganizationId) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_IAM_PasswordHistories_Users | FK | iam.PasswordHistories | UserId | iam.Users | UserId | NO_ACTION | NO_ACTION | FOREIGN KEY (UserId) REFERENCES iam.Users(UserId) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_IAM_PwdReset_User | FK | iam.PasswordResetTokens | UserId | iam.Users | UserId | NO_ACTION | NO_ACTION | FOREIGN KEY (UserId) REFERENCES iam.Users(UserId) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_IAM_RefreshTokens_Sessions | FK | iam.RefreshTokens | SessionId | iam.UserSessions | SessionId | NO_ACTION | NO_ACTION | FOREIGN KEY (SessionId) REFERENCES iam.UserSessions(SessionId) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_IAM_RefreshTokens_Users | FK | iam.RefreshTokens | UserId | iam.Users | UserId | NO_ACTION | NO_ACTION | FOREIGN KEY (UserId) REFERENCES iam.Users(UserId) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_IAM_RoleDataScopes_Role | FK | iam.RoleDataScopes | RoleId | iam.Roles | RoleId | NO_ACTION | NO_ACTION | FOREIGN KEY (RoleId) REFERENCES iam.Roles(RoleId) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_IAM_RoleDataScopes_Scope | FK | iam.RoleDataScopes | ScopeCode | iam.DataScopes | ScopeCode | NO_ACTION | NO_ACTION | FOREIGN KEY (ScopeCode) REFERENCES iam.DataScopes(ScopeCode) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_IAM_RolePermissions_Permissions | FK | iam.RolePermissions | PermissionId | iam.Permissions | PermissionId | NO_ACTION | NO_ACTION | FOREIGN KEY (PermissionId) REFERENCES iam.Permissions(PermissionId) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_IAM_RolePermissions_Roles | FK | iam.RolePermissions | RoleId | iam.Roles | RoleId | NO_ACTION | NO_ACTION | FOREIGN KEY (RoleId) REFERENCES iam.Roles(RoleId) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_IAM_UserBranches_User | FK | iam.UserBranches | UserId | iam.Users | UserId | NO_ACTION | NO_ACTION | FOREIGN KEY (UserId) REFERENCES iam.Users(UserId) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_IAM_UserDataScopes_Scope | FK | iam.UserDataScopes | ScopeCode | iam.DataScopes | ScopeCode | NO_ACTION | NO_ACTION | FOREIGN KEY (ScopeCode) REFERENCES iam.DataScopes(ScopeCode) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_IAM_UserDataScopes_User | FK | iam.UserDataScopes | UserId | iam.Users | UserId | NO_ACTION | NO_ACTION | FOREIGN KEY (UserId) REFERENCES iam.Users(UserId) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_IAM_UserMfa_User | FK | iam.UserMfaMethods | UserId | iam.Users | UserId | NO_ACTION | NO_ACTION | FOREIGN KEY (UserId) REFERENCES iam.Users(UserId) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_IAM_UserPermissions_Perm | FK | iam.UserPermissions | PermissionId | iam.Permissions | PermissionId | NO_ACTION | NO_ACTION | FOREIGN KEY (PermissionId) REFERENCES iam.Permissions(PermissionId) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_IAM_UserPermissions_User | FK | iam.UserPermissions | UserId | iam.Users | UserId | NO_ACTION | NO_ACTION | FOREIGN KEY (UserId) REFERENCES iam.Users(UserId) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_IAM_Recovery_User | FK | iam.UserRecoveryCodes | UserId | iam.Users | UserId | NO_ACTION | NO_ACTION | FOREIGN KEY (UserId) REFERENCES iam.Users(UserId) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_IAM_UserRoles_Roles | FK | iam.UserRoles | RoleId | iam.Roles | RoleId | NO_ACTION | NO_ACTION | FOREIGN KEY (RoleId) REFERENCES iam.Roles(RoleId) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_IAM_UserRoles_Users | FK | iam.UserRoles | UserId | iam.Users | UserId | NO_ACTION | NO_ACTION | FOREIGN KEY (UserId) REFERENCES iam.Users(UserId) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_IAM_URS_Role | FK | iam.UserRoleScopes | RoleId | iam.Roles | RoleId | NO_ACTION | NO_ACTION | FOREIGN KEY (RoleId) REFERENCES iam.Roles(RoleId) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_IAM_URS_User | FK | iam.UserRoleScopes | UserId | iam.Users | UserId | NO_ACTION | NO_ACTION | FOREIGN KEY (UserId) REFERENCES iam.Users(UserId) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_IAM_UserSessions_Users | FK | iam.UserSessions | UserId | iam.Users | UserId | NO_ACTION | NO_ACTION | FOREIGN KEY (UserId) REFERENCES iam.Users(UserId) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_IAM_UserTenants_Org | FK | iam.UserTenants | OrganizationId | iam.Organizations | OrganizationId | NO_ACTION | NO_ACTION | FOREIGN KEY (OrganizationId) REFERENCES iam.Organizations(OrganizationId) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_IAM_UserTenants_User | FK | iam.UserTenants | UserId | iam.Users | UserId | NO_ACTION | NO_ACTION | FOREIGN KEY (UserId) REFERENCES iam.Users(UserId) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_IAM_UserWarehouses_User | FK | iam.UserWarehouses | UserId | iam.Users | UserId | NO_ACTION | NO_ACTION | FOREIGN KEY (UserId) REFERENCES iam.Users(UserId) ON DELETE NO_ACTION | Shop_IdentityDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| CK_IAM_UserPermissions_Effect | CHECK | iam.UserPermissions | Effect | - | - | - | - | ([Effect]='DENY' OR [Effect]='ALLOW') | Shop_IdentityDb.sys.check_constraints (VERIFIED_RUNTIME) |
| CK_IAM_UserRoles_ScopeType | CHECK | iam.UserRoles | ScopeType | - | - | - | - | ([ScopeType]='WAREHOUSE' OR [ScopeType]='SHOP' OR [ScopeType]='TENANT' OR [ScopeType]='GLOBAL') | Shop_IdentityDb.sys.check_constraints (VERIFIED_RUNTIME) |
| DF_IAM_AuditLogs_CreatedAtUtc | DEFAULT | iam.AuditLogs | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_AuthAuditLogs_CreatedAt | DEFAULT | iam.AuthorizationAuditLogs | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_AuthAudit_Outcome | DEFAULT | iam.AuthorizationAuditLogs | Outcome | - | - | - | - | DEFAULT ('SUCCESS') | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__DataScope__DataS__53D770D6 | DEFAULT | iam.DataScopes | DataScopeId | - | - | - | - | DEFAULT (newid()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_DataScopes_IsActive | DEFAULT | iam.DataScopes | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_iam_Ecosystems_Loyalty | DEFAULT | iam.Ecosystems | SharedLoyaltyEnabled | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_iam_Ecosystems_EarnRate | DEFAULT | iam.Ecosystems | PointsPerVnd | - | - | - | - | DEFAULT ((0.0001)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_iam_Ecosystems_RedeemRate | DEFAULT | iam.Ecosystems | VndPerPoint | - | - | - | - | DEFAULT ((100)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_iam_Ecosystems_IsActive | DEFAULT | iam.Ecosystems | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_iam_Ecosystems_CreatedAt | DEFAULT | iam.Ecosystems | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_LoginAuditLogs_CreatedAtUtc | DEFAULT | iam.LoginAuditLogs | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Menus__MenuId__72C60C4A | DEFAULT | iam.Menus | MenuId | - | - | - | - | DEFAULT (newid()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_Menus_DisplayOrder | DEFAULT | iam.Menus | DisplayOrder | - | - | - | - | DEFAULT ((0)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_Menus_IsActive | DEFAULT | iam.Menus | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_Menus_CreatedAtUtc | DEFAULT | iam.Menus | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_MigrationHistory_AppliedAtUtc | DEFAULT | iam.MigrationHistory | AppliedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Modules__ModuleI__46E78A0C | DEFAULT | iam.Modules | ModuleId | - | - | - | - | DEFAULT (newid()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_Modules_DisplayOrder | DEFAULT | iam.Modules | DisplayOrder | - | - | - | - | DEFAULT ((0)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_Modules_IsActive | DEFAULT | iam.Modules | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_Modules_CreatedAtUtc | DEFAULT | iam.Modules | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Organizat__Displ__43D61337 | DEFAULT | iam.OrganizationIndustries | DisplayOrder | - | - | - | - | DEFAULT ((0)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Organizat__IsAct__44CA3770 | DEFAULT | iam.OrganizationIndustries | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Organizat__Prima__3E1D39E1 | DEFAULT | iam.Organizations | PrimaryColor | - | - | - | - | DEFAULT ('#6366f1') | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Organizat__IsAct__3F115E1A | DEFAULT | iam.Organizations | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Organizat__Creat__40058253 | DEFAULT | iam.Organizations | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_iam_Org_AuthMode | DEFAULT | iam.Organizations | CustomerAuthMode | - | - | - | - | DEFAULT ('ISOLATED') | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_PasswordHistories_CreatedAtUtc | DEFAULT | iam.PasswordHistories | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PasswordR__Token__3C89F72A | DEFAULT | iam.PasswordResetTokens | TokenId | - | - | - | - | DEFAULT (newid()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PasswordR__Creat__3E723F9C | DEFAULT | iam.PasswordResetTokens | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Permissio__Permi__4CA06362 | DEFAULT | iam.Permissions | PermissionId | - | - | - | - | DEFAULT (newid()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_Permissions_IsSystemPermission | DEFAULT | iam.Permissions | IsSystemPermission | - | - | - | - | DEFAULT ((0)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_Permissions_IsActive | DEFAULT | iam.Permissions | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_Permissions_CreatedAtUtc | DEFAULT | iam.Permissions | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__RefreshTo__Refre__656C112C | DEFAULT | iam.RefreshTokens | RefreshTokenId | - | - | - | - | DEFAULT (newid()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_RefreshTokens_IsRevoked | DEFAULT | iam.RefreshTokens | IsRevoked | - | - | - | - | DEFAULT ((0)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_RefreshTokens_CreatedAtUtc | DEFAULT | iam.RefreshTokens | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Resources__Resou__44952D46 | DEFAULT | iam.Resources | ResourceId | - | - | - | - | DEFAULT (newid()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_Resources_Order | DEFAULT | iam.Resources | DisplayOrder | - | - | - | - | DEFAULT ((0)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_Resources_IsActive | DEFAULT | iam.Resources | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_Resources_CreatedAt | DEFAULT | iam.Resources | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__RoleDataS__RoleD__589C25F3 | DEFAULT | iam.RoleDataScopes | RoleDataScopeId | - | - | - | - | DEFAULT (newid()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_RoleDataScopes_IsActive | DEFAULT | iam.RoleDataScopes | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_RoleDataScopes_UpdatedAt | DEFAULT | iam.RoleDataScopes | UpdatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__RolePermi__RoleP__59063A47 | DEFAULT | iam.RolePermissions | RolePermissionId | - | - | - | - | DEFAULT (newid()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_RolePermissions_AssignedAtUtc | DEFAULT | iam.RolePermissions | AssignedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_RolePermissions_IsActive | DEFAULT | iam.RolePermissions | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Roles__RoleId__412EB0B6 | DEFAULT | iam.Roles | RoleId | - | - | - | - | DEFAULT (newid()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_Roles_IsSystemRole | DEFAULT | iam.Roles | IsSystemRole | - | - | - | - | DEFAULT ((0)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_Roles_IsActive | DEFAULT | iam.Roles | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_Roles_CreatedAtUtc | DEFAULT | iam.Roles | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_Roles_PermissionVersion | DEFAULT | iam.Roles | PermissionVersion | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_SecPol_MinPwdLen | DEFAULT | iam.SecurityPolicies | MinPasswordLength | - | - | - | - | DEFAULT ((8)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_SecPol_Upper | DEFAULT | iam.SecurityPolicies | RequireUppercase | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_SecPol_Lower | DEFAULT | iam.SecurityPolicies | RequireLowercase | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_SecPol_Digit | DEFAULT | iam.SecurityPolicies | RequireDigit | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_SecPol_Special | DEFAULT | iam.SecurityPolicies | RequireSpecialChar | - | - | - | - | DEFAULT ((0)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_SecPol_Hist | DEFAULT | iam.SecurityPolicies | PasswordHistoryCount | - | - | - | - | DEFAULT ((3)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_SecPol_MaxFail | DEFAULT | iam.SecurityPolicies | MaxFailedLoginCount | - | - | - | - | DEFAULT ((5)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_SecPol_LockMin | DEFAULT | iam.SecurityPolicies | LockoutMinutes | - | - | - | - | DEFAULT ((15)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_SecPol_AccessMin | DEFAULT | iam.SecurityPolicies | AccessTokenMinutes | - | - | - | - | DEFAULT ((15)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_SecPol_RefreshDays | DEFAULT | iam.SecurityPolicies | RefreshTokenDays | - | - | - | - | DEFAULT ((30)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_SecPol_Active | DEFAULT | iam.SecurityPolicies | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_SecPol_Created | DEFAULT | iam.SecurityPolicies | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_UserBranches_IsActive | DEFAULT | iam.UserBranches | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_UserBranches_AssignedAt | DEFAULT | iam.UserBranches | AssignedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__UserDataS__UserD__603D47BB | DEFAULT | iam.UserDataScopes | UserDataScopeId | - | - | - | - | DEFAULT (newid()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_UserDataScopes_IsActive | DEFAULT | iam.UserDataScopes | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_UserDataScopes_UpdatedAt | DEFAULT | iam.UserDataScopes | UpdatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__UserMfaMe__MfaMe__2F2FFC0C | DEFAULT | iam.UserMfaMethods | MfaMethodId | - | - | - | - | DEFAULT (newid()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__UserMfaMe__Metho__3118447E | DEFAULT | iam.UserMfaMethods | MethodType | - | - | - | - | DEFAULT ('TOTP') | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__UserMfaMe__IsEna__320C68B7 | DEFAULT | iam.UserMfaMethods | IsEnabled | - | - | - | - | DEFAULT ((0)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__UserMfaMe__Creat__33008CF0 | DEFAULT | iam.UserMfaMethods | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__UserMfaMe__Updat__33F4B129 | DEFAULT | iam.UserMfaMethods | UpdatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__UserPermi__UserP__4B422AD5 | DEFAULT | iam.UserPermissions | UserPermissionId | - | - | - | - | DEFAULT (newid()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_UserPermissions_AssignedAt | DEFAULT | iam.UserPermissions | AssignedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_UserPermissions_IsActive | DEFAULT | iam.UserPermissions | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__UserRecov__Recov__36D11DD4 | DEFAULT | iam.UserRecoveryCodes | RecoveryCodeId | - | - | - | - | DEFAULT (newid()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__UserRecov__Creat__38B96646 | DEFAULT | iam.UserRecoveryCodes | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__UserRoles__UserR__52593CB8 | DEFAULT | iam.UserRoles | UserRoleId | - | - | - | - | DEFAULT (newid()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_UserRoles_AssignedAtUtc | DEFAULT | iam.UserRoles | AssignedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_UserRoles_IsActive | DEFAULT | iam.UserRoles | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_UserRoles_ScopeType | DEFAULT | iam.UserRoles | ScopeType | - | - | - | - | DEFAULT ('GLOBAL') | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_UserRoles_ScopeRef | DEFAULT | iam.UserRoles | ScopeRef | - | - | - | - | DEFAULT ('*') | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_UserRoles_CreatedAtUtc | DEFAULT | iam.UserRoles | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__UserRoleS__UserR__278EDA44 | DEFAULT | iam.UserRoleScopes | UserRoleScopeId | - | - | - | - | DEFAULT (newid()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__UserRoleS__IsAct__2A6B46EF | DEFAULT | iam.UserRoleScopes | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__UserRoleS__Assig__2B5F6B28 | DEFAULT | iam.UserRoleScopes | AssignedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Users__UserId__398D8EEE | DEFAULT | iam.Users | UserId | - | - | - | - | DEFAULT (newid()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_Users_IsActive | DEFAULT | iam.Users | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_Users_IsLocked | DEFAULT | iam.Users | IsLocked | - | - | - | - | DEFAULT ((0)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_Users_FailedLoginCount | DEFAULT | iam.Users | FailedLoginCount | - | - | - | - | DEFAULT ((0)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_Users_MustChangePassword | DEFAULT | iam.Users | MustChangePassword | - | - | - | - | DEFAULT ((0)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_Users_CreatedAtUtc | DEFAULT | iam.Users | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_iam_Users_AccountType | DEFAULT | iam.Users | AccountType | - | - | - | - | DEFAULT ('STAFF') | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_Users_PermissionVersion | DEFAULT | iam.Users | PermissionVersion | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__UserSessi__Sessi__5FB337D6 | DEFAULT | iam.UserSessions | SessionId | - | - | - | - | DEFAULT (newid()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_UserSessions_IsRevoked | DEFAULT | iam.UserSessions | IsRevoked | - | - | - | - | DEFAULT ((0)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_UserSessions_CreatedAtUtc | DEFAULT | iam.UserSessions | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_UserTenants_Default | DEFAULT | iam.UserTenants | IsDefault | - | - | - | - | DEFAULT ((0)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_UserTenants_IsActive | DEFAULT | iam.UserTenants | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_UserTenants_AssignedAt | DEFAULT | iam.UserTenants | AssignedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_UserWarehouses_IsActive | DEFAULT | iam.UserWarehouses | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_UserWarehouses_AssignedAt | DEFAULT | iam.UserWarehouses | AssignedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__OutboxMes__Outbo__79FD19BE | DEFAULT | msg.OutboxMessages | OutboxId | - | - | - | - | DEFAULT (newid()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_Outbox_Status | DEFAULT | msg.OutboxMessages | Status | - | - | - | - | DEFAULT ('Pending') | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_Outbox_Retry | DEFAULT | msg.OutboxMessages | RetryCount | - | - | - | - | DEFAULT ((0)) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF_IAM_Outbox_CreatedAt | DEFAULT | msg.OutboxMessages | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_IdentityDb.sys.default_constraints (VERIFIED_RUNTIME) |
