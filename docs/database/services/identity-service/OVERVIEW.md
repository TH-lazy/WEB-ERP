# IdentityService — Service & Database Overview (`SVC-IDENTITY`)

## 1. Service Overview
- **Service ID:** `SVC-IDENTITY` | **Tên Service:** `IdentityService` | **Port:** `:5101`
- **Project Path:** `API/IDENTITY_SERVICE/IdentityService/IdentityService/IdentityService.csproj`
- **Technology Stack:** .NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4
- **Background Workers:** IdentityOutboxWorker (5s poll -> RabbitMQ + HybridCache)
- **Source Metrics:** 12 file C# · 31 Models/DTOs · 37 HTTP Endpoints · 42 Stored Procedures được gọi.

## 2. Business Responsibility
Quản lý định danh người dùng (STAFF/CUSTOMER), tổ chức/cửa hàng (Organizations), hệ sinh thái chuỗi (Ecosystems), xác thực JWT/Refresh Token/TOTP MFA, phân quyền RBAC/DataScope/Warehouse/Branch Scope, Outbox sự kiện bảo mật và nhật ký kiểm toán bất biến.

## 3. Bounded Context
**Identity, Authentication, Multi-Org Tenancy, RBAC/ABAC Authorization & Security Audit** — Quyền sở hữu: **Owner (Source of Truth)**.

## 4. Database Overview
- **Database ID:** `DB-IDENTITY` | **Database Name:** `Shop_IdentityDb`
- **DBMS:** Microsoft SQL Server `15.0.2000.5` (Express Edition (64-bit))
- **Compatibility Level:** `150` | **Collation:** `SQL_Latin1_General_CP1_CI_AS` | **Recovery Model:** `SIMPLE`
- **Dung lượng cấp phát (Runtime):** Data `8.00 MB` · Log `8.00 MB`
- **Tổng số đối tượng:** 3 Schemas · **31 Tables** · **301 Columns** · 31 PKs · 26 FKs · 11 UQs · 2 CHECKs · 107 DEFAULTs · **68 Indexes** · **47 SPs** · 3 Views · 0 Functions · 1 Triggers · 4 TVPs · 0 RLS Policies.

## 5. Database Provider
Microsoft.Data.SqlClient 6.1.4 + Dapper 2.1.66 (Zero Inline T-SQL / 100% Stored Procedures)

## 6. DbContext
- **Class:** `IdentityDbContext (Dapper SqlConnection Factory)`
- **Source Path:** `API/IDENTITY_SERVICE/IdentityService/IdentityService/Data/IdentityDbContext.cs`
- **Cơ chế:** Không dùng EF Core; triển khai Connection Factory (`CreateConnection() => new SqlConnection(_connectionString)`) kết hợp Dapper `CommandType.StoredProcedure`.

## 7. Schema Inventory
| Schema | Vai trò | Số bảng |
| --- | --- | --- |
| dbo | Schema thuộc Shop_IdentityDb | 0 |
| iam | Schema thuộc Shop_IdentityDb | 30 |
| msg | Schema thuộc Shop_IdentityDb | 1 |


## 8. Table Inventory
| Table ID | Table | Phân loại | AR | Primary Key | Cols | FKs | Idx | Approx Rows | Tenant Isolation | Concurrency | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| TBL-IDENTITY-AUDITLOGS | iam.AuditLogs | Audit Data | No | AuditId | 13 | 0 | 4 | 0 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-AUTHORIZATIONAUDITLOGS | iam.AuthorizationAuditLogs | Audit Data | No | AuditId | 14 | 0 | 2 | 26 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-DATASCOPES | iam.DataScopes | Transaction Data | No | DataScopeId | 6 | 0 | 2 | 9 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-ECOSYSTEMS | iam.Ecosystems | Master Data (Tenant Group) | No | EcosystemId | 9 | 0 | 2 | 1 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-LOGINAUDITLOGS | iam.LoginAuditLogs | Audit Data | No | LoginAuditId | 9 | 0 | 2 | 0 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-MENUS | iam.Menus | Transaction Data | No | MenuId | 11 | 2 | 2 | 3 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-MIGRATIONHISTORY | iam.MigrationHistory | Metadata / Versioning | No | MigrationId | 6 | 0 | 2 | 1 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-MODULES | iam.Modules | Transaction Data | No | ModuleId | 7 | 0 | 2 | 13 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-ORGANIZATIONINDUSTRIES | iam.OrganizationIndustries | Transaction Data | No | IndustryCode, OrganizationId | 5 | 1 | 1 | 21 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-ORGANIZATIONS | iam.Organizations | Master Data (Tenant Root) | Yes | OrganizationId | 15 | 0 | 3 | 11 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-PASSWORDHISTORIES | iam.PasswordHistories | Security / Historical Data | No | PasswordHistoryId | 4 | 1 | 2 | 0 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-PASSWORDRESETTOKENS | iam.PasswordResetTokens | Security / Temporary Data | No | TokenId | 7 | 1 | 2 | 0 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-PERMISSIONS | iam.Permissions | Security Data | No | PermissionId | 10 | 0 | 3 | 56 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-REFRESHTOKENS | iam.RefreshTokens | Security / Token Data | No | RefreshTokenId | 15 | 2 | 4 | 36 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-RESOURCES | iam.Resources | Transaction Data | No | ResourceId | 7 | 0 | 2 | 22 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-ROLEDATASCOPES | iam.RoleDataScopes | Transaction Data | No | RoleDataScopeId | 8 | 2 | 2 | 24 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-ROLEPERMISSIONS | iam.RolePermissions | Security Data | No | RolePermissionId | 6 | 2 | 3 | 145 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-ROLES | iam.Roles | Security Data | Yes | RoleId | 12 | 0 | 2 | 6 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-SECURITYPOLICIES | iam.SecurityPolicies | Security Configuration | No | PolicyId | 17 | 0 | 2 | 1 | Shared / Child-via-FK / Global | Optimistic Lock (ROWVERSION) | VERIFIED_RUNTIME |
| TBL-IDENTITY-USERBRANCHES | iam.UserBranches | Transaction Data | No | BranchCode, OrganizationId, UserId | 6 | 1 | 1 | 5 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-USERDATASCOPES | iam.UserDataScopes | Transaction Data | No | UserDataScopeId | 8 | 2 | 2 | 0 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-USERMFAMETHODS | iam.UserMfaMethods | Security Data (Restricted) | No | MfaMethodId | 8 | 1 | 2 | 0 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-USERPERMISSIONS | iam.UserPermissions | Security Data | No | UserPermissionId | 9 | 2 | 2 | 0 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-USERRECOVERYCODES | iam.UserRecoveryCodes | Security Data (Restricted) | No | RecoveryCodeId | 5 | 1 | 2 | 0 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-USERROLES | iam.UserRoles | Security Data | No | UserRoleId | 17 | 2 | 4 | 12 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-USERROLESCOPES | iam.UserRoleScopes | Transaction Data | No | UserRoleScopeId | 9 | 2 | 3 | 6 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-USERS | iam.Users | Security & Master Data (PII) | Yes | UserId | 27 | 0 | 3 | 19 | OrganizationId Column (App/SP Filter) | Optimistic Lock (ROWVERSION) | VERIFIED_RUNTIME |
| TBL-IDENTITY-USERSESSIONS | iam.UserSessions | Security / Session Data | No | SessionId | 13 | 1 | 2 | 35 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-USERTENANTS | iam.UserTenants | Transaction Data | No | OrganizationId, UserId | 5 | 2 | 1 | 19 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-USERWAREHOUSES | iam.UserWarehouses | Transaction Data | No | OrganizationId, UserId, WarehouseRef | 5 | 1 | 1 | 6 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-IDENTITY-OUTBOXMESSAGES | msg.OutboxMessages | Integration Data (Outbox) | No | OutboxId | 8 | 0 | 1 | 0 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
