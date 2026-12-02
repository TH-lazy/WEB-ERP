# IdentityService — 13. Data Dictionary Đầy đủ (`Shop_IdentityDb`)

> Bao phủ **100%** đối tượng phát hiện: **31 bảng** và **301 cột** (`VERIFIED_RUNTIME`).

## TBL-IDENTITY-AUDITLOGS — `iam.AuditLogs`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `AuditLogs` |
| Entity Name / Owner Service | `AuditLog` / `IdentityService` |
| Business Description | Nhật ký kiểm toán chung cấp IAM (hiện 0 dòng tại runtime; luồng thực tế ghi vào AuthorizationAuditLogs). |
| Data Classification / Aggregate Root | Audit Data / **No** |
| Primary Key / FKs / Indexes | `AuditId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 4 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **Yes** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Append-Only (Immutable Trigger) · `0` |
| DDL / Migration Source Paths | `SQL/Table/IdentityDb_01_Tables.sql` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (13 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `AuditId` | AuthorizationAuditLogDto.AuditId | `long` | `BIGINT` | - | - | - | NO | - | PK | - | - | IX | IDENTITY | NO | Khóa chính định danh duy nhất bản ghi của bảng AuditLogs. | NOT NULL; PK | `1` | Shop_IdentityDb.sys.columns (iam.AuditLogs.AuditId, VERIFIED_RUNTIME) |
| 2 | `ActorUserId` | AuthorizationAuditLogDto.ActorUserId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ ActorUserId của thực thể AuditLogs. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.AuditLogs.ActorUserId, VERIFIED_RUNTIME) |
| 3 | `ActionCode` | PermissionCatalogDto.ActionCode | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ActionCode của thực thể AuditLogs. | NOT NULL | `AUD-001` | Shop_IdentityDb.sys.columns (iam.AuditLogs.ActionCode, VERIFIED_RUNTIME) |
| 4 | `TargetType` | AuthorizationAuditLogDto.TargetType | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ TargetType của thực thể AuditLogs. | NOT NULL | `sample_value` | Shop_IdentityDb.sys.columns (iam.AuditLogs.TargetType, VERIFIED_RUNTIME) |
| 5 | `TargetId` | AuthorizationAuditLogDto.TargetId | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ TargetId của thực thể AuditLogs. | Optional | `sample_value` | Shop_IdentityDb.sys.columns (iam.AuditLogs.TargetId, VERIFIED_RUNTIME) |
| 6 | `TenantRef` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | IX | - | NO | Mã tham chiếu logic xuyên Microservice (TenantRef, không có Foreign Key vật lý). | Optional | `sample_value` | Shop_IdentityDb.sys.columns (iam.AuditLogs.TenantRef, VERIFIED_RUNTIME) |
| 7 | `ScopeType` | Dynamic / SP-mapped | `string?` | `VARCHAR(30)` | 30 | - | - | YES | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ ScopeType của thực thể AuditLogs. | Optional | `sample_value` | Shop_IdentityDb.sys.columns (iam.AuditLogs.ScopeType, VERIFIED_RUNTIME) |
| 8 | `ScopeRef` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | IX | - | NO | Mã tham chiếu logic xuyên Microservice (ScopeRef, không có Foreign Key vật lý). | Optional | `sample_value` | Shop_IdentityDb.sys.columns (iam.AuditLogs.ScopeRef, VERIFIED_RUNTIME) |
| 9 | `OldValueJson` | Dynamic / SP-mapped | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Dữ liệu bán cấu trúc định dạng JSON (OldValueJson). | Optional | `{"sample":true}` | Shop_IdentityDb.sys.columns (iam.AuditLogs.OldValueJson, VERIFIED_RUNTIME) |
| 10 | `NewValueJson` | Dynamic / SP-mapped | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Dữ liệu bán cấu trúc định dạng JSON (NewValueJson). | Optional | `{"sample":true}` | Shop_IdentityDb.sys.columns (iam.AuditLogs.NewValueJson, VERIFIED_RUNTIME) |
| 11 | `IpAddress` | UserSessionDto.IpAddress | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ IpAddress của thực thể AuditLogs. | Optional | `127.0.0.1` | Shop_IdentityDb.sys.columns (iam.AuditLogs.IpAddress, VERIFIED_RUNTIME) |
| 12 | `UserAgent` | UserSessionDto.UserAgent | `string?` | `NVARCHAR(1000)` | 1000 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ UserAgent của thực thể AuditLogs. | Optional | `sample_value` | Shop_IdentityDb.sys.columns (iam.AuditLogs.UserAgent, VERIFIED_RUNTIME) |
| 13 | `CreatedAtUtc` | IamUserItemDto.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | IX | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.AuditLogs.CreatedAtUtc, VERIFIED_RUNTIME) |

## TBL-IDENTITY-AUTHORIZATIONAUDITLOGS — `iam.AuthorizationAuditLogs`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `AuthorizationAuditLogs` |
| Entity Name / Owner Service | `AuthorizationAuditLog` / `IdentityService` |
| Business Description | Nhật ký kiểm toán bảo mật và phân quyền bất biến (được bảo vệ bởi Trigger INSTEAD OF UPDATE, DELETE TR_IAM_AuthAuditLogs_Immutable). |
| Data Classification / Aggregate Root | Audit Data / **No** |
| Primary Key / FKs / Indexes | `AuditId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **Yes** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Append-Only (Immutable Trigger) · `26` |
| DDL / Migration Source Paths | `SQL/Table/02_Iam_Authorization_Upgrade.sql:L175`, `SQL/Table/08_V6_Iam_Security_Hardening.sql:L87`, `SQL/Table/08_V6_Iam_Security_Hardening.sql:L91` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (14 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `AuditId` | AuthorizationAuditLogDto.AuditId | `long` | `BIGINT` | - | - | - | NO | - | PK | - | - | IX | IDENTITY | NO | Khóa chính định danh duy nhất bản ghi của bảng AuthorizationAuditLogs. | NOT NULL; PK | `1` | Shop_IdentityDb.sys.columns (iam.AuthorizationAuditLogs.AuditId, VERIFIED_RUNTIME) |
| 2 | `OrganizationId` | LoginRequest.OrganizationId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | IX | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.AuthorizationAuditLogs.OrganizationId, VERIFIED_RUNTIME) |
| 3 | `ActorUserId` | AuthorizationAuditLogDto.ActorUserId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ActorUserId của thực thể AuthorizationAuditLogs. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.AuthorizationAuditLogs.ActorUserId, VERIFIED_RUNTIME) |
| 4 | `ActorUsername` | AuthorizationAuditLogDto.ActorUsername | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `Mẫu AuthorizationAuditLogs` | Shop_IdentityDb.sys.columns (iam.AuthorizationAuditLogs.ActorUsername, VERIFIED_RUNTIME) |
| 5 | `ActionType` | AuthorizationAuditLogDto.ActionType | `string` | `VARCHAR(60)` | 60 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ActionType của thực thể AuthorizationAuditLogs. | NOT NULL | `sample_value` | Shop_IdentityDb.sys.columns (iam.AuthorizationAuditLogs.ActionType, VERIFIED_RUNTIME) |
| 6 | `TargetType` | AuthorizationAuditLogDto.TargetType | `string` | `VARCHAR(40)` | 40 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TargetType của thực thể AuthorizationAuditLogs. | NOT NULL | `sample_value` | Shop_IdentityDb.sys.columns (iam.AuthorizationAuditLogs.TargetType, VERIFIED_RUNTIME) |
| 7 | `TargetId` | AuthorizationAuditLogDto.TargetId | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TargetId của thực thể AuthorizationAuditLogs. | NOT NULL | `sample_value` | Shop_IdentityDb.sys.columns (iam.AuthorizationAuditLogs.TargetId, VERIFIED_RUNTIME) |
| 8 | `TargetName` | AuthorizationAuditLogDto.TargetName | `string?` | `NVARCHAR(255)` | 255 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TargetName của thực thể AuthorizationAuditLogs. | Optional | `Mẫu AuthorizationAuditLogs` | Shop_IdentityDb.sys.columns (iam.AuthorizationAuditLogs.TargetName, VERIFIED_RUNTIME) |
| 9 | `BeforeJson` | AuthorizationAuditLogDto.BeforeJson | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Dữ liệu bán cấu trúc định dạng JSON (BeforeJson). | Optional | `{"sample":true}` | Shop_IdentityDb.sys.columns (iam.AuthorizationAuditLogs.BeforeJson, VERIFIED_RUNTIME) |
| 10 | `AfterJson` | AuthorizationAuditLogDto.AfterJson | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Dữ liệu bán cấu trúc định dạng JSON (AfterJson). | Optional | `{"sample":true}` | Shop_IdentityDb.sys.columns (iam.AuthorizationAuditLogs.AfterJson, VERIFIED_RUNTIME) |
| 11 | `IpAddress` | UserSessionDto.IpAddress | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ IpAddress của thực thể AuthorizationAuditLogs. | Optional | `127.0.0.1` | Shop_IdentityDb.sys.columns (iam.AuthorizationAuditLogs.IpAddress, VERIFIED_RUNTIME) |
| 12 | `CreatedAtUtc` | IamUserItemDto.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | IX | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.AuthorizationAuditLogs.CreatedAtUtc, VERIFIED_RUNTIME) |
| 13 | `CorrelationId` | Dynamic / SP-mapped | `string?` | `VARCHAR(64)` | 64 | - | - | YES | - | - | - | - | - | - | NO | Mã tương quan truy vết phân tán xuyên Microservices (X-Correlation-Id). | Optional | `sample_value` | Shop_IdentityDb.sys.columns (iam.AuthorizationAuditLogs.CorrelationId, VERIFIED_RUNTIME) |
| 14 | `Outcome` | Dynamic / SP-mapped | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('SUCCESS') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Outcome của thực thể AuthorizationAuditLogs. | NOT NULL | `sample_value` | Shop_IdentityDb.sys.columns (iam.AuthorizationAuditLogs.Outcome, VERIFIED_RUNTIME) |

## TBL-IDENTITY-DATASCOPES — `iam.DataScopes`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `DataScopes` |
| Entity Name / Owner Service | `DataScope` / `IdentityService` |
| Business Description | Danh mục phạm vi dữ liệu (ALL, TENANT, BRANCH, WAREHOUSE, OWN). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `DataScopeId` · FKs: 0 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `9` |
| DDL / Migration Source Paths | `SQL/Table/02_Iam_Authorization_Upgrade.sql:L84` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (6 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `DataScopeId` | DataScopeCatalogDto.DataScopeId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng DataScopes. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.DataScopes.DataScopeId, VERIFIED_RUNTIME) |
| 2 | `ScopeCode` | RoleDataScopeItemDto.ScopeCode | `string` | `VARCHAR(30)` | 30 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ ScopeCode của thực thể DataScopes. | NOT NULL; UNIQUE | `DAT-001` | Shop_IdentityDb.sys.columns (iam.DataScopes.ScopeCode, VERIFIED_RUNTIME) |
| 3 | `ScopeName` | RoleDataScopeItemDto.ScopeName | `string` | `NVARCHAR(150)` | 150 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ScopeName của thực thể DataScopes. | NOT NULL | `Mẫu DataScopes` | Shop_IdentityDb.sys.columns (iam.DataScopes.ScopeName, VERIFIED_RUNTIME) |
| 4 | `Priority` | DataScopeCatalogDto.Priority | `int` | `INT` | - | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Priority của thực thể DataScopes. | NOT NULL | `1` | Shop_IdentityDb.sys.columns (iam.DataScopes.Priority, VERIFIED_RUNTIME) |
| 5 | `Description` | IamRoleItemDto.Description | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Description của thực thể DataScopes. | Optional | `127.0.0.1` | Shop_IdentityDb.sys.columns (iam.DataScopes.Description, VERIFIED_RUNTIME) |
| 6 | `IsActive` | UpdateUserStatusRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_IdentityDb.sys.columns (iam.DataScopes.IsActive, VERIFIED_RUNTIME) |

## TBL-IDENTITY-ECOSYSTEMS — `iam.Ecosystems`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `Ecosystems` |
| Entity Name / Owner Service | `Ecosystem` / `IdentityService` |
| Business Description | Định nghĩa hệ sinh thái liên chuỗi (VD: ELITE Group) cho phép SSO khách hàng và ví điểm chung. |
| Data Classification / Aggregate Root | Master Data (Tenant Group) / **No** |
| Primary Key / FKs / Indexes | `EcosystemId` · FKs: 0 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `1` |
| DDL / Migration Source Paths | `SQL/Table/03_MultiStore_SingleIndustry_Ecosystem.sql:L31` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (9 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `EcosystemId` | UserSummaryDto.EcosystemId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Mã hệ sinh thái liên chuỗi (tham chiếu logic tới Shop_IdentityDb.iam.Ecosystems). | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.Ecosystems.EcosystemId, VERIFIED_RUNTIME) |
| 2 | `EcosystemCode` | UserSummaryDto.EcosystemCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ EcosystemCode của thực thể Ecosystems. | NOT NULL; UNIQUE | `ECO-001` | Shop_IdentityDb.sys.columns (iam.Ecosystems.EcosystemCode, VERIFIED_RUNTIME) |
| 3 | `EcosystemName` | UserSummaryDto.EcosystemName | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ EcosystemName của thực thể Ecosystems. | NOT NULL | `Mẫu Ecosystems` | Shop_IdentityDb.sys.columns (iam.Ecosystems.EcosystemName, VERIFIED_RUNTIME) |
| 4 | `SharedLoyaltyEnabled` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SharedLoyaltyEnabled của thực thể Ecosystems. | NOT NULL | `1 (true)` | Shop_IdentityDb.sys.columns (iam.Ecosystems.SharedLoyaltyEnabled, VERIFIED_RUNTIME) |
| 5 | `PointsPerVnd` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,6)` | - | 18 | 6 | NO | ((0.0001)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PointsPerVnd của thực thể Ecosystems. | NOT NULL | `10.000` | Shop_IdentityDb.sys.columns (iam.Ecosystems.PointsPerVnd, VERIFIED_RUNTIME) |
| 6 | `VndPerPoint` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((100)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ VndPerPoint của thực thể Ecosystems. | NOT NULL | `150000.00` | Shop_IdentityDb.sys.columns (iam.Ecosystems.VndPerPoint, VERIFIED_RUNTIME) |
| 7 | `Description` | IamRoleItemDto.Description | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Description của thực thể Ecosystems. | Optional | `127.0.0.1` | Shop_IdentityDb.sys.columns (iam.Ecosystems.Description, VERIFIED_RUNTIME) |
| 8 | `IsActive` | UpdateUserStatusRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_IdentityDb.sys.columns (iam.Ecosystems.IsActive, VERIFIED_RUNTIME) |
| 9 | `CreatedAtUtc` | IamUserItemDto.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.Ecosystems.CreatedAtUtc, VERIFIED_RUNTIME) |

## TBL-IDENTITY-LOGINAUDITLOGS — `iam.LoginAuditLogs`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `LoginAuditLogs` |
| Entity Name / Owner Service | `LoginAuditLog` / `IdentityService` |
| Business Description | Nhật ký đăng nhập legacy (hiện 0 dòng tại runtime; luồng AuthService ghi vào AuthorizationAuditLogs). |
| Data Classification / Aggregate Root | Audit Data / **No** |
| Primary Key / FKs / Indexes | `LoginAuditId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **Yes** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `0` |
| DDL / Migration Source Paths | `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L658`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L675`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L684`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L690`, `SQL/Table/IdentityDb_01_Tables.sql:L658` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (9 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `LoginAuditId` | Dynamic / SP-mapped | `long` | `BIGINT` | - | - | - | NO | - | PK | - | - | IX | IDENTITY | NO | Khóa chính định danh duy nhất bản ghi của bảng LoginAuditLogs. | NOT NULL; PK | `1` | Shop_IdentityDb.sys.columns (iam.LoginAuditLogs.LoginAuditId, VERIFIED_RUNTIME) |
| 2 | `UserId` | UserSessionDto.UserId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ UserId của thực thể LoginAuditLogs. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.LoginAuditLogs.UserId, VERIFIED_RUNTIME) |
| 3 | `Username` | LoginRequest.Username | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ Username của thực thể LoginAuditLogs. | Optional | `Mẫu LoginAuditLogs` | Shop_IdentityDb.sys.columns (iam.LoginAuditLogs.Username, VERIFIED_RUNTIME) |
| 4 | `LoginTimeUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ LoginTimeUtc của thực thể LoginAuditLogs. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.LoginAuditLogs.LoginTimeUtc, VERIFIED_RUNTIME) |
| 5 | `IsSuccess` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsSuccess của thực thể LoginAuditLogs. | NOT NULL | `0 (false)` | Shop_IdentityDb.sys.columns (iam.LoginAuditLogs.IsSuccess, VERIFIED_RUNTIME) |
| 6 | `FailureReason` | Dynamic / SP-mapped | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ FailureReason của thực thể LoginAuditLogs. | Optional | `sample_value` | Shop_IdentityDb.sys.columns (iam.LoginAuditLogs.FailureReason, VERIFIED_RUNTIME) |
| 7 | `IpAddress` | UserSessionDto.IpAddress | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ IpAddress của thực thể LoginAuditLogs. | Optional | `127.0.0.1` | Shop_IdentityDb.sys.columns (iam.LoginAuditLogs.IpAddress, VERIFIED_RUNTIME) |
| 8 | `UserAgent` | UserSessionDto.UserAgent | `string?` | `NVARCHAR(1000)` | 1000 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ UserAgent của thực thể LoginAuditLogs. | Optional | `sample_value` | Shop_IdentityDb.sys.columns (iam.LoginAuditLogs.UserAgent, VERIFIED_RUNTIME) |
| 9 | `CreatedAtUtc` | IamUserItemDto.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.LoginAuditLogs.CreatedAtUtc, VERIFIED_RUNTIME) |

## TBL-IDENTITY-MENUS — `iam.Menus`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `Menus` |
| Entity Name / Owner Service | `Menu` / `IdentityService` |
| Business Description | Cấu hình cây menu động gắn với quyền truy cập. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `MenuId` · FKs: 2 · UQs: 0 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `3` |
| DDL / Migration Source Paths | `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L738`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L757`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L763`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L769`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L775` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (11 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `MenuId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng Menus. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.Menus.MenuId, VERIFIED_RUNTIME) |
| 2 | `ParentMenuId` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | iam.Menus.MenuId | - | - | - | NO | Khóa ngoại tham chiếu tới iam.Menus.MenuId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.Menus.ParentMenuId, VERIFIED_RUNTIME) |
| 3 | `ModuleId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | iam.Modules.ModuleId | - | - | - | NO | Khóa ngoại tham chiếu tới iam.Modules.ModuleId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.Menus.ModuleId, VERIFIED_RUNTIME) |
| 4 | `MenuCode` | Dynamic / SP-mapped | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ MenuCode của thực thể Menus. | NOT NULL | `MEN-001` | Shop_IdentityDb.sys.columns (iam.Menus.MenuCode, VERIFIED_RUNTIME) |
| 5 | `MenuName` | Dynamic / SP-mapped | `string` | `NVARCHAR(255)` | 255 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ MenuName của thực thể Menus. | NOT NULL | `Mẫu Menus` | Shop_IdentityDb.sys.columns (iam.Menus.MenuName, VERIFIED_RUNTIME) |
| 6 | `RoutePath` | Dynamic / SP-mapped | `string?` | `VARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RoutePath của thực thể Menus. | Optional | `sample_value` | Shop_IdentityDb.sys.columns (iam.Menus.RoutePath, VERIFIED_RUNTIME) |
| 7 | `Icon` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Icon của thực thể Menus. | Optional | `sample_value` | Shop_IdentityDb.sys.columns (iam.Menus.Icon, VERIFIED_RUNTIME) |
| 8 | `DisplayOrder` | OrganizationIndustryDto.DisplayOrder | `int` | `INT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DisplayOrder của thực thể Menus. | NOT NULL | `1` | Shop_IdentityDb.sys.columns (iam.Menus.DisplayOrder, VERIFIED_RUNTIME) |
| 9 | `RequiredPermissionCode` | Dynamic / SP-mapped | `string?` | `VARCHAR(200)` | 200 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RequiredPermissionCode của thực thể Menus. | Optional | `MEN-001` | Shop_IdentityDb.sys.columns (iam.Menus.RequiredPermissionCode, VERIFIED_RUNTIME) |
| 10 | `IsActive` | UpdateUserStatusRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_IdentityDb.sys.columns (iam.Menus.IsActive, VERIFIED_RUNTIME) |
| 11 | `CreatedAtUtc` | IamUserItemDto.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.Menus.CreatedAtUtc, VERIFIED_RUNTIME) |

## TBL-IDENTITY-MIGRATIONHISTORY — `iam.MigrationHistory`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `MigrationHistory` |
| Entity Name / Owner Service | `MigrationHistory` / `IdentityService` |
| Business Description | Lịch sử phiên bản schema nội bộ của Shop_IdentityDb. |
| Data Classification / Aggregate Root | Metadata / Versioning / **No** |
| Primary Key / FKs / Indexes | `MigrationId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `1` |
| DDL / Migration Source Paths | `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L50`, `SQL/Table/IdentityDb_01_Tables.sql:L50` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (6 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `MigrationId` | Dynamic / SP-mapped | `long` | `BIGINT` | - | - | - | NO | - | PK | - | - | IX | IDENTITY | NO | Khóa chính định danh duy nhất bản ghi của bảng MigrationHistory. | NOT NULL; PK | `1` | Shop_IdentityDb.sys.columns (iam.MigrationHistory.MigrationId, VERIFIED_RUNTIME) |
| 2 | `MigrationCode` | Dynamic / SP-mapped | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ MigrationCode của thực thể MigrationHistory. | NOT NULL | `MIG-001` | Shop_IdentityDb.sys.columns (iam.MigrationHistory.MigrationCode, VERIFIED_RUNTIME) |
| 3 | `MigrationName` | Dynamic / SP-mapped | `string` | `NVARCHAR(255)` | 255 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ MigrationName của thực thể MigrationHistory. | NOT NULL | `Mẫu MigrationHistory` | Shop_IdentityDb.sys.columns (iam.MigrationHistory.MigrationName, VERIFIED_RUNTIME) |
| 4 | `AppliedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ AppliedAtUtc của thực thể MigrationHistory. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.MigrationHistory.AppliedAtUtc, VERIFIED_RUNTIME) |
| 5 | `AppliedBy` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AppliedBy của thực thể MigrationHistory. | Optional | `sample_value` | Shop_IdentityDb.sys.columns (iam.MigrationHistory.AppliedBy, VERIFIED_RUNTIME) |
| 6 | `Notes` | Dynamic / SP-mapped | `string?` | `NVARCHAR(1000)` | 1000 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Notes của thực thể MigrationHistory. | Optional | `sample_value` | Shop_IdentityDb.sys.columns (iam.MigrationHistory.Notes, VERIFIED_RUNTIME) |

## TBL-IDENTITY-MODULES — `iam.Modules`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `Modules` |
| Entity Name / Owner Service | `Module` / `IdentityService` |
| Business Description | Danh mục phân hệ chức năng để tổ chức quyền và DataScope. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `ModuleId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `13` |
| DDL / Migration Source Paths | `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L263`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L278`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L284`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L290`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L296` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (7 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `ModuleId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng Modules. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.Modules.ModuleId, VERIFIED_RUNTIME) |
| 2 | `ModuleCode` | RoleDataScopeItemDto.ModuleCode | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ ModuleCode của thực thể Modules. | NOT NULL | `MOD-001` | Shop_IdentityDb.sys.columns (iam.Modules.ModuleCode, VERIFIED_RUNTIME) |
| 3 | `ModuleName` | PermissionCatalogDto.ModuleName | `string` | `NVARCHAR(255)` | 255 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ModuleName của thực thể Modules. | NOT NULL | `Mẫu Modules` | Shop_IdentityDb.sys.columns (iam.Modules.ModuleName, VERIFIED_RUNTIME) |
| 4 | `Description` | IamRoleItemDto.Description | `string?` | `NVARCHAR(1000)` | 1000 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Description của thực thể Modules. | Optional | `127.0.0.1` | Shop_IdentityDb.sys.columns (iam.Modules.Description, VERIFIED_RUNTIME) |
| 5 | `DisplayOrder` | OrganizationIndustryDto.DisplayOrder | `int` | `INT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DisplayOrder của thực thể Modules. | NOT NULL | `1` | Shop_IdentityDb.sys.columns (iam.Modules.DisplayOrder, VERIFIED_RUNTIME) |
| 6 | `IsActive` | UpdateUserStatusRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_IdentityDb.sys.columns (iam.Modules.IsActive, VERIFIED_RUNTIME) |
| 7 | `CreatedAtUtc` | IamUserItemDto.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.Modules.CreatedAtUtc, VERIFIED_RUNTIME) |

## TBL-IDENTITY-ORGANIZATIONINDUSTRIES — `iam.OrganizationIndustries`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `OrganizationIndustries` |
| Entity Name / Owner Service | `OrganizationIndustrie` / `IdentityService` |
| Business Description | Ánh xạ các mã ngành hàng (IndustryCode) mà mỗi tổ chức/cửa hàng được phép kinh doanh. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `IndustryCode, OrganizationId` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `21` |
| DDL / Migration Source Paths | `SQL/Table/01_MultiOrg_Tenant_Upgrade.sql:L51` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (5 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `OrganizationId` | LoginRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | iam.Organizations.OrganizationId | - | IX | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.OrganizationIndustries.OrganizationId, VERIFIED_RUNTIME) |
| 2 | `IndustryCode` | OrganizationIndustryDto.IndustryCode | `string` | `VARCHAR(30)` | 30 | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng OrganizationIndustries. | NOT NULL; PK | `ORG-001` | Shop_IdentityDb.sys.columns (iam.OrganizationIndustries.IndustryCode, VERIFIED_RUNTIME) |
| 3 | `IndustryName` | OrganizationIndustryDto.IndustryName | `string` | `NVARCHAR(150)` | 150 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IndustryName của thực thể OrganizationIndustries. | NOT NULL | `Mẫu OrganizationIndustries` | Shop_IdentityDb.sys.columns (iam.OrganizationIndustries.IndustryName, VERIFIED_RUNTIME) |
| 4 | `DisplayOrder` | OrganizationIndustryDto.DisplayOrder | `int` | `INT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DisplayOrder của thực thể OrganizationIndustries. | NOT NULL | `1` | Shop_IdentityDb.sys.columns (iam.OrganizationIndustries.DisplayOrder, VERIFIED_RUNTIME) |
| 5 | `IsActive` | UpdateUserStatusRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_IdentityDb.sys.columns (iam.OrganizationIndustries.IsActive, VERIFIED_RUNTIME) |

## TBL-IDENTITY-ORGANIZATIONS — `iam.Organizations`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `Organizations` |
| Entity Name / Owner Service | `Organization` / `IdentityService` |
| Business Description | Nguồn chân lý (Source of Truth) cho danh sách tổ chức/cửa hàng (8 cửa hàng đơn ngành + HQ), chế độ xác thực khách hàng (ISOLATED/ECOSYSTEM_SSO). |
| Data Classification / Aggregate Root | Master Data (Tenant Root) / **Yes** |
| Primary Key / FKs / Indexes | `OrganizationId` · FKs: 0 · UQs: 2 · CHECKs: 0 · Indexes: 3 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `11` |
| DDL / Migration Source Paths | `SQL/Table/01_MultiOrg_Tenant_Upgrade.sql:L33`, `SQL/Table/03_MultiStore_SingleIndustry_Ecosystem.sql:L47`, `SQL/Table/03_MultiStore_SingleIndustry_Ecosystem.sql:L49`, `SQL/Table/03_MultiStore_SingleIndustry_Ecosystem.sql:L51`, `SQL/Table/03_MultiStore_SingleIndustry_Ecosystem.sql:L53` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (15 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `OrganizationId` | LoginRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.Organizations.OrganizationId, VERIFIED_RUNTIME) |
| 2 | `OrganizationCode` | UserSummaryDto.OrganizationCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ OrganizationCode của thực thể Organizations. | NOT NULL; UNIQUE | `ORG-001` | Shop_IdentityDb.sys.columns (iam.Organizations.OrganizationCode, VERIFIED_RUNTIME) |
| 3 | `OrganizationName` | UserSummaryDto.OrganizationName | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ OrganizationName của thực thể Organizations. | NOT NULL | `Mẫu Organizations` | Shop_IdentityDb.sys.columns (iam.Organizations.OrganizationName, VERIFIED_RUNTIME) |
| 4 | `Slug` | OrganizationDto.Slug | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ Slug của thực thể Organizations. | NOT NULL; UNIQUE | `sample_value` | Shop_IdentityDb.sys.columns (iam.Organizations.Slug, VERIFIED_RUNTIME) |
| 5 | `Tagline` | OrganizationDto.Tagline | `string?` | `NVARCHAR(300)` | 300 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Tagline của thực thể Organizations. | Optional | `sample_value` | Shop_IdentityDb.sys.columns (iam.Organizations.Tagline, VERIFIED_RUNTIME) |
| 6 | `PrimaryColor` | OrganizationDto.PrimaryColor | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('#6366f1') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PrimaryColor của thực thể Organizations. | NOT NULL | `sample_value` | Shop_IdentityDb.sys.columns (iam.Organizations.PrimaryColor, VERIFIED_RUNTIME) |
| 7 | `Hotline` | OrganizationDto.Hotline | `string?` | `VARCHAR(30)` | 30 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Hotline của thực thể Organizations. | Optional | `sample_value` | Shop_IdentityDb.sys.columns (iam.Organizations.Hotline, VERIFIED_RUNTIME) |
| 8 | `Headquarters` | OrganizationDto.Headquarters | `string?` | `NVARCHAR(300)` | 300 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Headquarters của thực thể Organizations. | Optional | `sample_value` | Shop_IdentityDb.sys.columns (iam.Organizations.Headquarters, VERIFIED_RUNTIME) |
| 9 | `IsActive` | UpdateUserStatusRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_IdentityDb.sys.columns (iam.Organizations.IsActive, VERIFIED_RUNTIME) |
| 10 | `CreatedAtUtc` | IamUserItemDto.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.Organizations.CreatedAtUtc, VERIFIED_RUNTIME) |
| 11 | `PrimaryIndustryCode` | UserSummaryDto.PrimaryIndustryCode | `string?` | `VARCHAR(30)` | 30 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PrimaryIndustryCode của thực thể Organizations. | Optional | `ORG-001` | Shop_IdentityDb.sys.columns (iam.Organizations.PrimaryIndustryCode, VERIFIED_RUNTIME) |
| 12 | `EcosystemId` | UserSummaryDto.EcosystemId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Mã hệ sinh thái liên chuỗi (tham chiếu logic tới Shop_IdentityDb.iam.Ecosystems). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.Organizations.EcosystemId, VERIFIED_RUNTIME) |
| 13 | `CustomerAuthMode` | UserSummaryDto.CustomerAuthMode | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('ISOLATED') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CustomerAuthMode của thực thể Organizations. | NOT NULL | `sample_value` | Shop_IdentityDb.sys.columns (iam.Organizations.CustomerAuthMode, VERIFIED_RUNTIME) |
| 14 | `StorefrontPort` | UserRecord.StorefrontPort | `int?` | `INT` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ StorefrontPort của thực thể Organizations. | Optional | `1` | Shop_IdentityDb.sys.columns (iam.Organizations.StorefrontPort, VERIFIED_RUNTIME) |
| 15 | `AdminPort` | UserRecord.AdminPort | `int?` | `INT` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AdminPort của thực thể Organizations. | Optional | `1` | Shop_IdentityDb.sys.columns (iam.Organizations.AdminPort, VERIFIED_RUNTIME) |

## TBL-IDENTITY-PASSWORDHISTORIES — `iam.PasswordHistories`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `PasswordHistories` |
| Entity Name / Owner Service | `PasswordHistorie` / `IdentityService` |
| Business Description | Lưu lịch sử băm mật khẩu để chống tái sử dụng mật khẩu cũ. |
| Data Classification / Aggregate Root | Security / Historical Data / **No** |
| Primary Key / FKs / Indexes | `PasswordHistoryId` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **Yes** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `0` |
| DDL / Migration Source Paths | `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L705`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L717`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L723`, `SQL/Table/IdentityDb_01_Tables.sql:L705`, `SQL/Table/IdentityDb_01_Tables.sql:L717` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (4 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `PasswordHistoryId` | Dynamic / SP-mapped | `long` | `BIGINT` | - | - | - | NO | - | PK | - | - | IX | IDENTITY | YES | Khóa chính định danh duy nhất bản ghi của bảng PasswordHistories. | NOT NULL; PK | `1` | Shop_IdentityDb.sys.columns (iam.PasswordHistories.PasswordHistoryId, VERIFIED_RUNTIME) |
| 2 | `UserId` | UserSessionDto.UserId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | iam.Users.UserId | - | IX | - | NO | Khóa ngoại tham chiếu tới iam.Users.UserId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.PasswordHistories.UserId, VERIFIED_RUNTIME) |
| 3 | `PasswordHash` | UserRecord.PasswordHash | `string` | `VARCHAR(500)` | 500 | - | - | NO | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ PasswordHash của thực thể PasswordHistories. | NOT NULL | `PBKDF2$<base64_salt>$<base64_hash>` | Shop_IdentityDb.sys.columns (iam.PasswordHistories.PasswordHash, VERIFIED_RUNTIME) |
| 4 | `CreatedAtUtc` | IamUserItemDto.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | IX | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.PasswordHistories.CreatedAtUtc, VERIFIED_RUNTIME) |

## TBL-IDENTITY-PASSWORDRESETTOKENS — `iam.PasswordResetTokens`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `PasswordResetTokens` |
| Entity Name / Owner Service | `PasswordResetToken` / `IdentityService` |
| Business Description | Lưu token đặt lại mật khẩu 1 lần có thời hạn 15 phút (dạng SHA-256 hash). |
| Data Classification / Aggregate Root | Security / Temporary Data / **No** |
| Primary Key / FKs / Indexes | `TokenId` · FKs: 1 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **Yes** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `0` |
| DDL / Migration Source Paths | `SQL/Table/08_V6_Iam_Security_Hardening.sql:L74` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (7 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `TokenId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng PasswordResetTokens. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.PasswordResetTokens.TokenId, VERIFIED_RUNTIME) |
| 2 | `UserId` | UserSessionDto.UserId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | iam.Users.UserId | - | - | - | NO | Khóa ngoại tham chiếu tới iam.Users.UserId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.PasswordResetTokens.UserId, VERIFIED_RUNTIME) |
| 3 | `TokenHash` | Dynamic / SP-mapped | `string` | `VARCHAR(128)` | 128 | - | - | NO | - | - | - | UQ | IX | - | YES | Thuộc tính nghiệp vụ TokenHash của thực thể PasswordResetTokens. | NOT NULL; UNIQUE | `e3b0c44298fc1c149afbf4c8996fb924...` | Shop_IdentityDb.sys.columns (iam.PasswordResetTokens.TokenHash, VERIFIED_RUNTIME) |
| 4 | `ExpiresAtUtc` | AuthResponse.ExpiresAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ExpiresAtUtc của thực thể PasswordResetTokens. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.PasswordResetTokens.ExpiresAtUtc, VERIFIED_RUNTIME) |
| 5 | `UsedAtUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ UsedAtUtc của thực thể PasswordResetTokens. | Optional | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.PasswordResetTokens.UsedAtUtc, VERIFIED_RUNTIME) |
| 6 | `RequestedIp` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RequestedIp của thực thể PasswordResetTokens. | Optional | `127.0.0.1` | Shop_IdentityDb.sys.columns (iam.PasswordResetTokens.RequestedIp, VERIFIED_RUNTIME) |
| 7 | `CreatedAtUtc` | IamUserItemDto.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.PasswordResetTokens.CreatedAtUtc, VERIFIED_RUNTIME) |

## TBL-IDENTITY-PERMISSIONS — `iam.Permissions`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `Permissions` |
| Entity Name / Owner Service | `Permission` / `IdentityService` |
| Business Description | Danh mục chuẩn 56 quyền nghiệp vụ chi tiết theo cấu trúc module.resource.action. |
| Data Classification / Aggregate Root | Security Data / **No** |
| Primary Key / FKs / Indexes | `PermissionId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 3 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `56` |
| DDL / Migration Source Paths | `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L311`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L328`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L334`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L340`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L346` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (10 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `PermissionId` | PermissionCatalogDto.PermissionId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng Permissions. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.Permissions.PermissionId, VERIFIED_RUNTIME) |
| 2 | `PermissionCode` | SetUserPermissionOverrideRequest.PermissionCode | `string` | `VARCHAR(200)` | 200 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ PermissionCode của thực thể Permissions. | NOT NULL | `PER-001` | Shop_IdentityDb.sys.columns (iam.Permissions.PermissionCode, VERIFIED_RUNTIME) |
| 3 | `PermissionName` | PermissionCatalogDto.PermissionName | `string` | `NVARCHAR(255)` | 255 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PermissionName của thực thể Permissions. | NOT NULL | `Mẫu Permissions` | Shop_IdentityDb.sys.columns (iam.Permissions.PermissionName, VERIFIED_RUNTIME) |
| 4 | `ModuleCode` | RoleDataScopeItemDto.ModuleCode | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ ModuleCode của thực thể Permissions. | NOT NULL | `PER-001` | Shop_IdentityDb.sys.columns (iam.Permissions.ModuleCode, VERIFIED_RUNTIME) |
| 5 | `ActionCode` | PermissionCatalogDto.ActionCode | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ActionCode của thực thể Permissions. | NOT NULL | `PER-001` | Shop_IdentityDb.sys.columns (iam.Permissions.ActionCode, VERIFIED_RUNTIME) |
| 6 | `Description` | IamRoleItemDto.Description | `string?` | `NVARCHAR(1000)` | 1000 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Description của thực thể Permissions. | Optional | `127.0.0.1` | Shop_IdentityDb.sys.columns (iam.Permissions.Description, VERIFIED_RUNTIME) |
| 7 | `IsSystemPermission` | PermissionCatalogDto.IsSystemPermission | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsSystemPermission của thực thể Permissions. | NOT NULL | `0 (false)` | Shop_IdentityDb.sys.columns (iam.Permissions.IsSystemPermission, VERIFIED_RUNTIME) |
| 8 | `IsActive` | UpdateUserStatusRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_IdentityDb.sys.columns (iam.Permissions.IsActive, VERIFIED_RUNTIME) |
| 9 | `CreatedAtUtc` | IamUserItemDto.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.Permissions.CreatedAtUtc, VERIFIED_RUNTIME) |
| 10 | `ResourceCode` | PermissionCatalogDto.ResourceCode | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ResourceCode của thực thể Permissions. | Optional | `PER-001` | Shop_IdentityDb.sys.columns (iam.Permissions.ResourceCode, VERIFIED_RUNTIME) |

## TBL-IDENTITY-REFRESHTOKENS — `iam.RefreshTokens`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `RefreshTokens` |
| Entity Name / Owner Service | `RefreshToken` / `IdentityService` |
| Business Description | Lưu mã băm SHA-256 của Refresh Token kèm chuỗi xoay vòng (Token Rotation) và phát hiện tái sử dụng bất hợp pháp (Reuse Detection -> THROW 50008). |
| Data Classification / Aggregate Root | Security / Token Data / **No** |
| Primary Key / FKs / Indexes | `RefreshTokenId` · FKs: 2 · UQs: 0 · CHECKs: 0 · Indexes: 4 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **Yes** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `36` |
| DDL / Migration Source Paths | `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L569`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L589`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L598`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L604`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L613` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (15 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `RefreshTokenId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | YES | Khóa chính định danh duy nhất bản ghi của bảng RefreshTokens. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.RefreshTokens.RefreshTokenId, VERIFIED_RUNTIME) |
| 2 | `UserId` | UserSessionDto.UserId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | iam.Users.UserId | - | IX | - | NO | Khóa ngoại tham chiếu tới iam.Users.UserId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.RefreshTokens.UserId, VERIFIED_RUNTIME) |
| 3 | `SessionId` | UserSessionDto.SessionId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | iam.UserSessions.SessionId | - | IX | - | NO | Khóa ngoại tham chiếu tới iam.UserSessions.SessionId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.RefreshTokens.SessionId, VERIFIED_RUNTIME) |
| 4 | `TokenHash` | Dynamic / SP-mapped | `string` | `VARCHAR(1000)` | 1000 | - | - | NO | - | - | - | - | IX | - | YES | Thuộc tính nghiệp vụ TokenHash của thực thể RefreshTokens. | NOT NULL | `e3b0c44298fc1c149afbf4c8996fb924...` | Shop_IdentityDb.sys.columns (iam.RefreshTokens.TokenHash, VERIFIED_RUNTIME) |
| 5 | `IssuedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IssuedAtUtc của thực thể RefreshTokens. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.RefreshTokens.IssuedAtUtc, VERIFIED_RUNTIME) |
| 6 | `ExpiresAtUtc` | AuthResponse.ExpiresAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ ExpiresAtUtc của thực thể RefreshTokens. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.RefreshTokens.ExpiresAtUtc, VERIFIED_RUNTIME) |
| 7 | `RevokedAtUtc` | UserSessionDto.RevokedAtUtc | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RevokedAtUtc của thực thể RefreshTokens. | Optional | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.RefreshTokens.RevokedAtUtc, VERIFIED_RUNTIME) |
| 8 | `IsRevoked` | UserSessionDto.IsRevoked | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ IsRevoked của thực thể RefreshTokens. | NOT NULL | `0 (false)` | Shop_IdentityDb.sys.columns (iam.RefreshTokens.IsRevoked, VERIFIED_RUNTIME) |
| 9 | `ReplacedByTokenId` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ReplacedByTokenId của thực thể RefreshTokens. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.RefreshTokens.ReplacedByTokenId, VERIFIED_RUNTIME) |
| 10 | `IpAddress` | UserSessionDto.IpAddress | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ IpAddress của thực thể RefreshTokens. | Optional | `127.0.0.1` | Shop_IdentityDb.sys.columns (iam.RefreshTokens.IpAddress, VERIFIED_RUNTIME) |
| 11 | `UserAgent` | UserSessionDto.UserAgent | `string?` | `NVARCHAR(1000)` | 1000 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ UserAgent của thực thể RefreshTokens. | Optional | `sample_value` | Shop_IdentityDb.sys.columns (iam.RefreshTokens.UserAgent, VERIFIED_RUNTIME) |
| 12 | `CreatedAtUtc` | IamUserItemDto.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.RefreshTokens.CreatedAtUtc, VERIFIED_RUNTIME) |
| 13 | `TokenFamilyId` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TokenFamilyId của thực thể RefreshTokens. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.RefreshTokens.TokenFamilyId, VERIFIED_RUNTIME) |
| 14 | `ReuseDetectedAtUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ReuseDetectedAtUtc của thực thể RefreshTokens. | Optional | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.RefreshTokens.ReuseDetectedAtUtc, VERIFIED_RUNTIME) |
| 15 | `RevokedReason` | UserSessionDto.RevokedReason | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RevokedReason của thực thể RefreshTokens. | Optional | `sample_value` | Shop_IdentityDb.sys.columns (iam.RefreshTokens.RevokedReason, VERIFIED_RUNTIME) |

## TBL-IDENTITY-RESOURCES — `iam.Resources`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `Resources` |
| Entity Name / Owner Service | `Resource` / `IdentityService` |
| Business Description | Danh mục tài nguyên thuộc từng phân hệ. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `ResourceId` · FKs: 0 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `22` |
| DDL / Migration Source Paths | `SQL/Table/02_Iam_Authorization_Upgrade.sql:L50` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (7 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `ResourceId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng Resources. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.Resources.ResourceId, VERIFIED_RUNTIME) |
| 2 | `ModuleCode` | RoleDataScopeItemDto.ModuleCode | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ ModuleCode của thực thể Resources. | NOT NULL; UNIQUE | `RES-001` | Shop_IdentityDb.sys.columns (iam.Resources.ModuleCode, VERIFIED_RUNTIME) |
| 3 | `ResourceCode` | PermissionCatalogDto.ResourceCode | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ ResourceCode của thực thể Resources. | NOT NULL; UNIQUE | `RES-001` | Shop_IdentityDb.sys.columns (iam.Resources.ResourceCode, VERIFIED_RUNTIME) |
| 4 | `ResourceName` | Dynamic / SP-mapped | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ResourceName của thực thể Resources. | NOT NULL | `Mẫu Resources` | Shop_IdentityDb.sys.columns (iam.Resources.ResourceName, VERIFIED_RUNTIME) |
| 5 | `DisplayOrder` | OrganizationIndustryDto.DisplayOrder | `int` | `INT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DisplayOrder của thực thể Resources. | NOT NULL | `1` | Shop_IdentityDb.sys.columns (iam.Resources.DisplayOrder, VERIFIED_RUNTIME) |
| 6 | `IsActive` | UpdateUserStatusRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_IdentityDb.sys.columns (iam.Resources.IsActive, VERIFIED_RUNTIME) |
| 7 | `CreatedAtUtc` | IamUserItemDto.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.Resources.CreatedAtUtc, VERIFIED_RUNTIME) |

## TBL-IDENTITY-ROLEDATASCOPES — `iam.RoleDataScopes`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `RoleDataScopes` |
| Entity Name / Owner Service | `RoleDataScope` / `IdentityService` |
| Business Description | Gán phạm vi dữ liệu theo cặp (Role, Module). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `RoleDataScopeId` · FKs: 2 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | UpdatedAtUtc, UpdatedBy · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `24` |
| DDL / Migration Source Paths | `SQL/Table/02_Iam_Authorization_Upgrade.sql:L98` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (8 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `RoleDataScopeId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng RoleDataScopes. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.RoleDataScopes.RoleDataScopeId, VERIFIED_RUNTIME) |
| 2 | `RoleId` | IamRoleItemDto.RoleId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | iam.Roles.RoleId | UQ | IX | - | NO | Khóa ngoại tham chiếu tới iam.Roles.RoleId. | NOT NULL; UNIQUE | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.RoleDataScopes.RoleId, VERIFIED_RUNTIME) |
| 3 | `ModuleCode` | RoleDataScopeItemDto.ModuleCode | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ ModuleCode của thực thể RoleDataScopes. | NOT NULL; UNIQUE | `ROL-001` | Shop_IdentityDb.sys.columns (iam.RoleDataScopes.ModuleCode, VERIFIED_RUNTIME) |
| 4 | `ScopeCode` | RoleDataScopeItemDto.ScopeCode | `string` | `VARCHAR(30)` | 30 | - | - | NO | - | - | iam.DataScopes.ScopeCode | - | - | - | NO | Khóa ngoại tham chiếu tới iam.DataScopes.ScopeCode. | NOT NULL | `ROL-001` | Shop_IdentityDb.sys.columns (iam.RoleDataScopes.ScopeCode, VERIFIED_RUNTIME) |
| 5 | `CustomFilterJson` | Dynamic / SP-mapped | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Dữ liệu bán cấu trúc định dạng JSON (CustomFilterJson). | Optional | `{"sample":true}` | Shop_IdentityDb.sys.columns (iam.RoleDataScopes.CustomFilterJson, VERIFIED_RUNTIME) |
| 6 | `IsActive` | UpdateUserStatusRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_IdentityDb.sys.columns (iam.RoleDataScopes.IsActive, VERIFIED_RUNTIME) |
| 7 | `UpdatedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.RoleDataScopes.UpdatedAtUtc, VERIFIED_RUNTIME) |
| 8 | `UpdatedBy` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.RoleDataScopes.UpdatedBy, VERIFIED_RUNTIME) |

## TBL-IDENTITY-ROLEPERMISSIONS — `iam.RolePermissions`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `RolePermissions` |
| Entity Name / Owner Service | `RolePermission` / `IdentityService` |
| Business Description | Bảng liên kết nhiều-nhiều gán quyền cho từng vai trò. |
| Data Classification / Aggregate Root | Security Data / **No** |
| Primary Key / FKs / Indexes | `RolePermissionId` · FKs: 2 · UQs: 0 · CHECKs: 0 · Indexes: 3 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `145` |
| DDL / Migration Source Paths | `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L420`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L434`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L440`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L446`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L452` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (6 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `RolePermissionId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng RolePermissions. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.RolePermissions.RolePermissionId, VERIFIED_RUNTIME) |
| 2 | `RoleId` | IamRoleItemDto.RoleId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | iam.Roles.RoleId | - | IX | - | NO | Khóa ngoại tham chiếu tới iam.Roles.RoleId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.RolePermissions.RoleId, VERIFIED_RUNTIME) |
| 3 | `PermissionId` | PermissionCatalogDto.PermissionId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | iam.Permissions.PermissionId | - | IX | - | NO | Khóa ngoại tham chiếu tới iam.Permissions.PermissionId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.RolePermissions.PermissionId, VERIFIED_RUNTIME) |
| 4 | `AssignedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ AssignedAtUtc của thực thể RolePermissions. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.RolePermissions.AssignedAtUtc, VERIFIED_RUNTIME) |
| 5 | `AssignedBy` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AssignedBy của thực thể RolePermissions. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.RolePermissions.AssignedBy, VERIFIED_RUNTIME) |
| 6 | `IsActive` | UpdateUserStatusRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_IdentityDb.sys.columns (iam.RolePermissions.IsActive, VERIFIED_RUNTIME) |

## TBL-IDENTITY-ROLES — `iam.Roles`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `Roles` |
| Entity Name / Owner Service | `Role` / `IdentityService` |
| Business Description | Định nghĩa vai trò hệ thống và vai trò theo doanh nghiệp (SYS_ADMIN, STORE_MANAGER, CASHIER, WAREHOUSE_STAFF, ACCOUNTANT...). |
| Data Classification / Aggregate Root | Security Data / **Yes** |
| Primary Key / FKs / Indexes | `RoleId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAtUtc, CreatedBy, UpdatedAtUtc, UpdatedBy · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `6` |
| DDL / Migration Source Paths | `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L194`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L212`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L218`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L224`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L230` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (12 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `RoleId` | IamRoleItemDto.RoleId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng Roles. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.Roles.RoleId, VERIFIED_RUNTIME) |
| 2 | `RoleCode` | IamRoleItemDto.RoleCode | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ RoleCode của thực thể Roles. | NOT NULL | `ROL-001` | Shop_IdentityDb.sys.columns (iam.Roles.RoleCode, VERIFIED_RUNTIME) |
| 3 | `RoleName` | IamRoleItemDto.RoleName | `string` | `NVARCHAR(255)` | 255 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RoleName của thực thể Roles. | NOT NULL | `Mẫu Roles` | Shop_IdentityDb.sys.columns (iam.Roles.RoleName, VERIFIED_RUNTIME) |
| 4 | `Description` | IamRoleItemDto.Description | `string?` | `NVARCHAR(1000)` | 1000 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Description của thực thể Roles. | Optional | `127.0.0.1` | Shop_IdentityDb.sys.columns (iam.Roles.Description, VERIFIED_RUNTIME) |
| 5 | `IsSystemRole` | IamRoleItemDto.IsSystemRole | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsSystemRole của thực thể Roles. | NOT NULL | `0 (false)` | Shop_IdentityDb.sys.columns (iam.Roles.IsSystemRole, VERIFIED_RUNTIME) |
| 6 | `IsActive` | UpdateUserStatusRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_IdentityDb.sys.columns (iam.Roles.IsActive, VERIFIED_RUNTIME) |
| 7 | `CreatedAtUtc` | IamUserItemDto.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.Roles.CreatedAtUtc, VERIFIED_RUNTIME) |
| 8 | `CreatedBy` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.Roles.CreatedBy, VERIFIED_RUNTIME) |
| 9 | `UpdatedAtUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.Roles.UpdatedAtUtc, VERIFIED_RUNTIME) |
| 10 | `UpdatedBy` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.Roles.UpdatedBy, VERIFIED_RUNTIME) |
| 11 | `PermissionVersion` | IamUserItemDto.PermissionVersion | `int` | `INT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PermissionVersion của thực thể Roles. | NOT NULL | `1` | Shop_IdentityDb.sys.columns (iam.Roles.PermissionVersion, VERIFIED_RUNTIME) |
| 12 | `OrganizationId` | LoginRequest.OrganizationId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.Roles.OrganizationId, VERIFIED_RUNTIME) |

## TBL-IDENTITY-SECURITYPOLICIES — `iam.SecurityPolicies`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `SecurityPolicies` |
| Entity Name / Owner Service | `SecurityPolicie` / `IdentityService` |
| Business Description | Chính sách bảo mật toàn hệ thống (độ dài mật khẩu, ngưỡng khóa đăng nhập sai, thời hạn token). |
| Data Classification / Aggregate Root | Security Configuration / **No** |
| Primary Key / FKs / Indexes | `PolicyId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAtUtc, UpdatedAtUtc · Optimistic Lock (ROWVERSION) |
| Contains Sensitive Data / Retention | **Yes** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `1` |
| DDL / Migration Source Paths | `SQL/Table/IdentityDb_01_Tables.sql` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (17 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `PolicyId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng SecurityPolicies. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.SecurityPolicies.PolicyId, VERIFIED_RUNTIME) |
| 2 | `PolicyCode` | Dynamic / SP-mapped | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ PolicyCode của thực thể SecurityPolicies. | NOT NULL | `SEC-001` | Shop_IdentityDb.sys.columns (iam.SecurityPolicies.PolicyCode, VERIFIED_RUNTIME) |
| 3 | `TenantRef` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | IX | - | NO | Mã tham chiếu logic xuyên Microservice (TenantRef, không có Foreign Key vật lý). | Optional | `sample_value` | Shop_IdentityDb.sys.columns (iam.SecurityPolicies.TenantRef, VERIFIED_RUNTIME) |
| 4 | `MinPasswordLength` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((8)) | - | - | - | - | - | YES | Thuộc tính nghiệp vụ MinPasswordLength của thực thể SecurityPolicies. | NOT NULL | `1` | Shop_IdentityDb.sys.columns (iam.SecurityPolicies.MinPasswordLength, VERIFIED_RUNTIME) |
| 5 | `RequireUppercase` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RequireUppercase của thực thể SecurityPolicies. | NOT NULL | `0 (false)` | Shop_IdentityDb.sys.columns (iam.SecurityPolicies.RequireUppercase, VERIFIED_RUNTIME) |
| 6 | `RequireLowercase` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RequireLowercase của thực thể SecurityPolicies. | NOT NULL | `0 (false)` | Shop_IdentityDb.sys.columns (iam.SecurityPolicies.RequireLowercase, VERIFIED_RUNTIME) |
| 7 | `RequireDigit` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RequireDigit của thực thể SecurityPolicies. | NOT NULL | `0 (false)` | Shop_IdentityDb.sys.columns (iam.SecurityPolicies.RequireDigit, VERIFIED_RUNTIME) |
| 8 | `RequireSpecialChar` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RequireSpecialChar của thực thể SecurityPolicies. | NOT NULL | `0 (false)` | Shop_IdentityDb.sys.columns (iam.SecurityPolicies.RequireSpecialChar, VERIFIED_RUNTIME) |
| 9 | `PasswordHistoryCount` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((3)) | - | - | - | - | - | YES | Thuộc tính nghiệp vụ PasswordHistoryCount của thực thể SecurityPolicies. | NOT NULL | `1` | Shop_IdentityDb.sys.columns (iam.SecurityPolicies.PasswordHistoryCount, VERIFIED_RUNTIME) |
| 10 | `MaxFailedLoginCount` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((5)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ MaxFailedLoginCount của thực thể SecurityPolicies. | NOT NULL | `1` | Shop_IdentityDb.sys.columns (iam.SecurityPolicies.MaxFailedLoginCount, VERIFIED_RUNTIME) |
| 11 | `LockoutMinutes` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((15)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LockoutMinutes của thực thể SecurityPolicies. | NOT NULL | `1` | Shop_IdentityDb.sys.columns (iam.SecurityPolicies.LockoutMinutes, VERIFIED_RUNTIME) |
| 12 | `AccessTokenMinutes` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((15)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AccessTokenMinutes của thực thể SecurityPolicies. | NOT NULL | `1` | Shop_IdentityDb.sys.columns (iam.SecurityPolicies.AccessTokenMinutes, VERIFIED_RUNTIME) |
| 13 | `RefreshTokenDays` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((30)) | - | - | - | - | - | YES | Thuộc tính nghiệp vụ RefreshTokenDays của thực thể SecurityPolicies. | NOT NULL | `1` | Shop_IdentityDb.sys.columns (iam.SecurityPolicies.RefreshTokenDays, VERIFIED_RUNTIME) |
| 14 | `IsActive` | UpdateUserStatusRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_IdentityDb.sys.columns (iam.SecurityPolicies.IsActive, VERIFIED_RUNTIME) |
| 15 | `CreatedAtUtc` | IamUserItemDto.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.SecurityPolicies.CreatedAtUtc, VERIFIED_RUNTIME) |
| 16 | `UpdatedAtUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.SecurityPolicies.UpdatedAtUtc, VERIFIED_RUNTIME) |
| 17 | `RowVer` | Dynamic / SP-mapped | `byte[]` | `ROWVERSION (BINARY(8))` | - | - | - | NO | - | - | - | - | - | ROWVERSION/CONCURRENCY_TOKEN | NO | Concurrency Token do SQL Server tự động sinh (Optimistic Concurrency Control). | NOT NULL | `0x00000000000007D1` | Shop_IdentityDb.sys.columns (iam.SecurityPolicies.RowVer, VERIFIED_RUNTIME) |

## TBL-IDENTITY-USERBRANCHES — `iam.UserBranches`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `UserBranches` |
| Entity Name / Owner Service | `UserBranche` / `IdentityService` |
| Business Description | Ánh xạ danh sách mã chi nhánh (br_scope) người dùng được phép quản lý. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `BranchCode, OrganizationId, UserId` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `5` |
| DDL / Migration Source Paths | `SQL/Table/02_Iam_Authorization_Upgrade.sql:L146` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (6 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `UserId` | UserSessionDto.UserId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | iam.Users.UserId | - | IX | - | NO | Khóa ngoại tham chiếu tới iam.Users.UserId. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserBranches.UserId, VERIFIED_RUNTIME) |
| 2 | `OrganizationId` | LoginRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserBranches.OrganizationId, VERIFIED_RUNTIME) |
| 3 | `BranchCode` | Dynamic / SP-mapped | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng UserBranches. | NOT NULL; PK | `USE-001` | Shop_IdentityDb.sys.columns (iam.UserBranches.BranchCode, VERIFIED_RUNTIME) |
| 4 | `BranchName` | Dynamic / SP-mapped | `string?` | `NVARCHAR(200)` | 200 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ BranchName của thực thể UserBranches. | Optional | `Mẫu UserBranches` | Shop_IdentityDb.sys.columns (iam.UserBranches.BranchName, VERIFIED_RUNTIME) |
| 5 | `IsActive` | UpdateUserStatusRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_IdentityDb.sys.columns (iam.UserBranches.IsActive, VERIFIED_RUNTIME) |
| 6 | `AssignedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ AssignedAtUtc của thực thể UserBranches. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.UserBranches.AssignedAtUtc, VERIFIED_RUNTIME) |

## TBL-IDENTITY-USERDATASCOPES — `iam.UserDataScopes`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `UserDataScopes` |
| Entity Name / Owner Service | `UserDataScope` / `IdentityService` |
| Business Description | Ghi đè phạm vi dữ liệu theo cặp (User, Module). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `UserDataScopeId` · FKs: 2 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | UpdatedAtUtc, UpdatedBy · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `0` |
| DDL / Migration Source Paths | `SQL/Table/02_Iam_Authorization_Upgrade.sql:L115` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (8 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `UserDataScopeId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng UserDataScopes. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserDataScopes.UserDataScopeId, VERIFIED_RUNTIME) |
| 2 | `UserId` | UserSessionDto.UserId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | iam.Users.UserId | UQ | IX | - | NO | Khóa ngoại tham chiếu tới iam.Users.UserId. | NOT NULL; UNIQUE | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserDataScopes.UserId, VERIFIED_RUNTIME) |
| 3 | `ModuleCode` | RoleDataScopeItemDto.ModuleCode | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ ModuleCode của thực thể UserDataScopes. | NOT NULL; UNIQUE | `USE-001` | Shop_IdentityDb.sys.columns (iam.UserDataScopes.ModuleCode, VERIFIED_RUNTIME) |
| 4 | `ScopeCode` | RoleDataScopeItemDto.ScopeCode | `string` | `VARCHAR(30)` | 30 | - | - | NO | - | - | iam.DataScopes.ScopeCode | - | - | - | NO | Khóa ngoại tham chiếu tới iam.DataScopes.ScopeCode. | NOT NULL | `USE-001` | Shop_IdentityDb.sys.columns (iam.UserDataScopes.ScopeCode, VERIFIED_RUNTIME) |
| 5 | `CustomFilterJson` | Dynamic / SP-mapped | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Dữ liệu bán cấu trúc định dạng JSON (CustomFilterJson). | Optional | `{"sample":true}` | Shop_IdentityDb.sys.columns (iam.UserDataScopes.CustomFilterJson, VERIFIED_RUNTIME) |
| 6 | `IsActive` | UpdateUserStatusRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_IdentityDb.sys.columns (iam.UserDataScopes.IsActive, VERIFIED_RUNTIME) |
| 7 | `UpdatedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.UserDataScopes.UpdatedAtUtc, VERIFIED_RUNTIME) |
| 8 | `UpdatedBy` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserDataScopes.UpdatedBy, VERIFIED_RUNTIME) |

## TBL-IDENTITY-USERMFAMETHODS — `iam.UserMfaMethods`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `UserMfaMethods` |
| Entity Name / Owner Service | `UserMfaMethod` / `IdentityService` |
| Business Description | Lưu khóa bí mật TOTP Base32 và trạng thái kích hoạt xác thực 2 lớp (MFA) của từng tài khoản. |
| Data Classification / Aggregate Root | Security Data (Restricted) / **No** |
| Primary Key / FKs / Indexes | `MfaMethodId` · FKs: 1 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc, UpdatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **Yes** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `0` |
| DDL / Migration Source Paths | `SQL/Table/08_V6_Iam_Security_Hardening.sql:L45` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · SecretBase32 lưu plaintext VARCHAR, chưa mã hóa Field-Level. |

### Chi tiết Toàn bộ Cột (8 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `MfaMethodId` | MfaRecordDto.MfaMethodId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng UserMfaMethods. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserMfaMethods.MfaMethodId, VERIFIED_RUNTIME) |
| 2 | `UserId` | UserSessionDto.UserId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | iam.Users.UserId | UQ | IX | - | NO | Khóa ngoại tham chiếu tới iam.Users.UserId. | NOT NULL; UNIQUE | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserMfaMethods.UserId, VERIFIED_RUNTIME) |
| 3 | `MethodType` | MfaRecordDto.MethodType | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('TOTP') | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ MethodType của thực thể UserMfaMethods. | NOT NULL; UNIQUE | `sample_value` | Shop_IdentityDb.sys.columns (iam.UserMfaMethods.MethodType, VERIFIED_RUNTIME) |
| 4 | `SecretBase32` | MfaRecordDto.SecretBase32 | `string` | `VARCHAR(256)` | 256 | - | - | NO | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ SecretBase32 của thực thể UserMfaMethods. | NOT NULL | `<REDACTED_TOTP_BASE32>` | Shop_IdentityDb.sys.columns (iam.UserMfaMethods.SecretBase32, VERIFIED_RUNTIME) |
| 5 | `IsEnabled` | MfaRecordDto.IsEnabled | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsEnabled của thực thể UserMfaMethods. | NOT NULL | `1 (true)` | Shop_IdentityDb.sys.columns (iam.UserMfaMethods.IsEnabled, VERIFIED_RUNTIME) |
| 6 | `VerifiedAtUtc` | MfaRecordDto.VerifiedAtUtc | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ VerifiedAtUtc của thực thể UserMfaMethods. | Optional | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.UserMfaMethods.VerifiedAtUtc, VERIFIED_RUNTIME) |
| 7 | `CreatedAtUtc` | IamUserItemDto.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.UserMfaMethods.CreatedAtUtc, VERIFIED_RUNTIME) |
| 8 | `UpdatedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.UserMfaMethods.UpdatedAtUtc, VERIFIED_RUNTIME) |

## TBL-IDENTITY-USERPERMISSIONS — `iam.UserPermissions`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `UserPermissions` |
| Entity Name / Owner Service | `UserPermission` / `IdentityService` |
| Business Description | Bảng ghi đè quyền trực tiếp ở cấp người dùng (Explicit ALLOW/DENY; DENY luôn ưu tiên cao hơn ALLOW). |
| Data Classification / Aggregate Root | Security Data / **No** |
| Primary Key / FKs / Indexes | `UserPermissionId` · FKs: 2 · UQs: 1 · CHECKs: 1 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `0` |
| DDL / Migration Source Paths | `SQL/Table/02_Iam_Authorization_Upgrade.sql:L66` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (9 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `UserPermissionId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng UserPermissions. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserPermissions.UserPermissionId, VERIFIED_RUNTIME) |
| 2 | `UserId` | UserSessionDto.UserId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | iam.Users.UserId | UQ | IX | - | NO | Khóa ngoại tham chiếu tới iam.Users.UserId. | NOT NULL; UNIQUE | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserPermissions.UserId, VERIFIED_RUNTIME) |
| 3 | `PermissionId` | PermissionCatalogDto.PermissionId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | iam.Permissions.PermissionId | UQ | IX | - | NO | Khóa ngoại tham chiếu tới iam.Permissions.PermissionId. | NOT NULL; UNIQUE | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserPermissions.PermissionId, VERIFIED_RUNTIME) |
| 4 | `Effect` | SetUserPermissionOverrideRequest.Effect | `string` | `VARCHAR(10)` | 10 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Effect của thực thể UserPermissions. | NOT NULL; CHECK ([Effect]='DENY' OR [Effect]='ALLOW') | `sample_value` | Shop_IdentityDb.sys.columns (iam.UserPermissions.Effect, VERIFIED_RUNTIME) |
| 5 | `ExpiresAtUtc` | AuthResponse.ExpiresAtUtc | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ExpiresAtUtc của thực thể UserPermissions. | Optional | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.UserPermissions.ExpiresAtUtc, VERIFIED_RUNTIME) |
| 6 | `Reason` | SetUserPermissionOverrideRequest.Reason | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Reason của thực thể UserPermissions. | Optional | `sample_value` | Shop_IdentityDb.sys.columns (iam.UserPermissions.Reason, VERIFIED_RUNTIME) |
| 7 | `AssignedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ AssignedAtUtc của thực thể UserPermissions. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.UserPermissions.AssignedAtUtc, VERIFIED_RUNTIME) |
| 8 | `AssignedBy` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AssignedBy của thực thể UserPermissions. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserPermissions.AssignedBy, VERIFIED_RUNTIME) |
| 9 | `IsActive` | UpdateUserStatusRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_IdentityDb.sys.columns (iam.UserPermissions.IsActive, VERIFIED_RUNTIME) |

## TBL-IDENTITY-USERRECOVERYCODES — `iam.UserRecoveryCodes`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `UserRecoveryCodes` |
| Entity Name / Owner Service | `UserRecoveryCode` / `IdentityService` |
| Business Description | Lưu mã khôi phục MFA dùng 1 lần (dạng SHA-256 hash). |
| Data Classification / Aggregate Root | Security Data (Restricted) / **No** |
| Primary Key / FKs / Indexes | `RecoveryCodeId` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **Yes** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `0` |
| DDL / Migration Source Paths | `SQL/Table/08_V6_Iam_Security_Hardening.sql:L61` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (5 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `RecoveryCodeId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng UserRecoveryCodes. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserRecoveryCodes.RecoveryCodeId, VERIFIED_RUNTIME) |
| 2 | `UserId` | UserSessionDto.UserId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | iam.Users.UserId | - | IX | - | NO | Khóa ngoại tham chiếu tới iam.Users.UserId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserRecoveryCodes.UserId, VERIFIED_RUNTIME) |
| 3 | `CodeHash` | Dynamic / SP-mapped | `string` | `VARCHAR(128)` | 128 | - | - | NO | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ CodeHash của thực thể UserRecoveryCodes. | NOT NULL | `e3b0c44298fc1c149afbf4c8996fb924...` | Shop_IdentityDb.sys.columns (iam.UserRecoveryCodes.CodeHash, VERIFIED_RUNTIME) |
| 4 | `UsedAtUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ UsedAtUtc của thực thể UserRecoveryCodes. | Optional | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.UserRecoveryCodes.UsedAtUtc, VERIFIED_RUNTIME) |
| 5 | `CreatedAtUtc` | IamUserItemDto.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.UserRecoveryCodes.CreatedAtUtc, VERIFIED_RUNTIME) |

## TBL-IDENTITY-USERROLES — `iam.UserRoles`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `UserRoles` |
| Entity Name / Owner Service | `UserRole` / `IdentityService` |
| Business Description | Bảng gán vai trò cho người dùng. |
| Data Classification / Aggregate Root | Security Data / **No** |
| Primary Key / FKs / Indexes | `UserRoleId` · FKs: 2 · UQs: 0 · CHECKs: 1 · Indexes: 4 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAtUtc, UpdatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `12` |
| DDL / Migration Source Paths | `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L367`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L381`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L387`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L393`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L399` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (17 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `UserRoleId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng UserRoles. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserRoles.UserRoleId, VERIFIED_RUNTIME) |
| 2 | `UserId` | UserSessionDto.UserId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | iam.Users.UserId | - | IX | - | NO | Khóa ngoại tham chiếu tới iam.Users.UserId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserRoles.UserId, VERIFIED_RUNTIME) |
| 3 | `RoleId` | IamRoleItemDto.RoleId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | iam.Roles.RoleId | - | IX | - | NO | Khóa ngoại tham chiếu tới iam.Roles.RoleId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserRoles.RoleId, VERIFIED_RUNTIME) |
| 4 | `AssignedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ AssignedAtUtc của thực thể UserRoles. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.UserRoles.AssignedAtUtc, VERIFIED_RUNTIME) |
| 5 | `AssignedBy` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AssignedBy của thực thể UserRoles. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserRoles.AssignedBy, VERIFIED_RUNTIME) |
| 6 | `IsActive` | UpdateUserStatusRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | IX | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_IdentityDb.sys.columns (iam.UserRoles.IsActive, VERIFIED_RUNTIME) |
| 7 | `TenantRef` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (TenantRef, không có Foreign Key vật lý). | Optional | `sample_value` | Shop_IdentityDb.sys.columns (iam.UserRoles.TenantRef, VERIFIED_RUNTIME) |
| 8 | `ScopeType` | Dynamic / SP-mapped | `string` | `VARCHAR(30)` | 30 | - | - | NO | ('GLOBAL') | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ ScopeType của thực thể UserRoles. | NOT NULL; CHECK ([ScopeType]='WAREHOUSE' OR [ScopeType]='SHOP' OR [ScopeType]='TENANT' OR [ScopeType]='GLOBAL') | `sample_value` | Shop_IdentityDb.sys.columns (iam.UserRoles.ScopeType, VERIFIED_RUNTIME) |
| 9 | `ScopeRef` | Dynamic / SP-mapped | `string` | `VARCHAR(100)` | 100 | - | - | NO | ('*') | - | - | - | IX | - | NO | Mã tham chiếu logic xuyên Microservice (ScopeRef, không có Foreign Key vật lý). | NOT NULL | `sample_value` | Shop_IdentityDb.sys.columns (iam.UserRoles.ScopeRef, VERIFIED_RUNTIME) |
| 10 | `GrantedByUserId` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ GrantedByUserId của thực thể UserRoles. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserRoles.GrantedByUserId, VERIFIED_RUNTIME) |
| 11 | `GrantedAtUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ GrantedAtUtc của thực thể UserRoles. | Optional | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.UserRoles.GrantedAtUtc, VERIFIED_RUNTIME) |
| 12 | `ExpiredAtUtc` | UserSessionDto.ExpiredAtUtc | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ExpiredAtUtc của thực thể UserRoles. | Optional | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.UserRoles.ExpiredAtUtc, VERIFIED_RUNTIME) |
| 13 | `RevokedAtUtc` | UserSessionDto.RevokedAtUtc | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RevokedAtUtc của thực thể UserRoles. | Optional | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.UserRoles.RevokedAtUtc, VERIFIED_RUNTIME) |
| 14 | `RevokedByUserId` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RevokedByUserId của thực thể UserRoles. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserRoles.RevokedByUserId, VERIFIED_RUNTIME) |
| 15 | `RevokeReason` | Dynamic / SP-mapped | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RevokeReason của thực thể UserRoles. | Optional | `sample_value` | Shop_IdentityDb.sys.columns (iam.UserRoles.RevokeReason, VERIFIED_RUNTIME) |
| 16 | `CreatedAtUtc` | IamUserItemDto.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.UserRoles.CreatedAtUtc, VERIFIED_RUNTIME) |
| 17 | `UpdatedAtUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.UserRoles.UpdatedAtUtc, VERIFIED_RUNTIME) |

## TBL-IDENTITY-USERROLESCOPES — `iam.UserRoleScopes`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `UserRoleScopes` |
| Entity Name / Owner Service | `UserRoleScope` / `IdentityService` |
| Business Description | Bảng gán vai trò gắn kèm phạm vi mục tiêu (Branch/Warehouse) nhằm chống leo thang quyền chéo phạm vi (T05). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `UserRoleScopeId` · FKs: 2 · UQs: 1 · CHECKs: 0 · Indexes: 3 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `6` |
| DDL / Migration Source Paths | `SQL/Table/08_V6_Iam_Security_Hardening.sql:L27` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (9 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `UserRoleScopeId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng UserRoleScopes. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserRoleScopes.UserRoleScopeId, VERIFIED_RUNTIME) |
| 2 | `UserId` | UserSessionDto.UserId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | iam.Users.UserId | UQ | IX | - | NO | Khóa ngoại tham chiếu tới iam.Users.UserId. | NOT NULL; UNIQUE | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserRoleScopes.UserId, VERIFIED_RUNTIME) |
| 3 | `RoleId` | IamRoleItemDto.RoleId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | iam.Roles.RoleId | UQ | IX | - | NO | Khóa ngoại tham chiếu tới iam.Roles.RoleId. | NOT NULL; UNIQUE | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserRoleScopes.RoleId, VERIFIED_RUNTIME) |
| 4 | `OrganizationId` | LoginRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | UQ | IX | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL; UNIQUE | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserRoleScopes.OrganizationId, VERIFIED_RUNTIME) |
| 5 | `ModuleCode` | RoleDataScopeItemDto.ModuleCode | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ ModuleCode của thực thể UserRoleScopes. | NOT NULL; UNIQUE | `USE-001` | Shop_IdentityDb.sys.columns (iam.UserRoleScopes.ModuleCode, VERIFIED_RUNTIME) |
| 6 | `ScopeType` | Dynamic / SP-mapped | `string` | `VARCHAR(30)` | 30 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ ScopeType của thực thể UserRoleScopes. | NOT NULL; UNIQUE | `sample_value` | Shop_IdentityDb.sys.columns (iam.UserRoleScopes.ScopeType, VERIFIED_RUNTIME) |
| 7 | `TargetCode` | Dynamic / SP-mapped | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ TargetCode của thực thể UserRoleScopes. | NOT NULL; UNIQUE | `USE-001` | Shop_IdentityDb.sys.columns (iam.UserRoleScopes.TargetCode, VERIFIED_RUNTIME) |
| 8 | `IsActive` | UpdateUserStatusRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | IX | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_IdentityDb.sys.columns (iam.UserRoleScopes.IsActive, VERIFIED_RUNTIME) |
| 9 | `AssignedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ AssignedAtUtc của thực thể UserRoleScopes. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.UserRoleScopes.AssignedAtUtc, VERIFIED_RUNTIME) |

## TBL-IDENTITY-USERS — `iam.Users`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `Users` |
| Entity Name / Owner Service | `User` / `IdentityService` |
| Business Description | Lưu thông tin tài khoản người dùng (STAFF và CUSTOMER), mật khẩu PBKDF2, trạng thái khóa, PermissionVersion và liên kết cửa hàng/hệ sinh thái. |
| Data Classification / Aggregate Root | Security & Master Data (PII) / **Yes** |
| Primary Key / FKs / Indexes | `UserId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 3 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAtUtc, CreatedBy, UpdatedAtUtc, UpdatedBy · Optimistic Lock (ROWVERSION) |
| Contains Sensitive Data / Retention | **Yes** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `19` |
| DDL / Migration Source Paths | `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L103`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L114`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L120`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L131`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L137` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (27 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `UserId` | UserSessionDto.UserId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng Users. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.Users.UserId, VERIFIED_RUNTIME) |
| 2 | `Username` | LoginRequest.Username | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Username của thực thể Users. | NOT NULL | `Mẫu Users` | Shop_IdentityDb.sys.columns (iam.Users.Username, VERIFIED_RUNTIME) |
| 3 | `NormalizedUsername` | Dynamic / SP-mapped | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ NormalizedUsername của thực thể Users. | NOT NULL | `Mẫu Users` | Shop_IdentityDb.sys.columns (iam.Users.NormalizedUsername, VERIFIED_RUNTIME) |
| 4 | `PasswordHash` | UserRecord.PasswordHash | `string` | `VARCHAR(500)` | 500 | - | - | NO | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ PasswordHash của thực thể Users. | NOT NULL | `PBKDF2$<base64_salt>$<base64_hash>` | Shop_IdentityDb.sys.columns (iam.Users.PasswordHash, VERIFIED_RUNTIME) |
| 5 | `PasswordSalt` | Dynamic / SP-mapped | `string` | `VARCHAR(500)` | 500 | - | - | NO | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ PasswordSalt của thực thể Users. | NOT NULL | `sample_value` | Shop_IdentityDb.sys.columns (iam.Users.PasswordSalt, VERIFIED_RUNTIME) |
| 6 | `DisplayName` | UserSummaryDto.DisplayName | `string` | `NVARCHAR(255)` | 255 | - | - | NO | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ DisplayName của thực thể Users. | NOT NULL | `Mẫu Users` | Shop_IdentityDb.sys.columns (iam.Users.DisplayName, VERIFIED_RUNTIME) |
| 7 | `Email` | UserSummaryDto.Email | `string?` | `VARCHAR(255)` | 255 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ Email của thực thể Users. | Optional | `user.sample@example.local` | Shop_IdentityDb.sys.columns (iam.Users.Email, VERIFIED_RUNTIME) |
| 8 | `NormalizedEmail` | Dynamic / SP-mapped | `string?` | `VARCHAR(255)` | 255 | - | - | YES | - | - | - | - | IX | - | YES | Thuộc tính nghiệp vụ NormalizedEmail của thực thể Users. | Optional | `user.sample@example.local` | Shop_IdentityDb.sys.columns (iam.Users.NormalizedEmail, VERIFIED_RUNTIME) |
| 9 | `PhoneNumber` | IamUserItemDto.PhoneNumber | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ PhoneNumber của thực thể Users. | Optional | `0900-000-001` | Shop_IdentityDb.sys.columns (iam.Users.PhoneNumber, VERIFIED_RUNTIME) |
| 10 | `IsActive` | UpdateUserStatusRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_IdentityDb.sys.columns (iam.Users.IsActive, VERIFIED_RUNTIME) |
| 11 | `IsLocked` | UpdateUserStatusRequest.IsLocked | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsLocked của thực thể Users. | NOT NULL | `0 (false)` | Shop_IdentityDb.sys.columns (iam.Users.IsLocked, VERIFIED_RUNTIME) |
| 12 | `LockedUntilUtc` | UserRecord.LockedUntilUtc | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LockedUntilUtc của thực thể Users. | Optional | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.Users.LockedUntilUtc, VERIFIED_RUNTIME) |
| 13 | `FailedLoginCount` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ FailedLoginCount của thực thể Users. | NOT NULL | `1` | Shop_IdentityDb.sys.columns (iam.Users.FailedLoginCount, VERIFIED_RUNTIME) |
| 14 | `LastLoginAtUtc` | IamUserItemDto.LastLoginAtUtc | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LastLoginAtUtc của thực thể Users. | Optional | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.Users.LastLoginAtUtc, VERIFIED_RUNTIME) |
| 15 | `PasswordChangedAtUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ PasswordChangedAtUtc của thực thể Users. | Optional | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.Users.PasswordChangedAtUtc, VERIFIED_RUNTIME) |
| 16 | `MustChangePassword` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | - | - | YES | Thuộc tính nghiệp vụ MustChangePassword của thực thể Users. | NOT NULL | `0 (false)` | Shop_IdentityDb.sys.columns (iam.Users.MustChangePassword, VERIFIED_RUNTIME) |
| 17 | `CreatedAtUtc` | IamUserItemDto.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.Users.CreatedAtUtc, VERIFIED_RUNTIME) |
| 18 | `CreatedBy` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.Users.CreatedBy, VERIFIED_RUNTIME) |
| 19 | `UpdatedAtUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.Users.UpdatedAtUtc, VERIFIED_RUNTIME) |
| 20 | `UpdatedBy` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.Users.UpdatedBy, VERIFIED_RUNTIME) |
| 21 | `RowVer` | Dynamic / SP-mapped | `byte[]` | `ROWVERSION (BINARY(8))` | - | - | - | NO | - | - | - | - | - | ROWVERSION/CONCURRENCY_TOKEN | NO | Concurrency Token do SQL Server tự động sinh (Optimistic Concurrency Control). | NOT NULL | `0x00000000000007D1` | Shop_IdentityDb.sys.columns (iam.Users.RowVer, VERIFIED_RUNTIME) |
| 22 | `PasswordAlgo` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ PasswordAlgo của thực thể Users. | Optional | `sample_value` | Shop_IdentityDb.sys.columns (iam.Users.PasswordAlgo, VERIFIED_RUNTIME) |
| 23 | `PasswordHashVersion` | Dynamic / SP-mapped | `int?` | `INT` | - | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ PasswordHashVersion của thực thể Users. | Optional | `PBKDF2$<base64_salt>$<base64_hash>` | Shop_IdentityDb.sys.columns (iam.Users.PasswordHashVersion, VERIFIED_RUNTIME) |
| 24 | `OrganizationId` | LoginRequest.OrganizationId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.Users.OrganizationId, VERIFIED_RUNTIME) |
| 25 | `AccountType` | UserSummaryDto.AccountType | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('STAFF') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AccountType của thực thể Users. | NOT NULL | `sample_value` | Shop_IdentityDb.sys.columns (iam.Users.AccountType, VERIFIED_RUNTIME) |
| 26 | `PermissionVersion` | IamUserItemDto.PermissionVersion | `int` | `INT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PermissionVersion của thực thể Users. | NOT NULL | `1` | Shop_IdentityDb.sys.columns (iam.Users.PermissionVersion, VERIFIED_RUNTIME) |
| 27 | `EcosystemId` | UserSummaryDto.EcosystemId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Mã hệ sinh thái liên chuỗi (tham chiếu logic tới Shop_IdentityDb.iam.Ecosystems). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.Users.EcosystemId, VERIFIED_RUNTIME) |

## TBL-IDENTITY-USERSESSIONS — `iam.UserSessions`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `UserSessions` |
| Entity Name / Owner Service | `UserSession` / `IdentityService` |
| Business Description | Quản lý phiên đăng nhập theo thiết bị/IP hỗ trợ thu hồi phiên tức thời (Session Revocation). |
| Data Classification / Aggregate Root | Security / Session Data / **No** |
| Primary Key / FKs / Indexes | `SessionId` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **Yes** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `35` |
| DDL / Migration Source Paths | `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L473`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L494`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L503`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L509`, `SQL/ERM/OLD_version/IAM_Enterprise_Database_Refactored_V2.sql:L518` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (13 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `SessionId` | UserSessionDto.SessionId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng UserSessions. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserSessions.SessionId, VERIFIED_RUNTIME) |
| 2 | `UserId` | UserSessionDto.UserId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | iam.Users.UserId | - | IX | - | NO | Khóa ngoại tham chiếu tới iam.Users.UserId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserSessions.UserId, VERIFIED_RUNTIME) |
| 3 | `LoginAtUtc` | UserSessionDto.LoginAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LoginAtUtc của thực thể UserSessions. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.UserSessions.LoginAtUtc, VERIFIED_RUNTIME) |
| 4 | `LogoutAtUtc` | UserSessionDto.LogoutAtUtc | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LogoutAtUtc của thực thể UserSessions. | Optional | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.UserSessions.LogoutAtUtc, VERIFIED_RUNTIME) |
| 5 | `ExpiredAtUtc` | UserSessionDto.ExpiredAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ ExpiredAtUtc của thực thể UserSessions. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.UserSessions.ExpiredAtUtc, VERIFIED_RUNTIME) |
| 6 | `IsRevoked` | UserSessionDto.IsRevoked | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ IsRevoked của thực thể UserSessions. | NOT NULL | `0 (false)` | Shop_IdentityDb.sys.columns (iam.UserSessions.IsRevoked, VERIFIED_RUNTIME) |
| 7 | `RevokedAtUtc` | UserSessionDto.RevokedAtUtc | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RevokedAtUtc của thực thể UserSessions. | Optional | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.UserSessions.RevokedAtUtc, VERIFIED_RUNTIME) |
| 8 | `RevokedReason` | UserSessionDto.RevokedReason | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RevokedReason của thực thể UserSessions. | Optional | `sample_value` | Shop_IdentityDb.sys.columns (iam.UserSessions.RevokedReason, VERIFIED_RUNTIME) |
| 9 | `IpAddress` | UserSessionDto.IpAddress | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ IpAddress của thực thể UserSessions. | Optional | `127.0.0.1` | Shop_IdentityDb.sys.columns (iam.UserSessions.IpAddress, VERIFIED_RUNTIME) |
| 10 | `UserAgent` | UserSessionDto.UserAgent | `string?` | `NVARCHAR(1000)` | 1000 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ UserAgent của thực thể UserSessions. | Optional | `sample_value` | Shop_IdentityDb.sys.columns (iam.UserSessions.UserAgent, VERIFIED_RUNTIME) |
| 11 | `DeviceName` | Dynamic / SP-mapped | `string?` | `NVARCHAR(255)` | 255 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DeviceName của thực thể UserSessions. | Optional | `Mẫu UserSessions` | Shop_IdentityDb.sys.columns (iam.UserSessions.DeviceName, VERIFIED_RUNTIME) |
| 12 | `RefreshTokenHash` | Dynamic / SP-mapped | `string?` | `VARCHAR(1000)` | 1000 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ RefreshTokenHash của thực thể UserSessions. | Optional | `e3b0c44298fc1c149afbf4c8996fb924...` | Shop_IdentityDb.sys.columns (iam.UserSessions.RefreshTokenHash, VERIFIED_RUNTIME) |
| 13 | `CreatedAtUtc` | IamUserItemDto.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.UserSessions.CreatedAtUtc, VERIFIED_RUNTIME) |

## TBL-IDENTITY-USERTENANTS — `iam.UserTenants`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `UserTenants` |
| Entity Name / Owner Service | `UserTenant` / `IdentityService` |
| Business Description | Ánh xạ người dùng với tổ chức/tenant được phép truy cập. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `OrganizationId, UserId` · FKs: 2 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `19` |
| DDL / Migration Source Paths | `SQL/Table/02_Iam_Authorization_Upgrade.sql:L132` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (5 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `UserId` | UserSessionDto.UserId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | iam.Users.UserId | - | IX | - | NO | Khóa ngoại tham chiếu tới iam.Users.UserId. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserTenants.UserId, VERIFIED_RUNTIME) |
| 2 | `OrganizationId` | LoginRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | iam.Organizations.OrganizationId | - | IX | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserTenants.OrganizationId, VERIFIED_RUNTIME) |
| 3 | `IsDefault` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsDefault của thực thể UserTenants. | NOT NULL | `0 (false)` | Shop_IdentityDb.sys.columns (iam.UserTenants.IsDefault, VERIFIED_RUNTIME) |
| 4 | `IsActive` | UpdateUserStatusRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_IdentityDb.sys.columns (iam.UserTenants.IsActive, VERIFIED_RUNTIME) |
| 5 | `AssignedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ AssignedAtUtc của thực thể UserTenants. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.UserTenants.AssignedAtUtc, VERIFIED_RUNTIME) |

## TBL-IDENTITY-USERWAREHOUSES — `iam.UserWarehouses`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `iam` / `UserWarehouses` |
| Entity Name / Owner Service | `UserWarehouse` / `IdentityService` |
| Business Description | Ánh xạ danh sách mã kho hàng (wh_scope) người dùng được phép thao tác. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `OrganizationId, UserId, WarehouseRef` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `6` |
| DDL / Migration Source Paths | `SQL/Table/02_Iam_Authorization_Upgrade.sql:L161` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (5 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `UserId` | UserSessionDto.UserId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | iam.Users.UserId | - | IX | - | NO | Khóa ngoại tham chiếu tới iam.Users.UserId. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserWarehouses.UserId, VERIFIED_RUNTIME) |
| 2 | `OrganizationId` | LoginRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (iam.UserWarehouses.OrganizationId, VERIFIED_RUNTIME) |
| 3 | `WarehouseRef` | Dynamic / SP-mapped | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng UserWarehouses. | NOT NULL; PK | `sample_value` | Shop_IdentityDb.sys.columns (iam.UserWarehouses.WarehouseRef, VERIFIED_RUNTIME) |
| 4 | `IsActive` | UpdateUserStatusRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_IdentityDb.sys.columns (iam.UserWarehouses.IsActive, VERIFIED_RUNTIME) |
| 5 | `AssignedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ AssignedAtUtc của thực thể UserWarehouses. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (iam.UserWarehouses.AssignedAtUtc, VERIFIED_RUNTIME) |

## TBL-IDENTITY-OUTBOXMESSAGES — `msg.OutboxMessages`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_IdentityDb` / `msg` / `OutboxMessages` |
| Entity Name / Owner Service | `OutboxMessage` / `IdentityService` |
| Business Description | Bảng dữ liệu nghiệp vụ msg.OutboxMessages thuộc IdentityService (Shop_IdentityDb). |
| Data Classification / Aggregate Root | Integration Data (Outbox) / **No** |
| Primary Key / FKs / Indexes | `OutboxId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `0` |
| DDL / Migration Source Paths | `SQL/Table/02_Iam_Authorization_Upgrade.sql:L199` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (8 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `OutboxId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng OutboxMessages. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_IdentityDb.sys.columns (msg.OutboxMessages.OutboxId, VERIFIED_RUNTIME) |
| 2 | `EventType` | Dynamic / SP-mapped | `string` | `VARCHAR(150)` | 150 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ EventType của thực thể OutboxMessages. | NOT NULL | `sample_value` | Shop_IdentityDb.sys.columns (msg.OutboxMessages.EventType, VERIFIED_RUNTIME) |
| 3 | `AggregateId` | Dynamic / SP-mapped | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AggregateId của thực thể OutboxMessages. | NOT NULL | `sample_value` | Shop_IdentityDb.sys.columns (msg.OutboxMessages.AggregateId, VERIFIED_RUNTIME) |
| 4 | `PayloadJson` | Dynamic / SP-mapped | `string` | `NVARCHAR(MAX)` | MAX | - | - | NO | - | - | - | - | - | - | NO | Dữ liệu bán cấu trúc định dạng JSON (PayloadJson). | NOT NULL | `{"sample":true}` | Shop_IdentityDb.sys.columns (msg.OutboxMessages.PayloadJson, VERIFIED_RUNTIME) |
| 5 | `Status` | Dynamic / SP-mapped | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('Pending') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Status của thực thể OutboxMessages. | NOT NULL | `ACTIVE` | Shop_IdentityDb.sys.columns (msg.OutboxMessages.Status, VERIFIED_RUNTIME) |
| 6 | `RetryCount` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RetryCount của thực thể OutboxMessages. | NOT NULL | `1` | Shop_IdentityDb.sys.columns (msg.OutboxMessages.RetryCount, VERIFIED_RUNTIME) |
| 7 | `CreatedAtUtc` | IamUserItemDto.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (msg.OutboxMessages.CreatedAtUtc, VERIFIED_RUNTIME) |
| 8 | `ProcessedAtUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ProcessedAtUtc của thực thể OutboxMessages. | Optional | `2026-11-28T08:00:00Z` | Shop_IdentityDb.sys.columns (msg.OutboxMessages.ProcessedAtUtc, VERIFIED_RUNTIME) |
