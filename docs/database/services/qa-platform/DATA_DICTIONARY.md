# ERP.QA (Api + Worker) — 13. Data Dictionary Đầy đủ (`Shop_QaDb`)

> Bao phủ **100%** đối tượng phát hiện: **15 bảng** và **160 cột** (`VERIFIED_MIGRATION`).

## TBL-QA-PLATFORM-DISCOVERYSNAPSHOTS — `qac.DiscoverySnapshots`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_QaDb` / `qac` / `DiscoverySnapshots` |
| Entity Name / Owner Service | `DiscoverySnapshot` / `ERP.QA (Api + Worker)` |
| Business Description | Bảng dữ liệu nghiệp vụ qac.DiscoverySnapshots thuộc ERP.QA (Api + Worker) (Shop_QaDb). |
| Data Classification / Aggregate Root | Historical / Audit Data / **No** |
| Primary Key / FKs / Indexes | `SnapshotId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `-` |
| DDL / Migration Source Paths | `QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql:L33` |
| Verification Status / Known Issues | `VERIFIED_MIGRATION` · None verified |

### Chi tiết Toàn bộ Cột (9 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `SnapshotId` | DiscoverySnapshot.SnapshotId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | NEWID() | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng DiscoverySnapshots. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_QaDb.sys.columns (qac.DiscoverySnapshots.SnapshotId, VERIFIED_MIGRATION) |
| 2 | `CommitHash` | DiscoverySnapshot.CommitHash | `string?` | `VARCHAR(64)` | 64 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CommitHash của thực thể DiscoverySnapshots. | Optional | `e3b0c44298fc1c149afbf4c8996fb924...` | Shop_QaDb.sys.columns (qac.DiscoverySnapshots.CommitHash, VERIFIED_MIGRATION) |
| 3 | `ServiceCount` | DiscoverySnapshot.ServiceCount | `int` | `INT` | - | - | - | NO | 0 | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ServiceCount của thực thể DiscoverySnapshots. | NOT NULL | `1` | Shop_QaDb.sys.columns (qac.DiscoverySnapshots.ServiceCount, VERIFIED_MIGRATION) |
| 4 | `EndpointCount` | DiscoverySnapshot.EndpointCount | `int` | `INT` | - | - | - | NO | 0 | - | - | - | - | - | NO | Thuộc tính nghiệp vụ EndpointCount của thực thể DiscoverySnapshots. | NOT NULL | `1` | Shop_QaDb.sys.columns (qac.DiscoverySnapshots.EndpointCount, VERIFIED_MIGRATION) |
| 5 | `DatabaseCount` | DiscoverySnapshot.DatabaseCount | `int` | `INT` | - | - | - | NO | 0 | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DatabaseCount của thực thể DiscoverySnapshots. | NOT NULL | `1` | Shop_QaDb.sys.columns (qac.DiscoverySnapshots.DatabaseCount, VERIFIED_MIGRATION) |
| 6 | `StoredProcCount` | DiscoverySnapshot.StoredProcCount | `int` | `INT` | - | - | - | NO | 0 | - | - | - | - | - | NO | Thuộc tính nghiệp vụ StoredProcCount của thực thể DiscoverySnapshots. | NOT NULL | `1` | Shop_QaDb.sys.columns (qac.DiscoverySnapshots.StoredProcCount, VERIFIED_MIGRATION) |
| 7 | `FrontendRoutes` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | 0 | - | - | - | - | - | NO | Thuộc tính nghiệp vụ FrontendRoutes của thực thể DiscoverySnapshots. | NOT NULL | `1` | Shop_QaDb.sys.columns (qac.DiscoverySnapshots.FrontendRoutes, VERIFIED_MIGRATION) |
| 8 | `DiffSummaryJson` | Dynamic / SP-mapped | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Dữ liệu bán cấu trúc định dạng JSON (DiffSummaryJson). | Optional | `{"sample":true}` | Shop_QaDb.sys.columns (qac.DiscoverySnapshots.DiffSummaryJson, VERIFIED_MIGRATION) |
| 9 | `DiscoveredAtUtc` | DiscoverySnapshot.DiscoveredAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | SYSUTCDATETIME() | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ DiscoveredAtUtc của thực thể DiscoverySnapshots. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_QaDb.sys.columns (qac.DiscoverySnapshots.DiscoveredAtUtc, VERIFIED_MIGRATION) |

## TBL-QA-PLATFORM-SERVICECATALOG — `qac.ServiceCatalog`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_QaDb` / `qac` / `ServiceCatalog` |
| Entity Name / Owner Service | `ServiceCatalog` / `ERP.QA (Api + Worker)` |
| Business Description | Bảng dữ liệu nghiệp vụ qac.ServiceCatalog thuộc ERP.QA (Api + Worker) (Shop_QaDb). |
| Data Classification / Aggregate Root | Reference Data / **No** |
| Primary Key / FKs / Indexes | `ComponentId` · FKs: 0 · UQs: 1 · CHECKs: 0 · Indexes: 3 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `-` |
| DDL / Migration Source Paths | `QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql:L49` |
| Verification Status / Known Issues | `VERIFIED_MIGRATION` · None verified |

### Chi tiết Toàn bộ Cột (9 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `ComponentId` | CatalogComponent.ComponentId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | NEWID() | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng ServiceCatalog. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_QaDb.sys.columns (qac.ServiceCatalog.ComponentId, VERIFIED_MIGRATION) |
| 2 | `ComponentCode` | CoverageGapItem.ComponentCode | `string` | `VARCHAR(80)` | 80 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ ComponentCode của thực thể ServiceCatalog. | NOT NULL; UNIQUE | `SER-001` | Shop_QaDb.sys.columns (qac.ServiceCatalog.ComponentCode, VERIFIED_MIGRATION) |
| 3 | `ComponentType` | CoverageGapItem.ComponentType | `string` | `VARCHAR(40)` | 40 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ ComponentType của thực thể ServiceCatalog. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qac.ServiceCatalog.ComponentType, VERIFIED_MIGRATION) |
| 4 | `ServiceName` | CoverageGapItem.ServiceName | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ ServiceName của thực thể ServiceCatalog. | NOT NULL | `Mẫu ServiceCatalog` | Shop_QaDb.sys.columns (qac.ServiceCatalog.ServiceName, VERIFIED_MIGRATION) |
| 5 | `SourcePath` | CatalogComponent.SourcePath | `string` | `NVARCHAR(400)` | 400 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SourcePath của thực thể ServiceCatalog. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qac.ServiceCatalog.SourcePath, VERIFIED_MIGRATION) |
| 6 | `RiskLevel` | CoverageGapItem.RiskLevel | `string` | `VARCHAR(20)` | 20 | - | - | NO | 'MEDIUM' | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RiskLevel của thực thể ServiceCatalog. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qac.ServiceCatalog.RiskLevel, VERIFIED_MIGRATION) |
| 7 | `VersionTag` | CatalogComponent.VersionTag | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ VersionTag của thực thể ServiceCatalog. | Optional | `sample_value` | Shop_QaDb.sys.columns (qac.ServiceCatalog.VersionTag, VERIFIED_MIGRATION) |
| 8 | `LastDiscoveredAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | SYSUTCDATETIME() | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ LastDiscoveredAt của thực thể ServiceCatalog. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_QaDb.sys.columns (qac.ServiceCatalog.LastDiscoveredAt, VERIFIED_MIGRATION) |
| 9 | `IsActive` | CatalogComponent.IsActive | `bool` | `BIT` | - | - | - | NO | 1 | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_QaDb.sys.columns (qac.ServiceCatalog.IsActive, VERIFIED_MIGRATION) |

## TBL-QA-PLATFORM-REQUIREMENTS — `qat.Requirements`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_QaDb` / `qat` / `Requirements` |
| Entity Name / Owner Service | `Requirement` / `ERP.QA (Api + Worker)` |
| Business Description | Bảng dữ liệu nghiệp vụ qat.Requirements thuộc ERP.QA (Api + Worker) (Shop_QaDb). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `RequirementId` · FKs: 0 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Optimistic Lock (ROWVERSION) |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `-` |
| DDL / Migration Source Paths | `QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql:L67` |
| Verification Status / Known Issues | `VERIFIED_MIGRATION` · None verified |

### Chi tiết Toàn bộ Cột (10 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `RequirementId` | RequirementItem.RequirementId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | NEWID() | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng Requirements. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_QaDb.sys.columns (qat.Requirements.RequirementId, VERIFIED_MIGRATION) |
| 2 | `ReqCode` | RequirementItem.ReqCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ ReqCode của thực thể Requirements. | NOT NULL; UNIQUE | `REQ-001` | Shop_QaDb.sys.columns (qat.Requirements.ReqCode, VERIFIED_MIGRATION) |
| 3 | `Title` | RequirementItem.Title | `string` | `NVARCHAR(250)` | 250 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Title của thực thể Requirements. | NOT NULL | `Mẫu Requirements` | Shop_QaDb.sys.columns (qat.Requirements.Title, VERIFIED_MIGRATION) |
| 4 | `ModuleName` | RequirementItem.ModuleName | `string` | `VARCHAR(80)` | 80 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ModuleName của thực thể Requirements. | NOT NULL | `Mẫu Requirements` | Shop_QaDb.sys.columns (qat.Requirements.ModuleName, VERIFIED_MIGRATION) |
| 5 | `Priority` | RequirementItem.Priority | `string` | `VARCHAR(10)` | 10 | - | - | NO | 'P1' | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Priority của thực thể Requirements. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qat.Requirements.Priority, VERIFIED_MIGRATION) |
| 6 | `RiskLevel` | CoverageGapItem.RiskLevel | `string` | `VARCHAR(20)` | 20 | - | - | NO | 'HIGH' | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RiskLevel của thực thể Requirements. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qat.Requirements.RiskLevel, VERIFIED_MIGRATION) |
| 7 | `CoverageStatus` | RequirementItem.CoverageStatus | `string` | `VARCHAR(30)` | 30 | - | - | NO | 'NOT_COVERED' | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CoverageStatus của thực thể Requirements. | NOT NULL | `ACTIVE` | Shop_QaDb.sys.columns (qat.Requirements.CoverageStatus, VERIFIED_MIGRATION) |
| 8 | `AcceptanceCriteria` | RequirementItem.AcceptanceCriteria | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AcceptanceCriteria của thực thể Requirements. | Optional | `sample_value` | Shop_QaDb.sys.columns (qat.Requirements.AcceptanceCriteria, VERIFIED_MIGRATION) |
| 9 | `CreatedAtUtc` | RequirementItem.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | SYSUTCDATETIME() | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_QaDb.sys.columns (qat.Requirements.CreatedAtUtc, VERIFIED_MIGRATION) |
| 10 | `RowVer` | Dynamic / SP-mapped | `byte[]` | `ROWVERSION (BINARY(8))` | - | - | - | NO | - | - | - | - | - | ROWVERSION/CONCURRENCY_TOKEN | NO | Concurrency Token do SQL Server tự động sinh (Optimistic Concurrency Control). | NOT NULL | `0x00000000000007D1` | Shop_QaDb.sys.columns (qat.Requirements.RowVer, VERIFIED_MIGRATION) |

## TBL-QA-PLATFORM-ENVIRONMENTS — `qat.Environments`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_QaDb` / `qat` / `Environments` |
| Entity Name / Owner Service | `Environment` / `ERP.QA (Api + Worker)` |
| Business Description | Bảng dữ liệu nghiệp vụ qat.Environments thuộc ERP.QA (Api + Worker) (Shop_QaDb). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `EnvironmentId` · FKs: 0 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | UpdatedAtUtc · Optimistic Lock (ROWVERSION) |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `-` |
| DDL / Migration Source Paths | `QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql:L84` |
| Verification Status / Known Issues | `VERIFIED_MIGRATION` · None verified |

### Chi tiết Toàn bộ Cột (14 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `EnvironmentId` | QaEnvironment.EnvironmentId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | NEWID() | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng Environments. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_QaDb.sys.columns (qat.Environments.EnvironmentId, VERIFIED_MIGRATION) |
| 2 | `EnvCode` | QaEnvironment.EnvCode | `string` | `VARCHAR(40)` | 40 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ EnvCode của thực thể Environments. | NOT NULL; UNIQUE | `ENV-001` | Shop_QaDb.sys.columns (qat.Environments.EnvCode, VERIFIED_MIGRATION) |
| 3 | `EnvName` | QaEnvironment.EnvName | `string` | `NVARCHAR(120)` | 120 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ EnvName của thực thể Environments. | NOT NULL | `Mẫu Environments` | Shop_QaDb.sys.columns (qat.Environments.EnvName, VERIFIED_MIGRATION) |
| 4 | `EnvTier` | QaEnvironment.EnvTier | `string` | `VARCHAR(30)` | 30 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ EnvTier của thực thể Environments. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qat.Environments.EnvTier, VERIFIED_MIGRATION) |
| 5 | `BaseUrl` | QaEnvironment.BaseUrl | `string` | `VARCHAR(300)` | 300 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ BaseUrl của thực thể Environments. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qat.Environments.BaseUrl, VERIFIED_MIGRATION) |
| 6 | `DatabaseHostRef` | QaEnvironment.DatabaseHostRef | `string?` | `VARCHAR(150)` | 150 | - | - | YES | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (DatabaseHostRef, không có Foreign Key vật lý). | Optional | `sample_value` | Shop_QaDb.sys.columns (qat.Environments.DatabaseHostRef, VERIFIED_MIGRATION) |
| 7 | `DatabaseNameRef` | QaEnvironment.DatabaseNameRef | `string?` | `VARCHAR(150)` | 150 | - | - | YES | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (DatabaseNameRef, không có Foreign Key vật lý). | Optional | `Mẫu Environments` | Shop_QaDb.sys.columns (qat.Environments.DatabaseNameRef, VERIFIED_MIGRATION) |
| 8 | `TargetFingerprint` | QaEnvironment.TargetFingerprint | `string` | `VARCHAR(128)` | 128 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TargetFingerprint của thực thể Environments. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qat.Environments.TargetFingerprint, VERIFIED_MIGRATION) |
| 9 | `AllowedTestTypes` | QaEnvironment.AllowedTestTypes | `string` | `VARCHAR(400)` | 400 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AllowedTestTypes của thực thể Environments. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qat.Environments.AllowedTestTypes, VERIFIED_MIGRATION) |
| 10 | `IsVerified` | QaEnvironment.IsVerified | `bool` | `BIT` | - | - | - | NO | 0 | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsVerified của thực thể Environments. | NOT NULL | `0 (false)` | Shop_QaDb.sys.columns (qat.Environments.IsVerified, VERIFIED_MIGRATION) |
| 11 | `IsProductionLike` | QaEnvironment.IsProductionLike | `bool` | `BIT` | - | - | - | NO | 0 | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsProductionLike của thực thể Environments. | NOT NULL | `0 (false)` | Shop_QaDb.sys.columns (qat.Environments.IsProductionLike, VERIFIED_MIGRATION) |
| 12 | `MaxConcurrentRuns` | QaEnvironment.MaxConcurrentRuns | `int` | `INT` | - | - | - | NO | 2 | - | - | - | - | - | NO | Thuộc tính nghiệp vụ MaxConcurrentRuns của thực thể Environments. | NOT NULL | `1` | Shop_QaDb.sys.columns (qat.Environments.MaxConcurrentRuns, VERIFIED_MIGRATION) |
| 13 | `UpdatedAtUtc` | LiveExecutionState.UpdatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | SYSUTCDATETIME() | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_QaDb.sys.columns (qat.Environments.UpdatedAtUtc, VERIFIED_MIGRATION) |
| 14 | `RowVer` | Dynamic / SP-mapped | `byte[]` | `ROWVERSION (BINARY(8))` | - | - | - | NO | - | - | - | - | - | ROWVERSION/CONCURRENCY_TOKEN | NO | Concurrency Token do SQL Server tự động sinh (Optimistic Concurrency Control). | NOT NULL | `0x00000000000007D1` | Shop_QaDb.sys.columns (qat.Environments.RowVer, VERIFIED_MIGRATION) |

## TBL-QA-PLATFORM-TESTCASES — `qat.TestCases`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_QaDb` / `qat` / `TestCases` |
| Entity Name / Owner Service | `TestCase` / `ERP.QA (Api + Worker)` |
| Business Description | Bảng dữ liệu nghiệp vụ qat.TestCases thuộc ERP.QA (Api + Worker) (Shop_QaDb). |
| Data Classification / Aggregate Root | Transaction Data / **Yes** |
| Primary Key / FKs / Indexes | `TestCaseId` · FKs: 0 · UQs: 1 · CHECKs: 0 · Indexes: 3 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc, UpdatedAtUtc · Optimistic Lock (ROWVERSION) |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `-` |
| DDL / Migration Source Paths | `QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql:L105` |
| Verification Status / Known Issues | `VERIFIED_MIGRATION` · None verified |

### Chi tiết Toàn bộ Cột (17 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `TestCaseId` | LiveExecutionLogEntry.TestCaseId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | NEWID() | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng TestCases. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_QaDb.sys.columns (qat.TestCases.TestCaseId, VERIFIED_MIGRATION) |
| 2 | `CaseCode` | TestCaseItem.CaseCode | `string` | `VARCHAR(60)` | 60 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ CaseCode của thực thể TestCases. | NOT NULL; UNIQUE | `TES-001` | Shop_QaDb.sys.columns (qat.TestCases.CaseCode, VERIFIED_MIGRATION) |
| 3 | `Title` | RequirementItem.Title | `string` | `NVARCHAR(260)` | 260 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Title của thực thể TestCases. | NOT NULL | `Mẫu TestCases` | Shop_QaDb.sys.columns (qat.TestCases.Title, VERIFIED_MIGRATION) |
| 4 | `ModuleName` | RequirementItem.ModuleName | `string` | `VARCHAR(80)` | 80 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ ModuleName của thực thể TestCases. | NOT NULL | `Mẫu TestCases` | Shop_QaDb.sys.columns (qat.TestCases.ModuleName, VERIFIED_MIGRATION) |
| 5 | `RequirementCode` | TestCaseItem.RequirementCode | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RequirementCode của thực thể TestCases. | Optional | `TES-001` | Shop_QaDb.sys.columns (qat.TestCases.RequirementCode, VERIFIED_MIGRATION) |
| 6 | `TestType` | TestCaseItem.TestType | `string` | `VARCHAR(40)` | 40 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ TestType của thực thể TestCases. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qat.TestCases.TestType, VERIFIED_MIGRATION) |
| 7 | `Priority` | RequirementItem.Priority | `string` | `VARCHAR(10)` | 10 | - | - | NO | 'P1' | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Priority của thực thể TestCases. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qat.TestCases.Priority, VERIFIED_MIGRATION) |
| 8 | `RiskLevel` | CoverageGapItem.RiskLevel | `string` | `VARCHAR(20)` | 20 | - | - | NO | 'HIGH' | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RiskLevel của thực thể TestCases. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qat.TestCases.RiskLevel, VERIFIED_MIGRATION) |
| 9 | `AdapterKey` | TestCaseItem.AdapterKey | `string` | `VARCHAR(60)` | 60 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AdapterKey của thực thể TestCases. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qat.TestCases.AdapterKey, VERIFIED_MIGRATION) |
| 10 | `AdapterConfigJson` | Dynamic / SP-mapped | `string` | `NVARCHAR(MAX)` | MAX | - | - | NO | N'{}' | - | - | - | - | - | NO | Dữ liệu bán cấu trúc định dạng JSON (AdapterConfigJson). | NOT NULL | `{"sample":true}` | Shop_QaDb.sys.columns (qat.TestCases.AdapterConfigJson, VERIFIED_MIGRATION) |
| 11 | `ExpectedOutcome` | TestCaseItem.ExpectedOutcome | `string` | `NVARCHAR(1000)` | 1000 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ExpectedOutcome của thực thể TestCases. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qat.TestCases.ExpectedOutcome, VERIFIED_MIGRATION) |
| 12 | `Status` | WorkerRegistration.Status | `string` | `VARCHAR(20)` | 20 | - | - | NO | 'APPROVED' | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ Status của thực thể TestCases. | NOT NULL | `ACTIVE` | Shop_QaDb.sys.columns (qat.TestCases.Status, VERIFIED_MIGRATION) |
| 13 | `CurrentVersion` | TestCaseItem.CurrentVersion | `int` | `INT` | - | - | - | NO | 1 | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CurrentVersion của thực thể TestCases. | NOT NULL | `1` | Shop_QaDb.sys.columns (qat.TestCases.CurrentVersion, VERIFIED_MIGRATION) |
| 14 | `Author` | TestCaseItem.Author | `string` | `VARCHAR(100)` | 100 | - | - | NO | 'qa-architect' | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Author của thực thể TestCases. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qat.TestCases.Author, VERIFIED_MIGRATION) |
| 15 | `CreatedAtUtc` | RequirementItem.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | SYSUTCDATETIME() | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_QaDb.sys.columns (qat.TestCases.CreatedAtUtc, VERIFIED_MIGRATION) |
| 16 | `UpdatedAtUtc` | LiveExecutionState.UpdatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | SYSUTCDATETIME() | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_QaDb.sys.columns (qat.TestCases.UpdatedAtUtc, VERIFIED_MIGRATION) |
| 17 | `RowVer` | Dynamic / SP-mapped | `byte[]` | `ROWVERSION (BINARY(8))` | - | - | - | NO | - | - | - | - | - | ROWVERSION/CONCURRENCY_TOKEN | NO | Concurrency Token do SQL Server tự động sinh (Optimistic Concurrency Control). | NOT NULL | `0x00000000000007D1` | Shop_QaDb.sys.columns (qat.TestCases.RowVer, VERIFIED_MIGRATION) |

## TBL-QA-PLATFORM-TESTCASEVERSIONS — `qat.TestCaseVersions`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_QaDb` / `qat` / `TestCaseVersions` |
| Entity Name / Owner Service | `TestCaseVersion` / `ERP.QA (Api + Worker)` |
| Business Description | Bảng dữ liệu nghiệp vụ qat.TestCaseVersions thuộc ERP.QA (Api + Worker) (Shop_QaDb). |
| Data Classification / Aggregate Root | Historical / Audit Data / **No** |
| Primary Key / FKs / Indexes | `VersionId` · FKs: 1 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedBy, CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `-` |
| DDL / Migration Source Paths | `QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql:L130` |
| Verification Status / Known Issues | `VERIFIED_MIGRATION` · None verified |

### Chi tiết Toàn bộ Cột (6 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `VersionId` | TestCaseVersionRecord.VersionId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | NEWID() | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng TestCaseVersions. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_QaDb.sys.columns (qat.TestCaseVersions.VersionId, VERIFIED_MIGRATION) |
| 2 | `TestCaseId` | LiveExecutionLogEntry.TestCaseId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | qat.TestCases.TestCaseId | UQ | IX | - | NO | Khóa ngoại tham chiếu tới qat.TestCases.TestCaseId. | NOT NULL; UNIQUE | `70000000-0000-0000-0000-000000000001` | Shop_QaDb.sys.columns (qat.TestCaseVersions.TestCaseId, VERIFIED_MIGRATION) |
| 3 | `VersionNo` | TestCaseVersionRecord.VersionNo | `int` | `INT` | - | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ VersionNo của thực thể TestCaseVersions. | NOT NULL; UNIQUE | `1` | Shop_QaDb.sys.columns (qat.TestCaseVersions.VersionNo, VERIFIED_MIGRATION) |
| 4 | `SnapshotJson` | TestCaseVersionRecord.SnapshotJson | `string` | `NVARCHAR(MAX)` | MAX | - | - | NO | - | - | - | - | - | - | NO | Dữ liệu bán cấu trúc định dạng JSON (SnapshotJson). | NOT NULL | `{"sample":true}` | Shop_QaDb.sys.columns (qat.TestCaseVersions.SnapshotJson, VERIFIED_MIGRATION) |
| 5 | `CreatedBy` | TestCaseVersionRecord.CreatedBy | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qat.TestCaseVersions.CreatedBy, VERIFIED_MIGRATION) |
| 6 | `CreatedAtUtc` | RequirementItem.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | SYSUTCDATETIME() | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_QaDb.sys.columns (qat.TestCaseVersions.CreatedAtUtc, VERIFIED_MIGRATION) |

## TBL-QA-PLATFORM-TESTSUITES — `qat.TestSuites`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_QaDb` / `qat` / `TestSuites` |
| Entity Name / Owner Service | `TestSuite` / `ERP.QA (Api + Worker)` |
| Business Description | Bảng dữ liệu nghiệp vụ qat.TestSuites thuộc ERP.QA (Api + Worker) (Shop_QaDb). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `SuiteId` · FKs: 0 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `-` |
| DDL / Migration Source Paths | `QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql:L144` |
| Verification Status / Known Issues | `VERIFIED_MIGRATION` · None verified |

### Chi tiết Toàn bộ Cột (7 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `SuiteId` | TestSuiteItem.SuiteId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | NEWID() | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng TestSuites. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_QaDb.sys.columns (qat.TestSuites.SuiteId, VERIFIED_MIGRATION) |
| 2 | `SuiteCode` | TestSuiteItem.SuiteCode | `string` | `VARCHAR(60)` | 60 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ SuiteCode của thực thể TestSuites. | NOT NULL; UNIQUE | `TES-001` | Shop_QaDb.sys.columns (qat.TestSuites.SuiteCode, VERIFIED_MIGRATION) |
| 3 | `SuiteName` | TestSuiteItem.SuiteName | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SuiteName của thực thể TestSuites. | NOT NULL | `Mẫu TestSuites` | Shop_QaDb.sys.columns (qat.TestSuites.SuiteName, VERIFIED_MIGRATION) |
| 4 | `SuiteType` | TestSuiteItem.SuiteType | `string` | `VARCHAR(40)` | 40 | - | - | NO | 'REGRESSION' | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SuiteType của thực thể TestSuites. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qat.TestSuites.SuiteType, VERIFIED_MIGRATION) |
| 5 | `RequiredEnvTier` | TestSuiteItem.RequiredEnvTier | `string` | `VARCHAR(30)` | 30 | - | - | NO | 'QA' | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RequiredEnvTier của thực thể TestSuites. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qat.TestSuites.RequiredEnvTier, VERIFIED_MIGRATION) |
| 6 | `IsParallel` | TestSuiteItem.IsParallel | `bool` | `BIT` | - | - | - | NO | 0 | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsParallel của thực thể TestSuites. | NOT NULL | `0 (false)` | Shop_QaDb.sys.columns (qat.TestSuites.IsParallel, VERIFIED_MIGRATION) |
| 7 | `CreatedAtUtc` | RequirementItem.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | SYSUTCDATETIME() | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_QaDb.sys.columns (qat.TestSuites.CreatedAtUtc, VERIFIED_MIGRATION) |

## TBL-QA-PLATFORM-TESTSUITECASES — `qat.TestSuiteCases`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_QaDb` / `qat` / `TestSuiteCases` |
| Entity Name / Owner Service | `TestSuiteCase` / `ERP.QA (Api + Worker)` |
| Business Description | Bảng dữ liệu nghiệp vụ qat.TestSuiteCases thuộc ERP.QA (Api + Worker) (Shop_QaDb). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `SuiteId, TestCaseId` · FKs: 2 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `-` |
| DDL / Migration Source Paths | `QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql:L158` |
| Verification Status / Known Issues | `VERIFIED_MIGRATION` · None verified |

### Chi tiết Toàn bộ Cột (3 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `SuiteId` | TestSuiteItem.SuiteId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | qat.TestSuites.SuiteId | - | IX | - | NO | Khóa ngoại tham chiếu tới qat.TestSuites.SuiteId. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_QaDb.sys.columns (qat.TestSuiteCases.SuiteId, VERIFIED_MIGRATION) |
| 2 | `TestCaseId` | LiveExecutionLogEntry.TestCaseId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | qat.TestCases.TestCaseId | - | IX | - | NO | Khóa ngoại tham chiếu tới qat.TestCases.TestCaseId. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_QaDb.sys.columns (qat.TestSuiteCases.TestCaseId, VERIFIED_MIGRATION) |
| 3 | `SortOrder` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | 1 | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SortOrder của thực thể TestSuiteCases. | NOT NULL | `1` | Shop_QaDb.sys.columns (qat.TestSuiteCases.SortOrder, VERIFIED_MIGRATION) |

## TBL-QA-PLATFORM-TESTRUNS — `qae.TestRuns`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_QaDb` / `qae` / `TestRuns` |
| Entity Name / Owner Service | `TestRun` / `ERP.QA (Api + Worker)` |
| Business Description | Bảng dữ liệu nghiệp vụ qae.TestRuns thuộc ERP.QA (Api + Worker) (Shop_QaDb). |
| Data Classification / Aggregate Root | Transaction Data / **Yes** |
| Primary Key / FKs / Indexes | `TestRunId` · FKs: 2 · UQs: 1 · CHECKs: 0 · Indexes: 3 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Optimistic Lock (ROWVERSION) |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `-` |
| DDL / Migration Source Paths | `QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql:L170` |
| Verification Status / Known Issues | `VERIFIED_MIGRATION` · None verified |

### Chi tiết Toàn bộ Cột (19 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `TestRunId` | LiveExecutionLogEntry.TestRunId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | NEWID() | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng TestRuns. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_QaDb.sys.columns (qae.TestRuns.TestRunId, VERIFIED_MIGRATION) |
| 2 | `RunCode` | TestRunRecord.RunCode | `string` | `VARCHAR(60)` | 60 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ RunCode của thực thể TestRuns. | NOT NULL; UNIQUE | `TES-001` | Shop_QaDb.sys.columns (qae.TestRuns.RunCode, VERIFIED_MIGRATION) |
| 3 | `SuiteId` | TestSuiteItem.SuiteId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | qat.TestSuites.SuiteId | - | - | - | NO | Khóa ngoại tham chiếu tới qat.TestSuites.SuiteId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_QaDb.sys.columns (qae.TestRuns.SuiteId, VERIFIED_MIGRATION) |
| 4 | `EnvironmentId` | QaEnvironment.EnvironmentId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | qat.Environments.EnvironmentId | - | - | - | NO | Khóa ngoại tham chiếu tới qat.Environments.EnvironmentId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_QaDb.sys.columns (qae.TestRuns.EnvironmentId, VERIFIED_MIGRATION) |
| 5 | `State` | TestRunRecord.State | `string` | `VARCHAR(30)` | 30 | - | - | NO | 'CREATED' | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ State của thực thể TestRuns. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qae.TestRuns.State, VERIFIED_MIGRATION) |
| 6 | `CommitHash` | DiscoverySnapshot.CommitHash | `string?` | `VARCHAR(64)` | 64 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CommitHash của thực thể TestRuns. | Optional | `e3b0c44298fc1c149afbf4c8996fb924...` | Shop_QaDb.sys.columns (qae.TestRuns.CommitHash, VERIFIED_MIGRATION) |
| 7 | `CorrelationId` | NormalizedTestResult.CorrelationId | `string` | `VARCHAR(80)` | 80 | - | - | NO | - | - | - | - | - | - | NO | Mã tương quan truy vết phân tán xuyên Microservices (X-Correlation-Id). | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qae.TestRuns.CorrelationId, VERIFIED_MIGRATION) |
| 8 | `TriggeredBy` | TestRunRecord.TriggeredBy | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TriggeredBy của thực thể TestRuns. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qae.TestRuns.TriggeredBy, VERIFIED_MIGRATION) |
| 9 | `TotalCases` | TestRunRecord.TotalCases | `int` | `INT` | - | - | - | NO | 0 | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TotalCases của thực thể TestRuns. | NOT NULL | `1` | Shop_QaDb.sys.columns (qae.TestRuns.TotalCases, VERIFIED_MIGRATION) |
| 10 | `PassedCount` | TestRunRecord.PassedCount | `int` | `INT` | - | - | - | NO | 0 | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PassedCount của thực thể TestRuns. | NOT NULL | `1` | Shop_QaDb.sys.columns (qae.TestRuns.PassedCount, VERIFIED_MIGRATION) |
| 11 | `FailedCount` | TestRunRecord.FailedCount | `int` | `INT` | - | - | - | NO | 0 | - | - | - | - | - | NO | Thuộc tính nghiệp vụ FailedCount của thực thể TestRuns. | NOT NULL | `1` | Shop_QaDb.sys.columns (qae.TestRuns.FailedCount, VERIFIED_MIGRATION) |
| 12 | `BlockedCount` | TestRunRecord.BlockedCount | `int` | `INT` | - | - | - | NO | 0 | - | - | - | - | - | NO | Thuộc tính nghiệp vụ BlockedCount của thực thể TestRuns. | NOT NULL | `1` | Shop_QaDb.sys.columns (qae.TestRuns.BlockedCount, VERIFIED_MIGRATION) |
| 13 | `SkippedCount` | TestRunRecord.SkippedCount | `int` | `INT` | - | - | - | NO | 0 | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SkippedCount của thực thể TestRuns. | NOT NULL | `1` | Shop_QaDb.sys.columns (qae.TestRuns.SkippedCount, VERIFIED_MIGRATION) |
| 14 | `ErrorCount` | TestRunRecord.ErrorCount | `int` | `INT` | - | - | - | NO | 0 | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ErrorCount của thực thể TestRuns. | NOT NULL | `1` | Shop_QaDb.sys.columns (qae.TestRuns.ErrorCount, VERIFIED_MIGRATION) |
| 15 | `DurationMs` | NormalizedTestResult.DurationMs | `long` | `BIGINT` | - | - | - | NO | 0 | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DurationMs của thực thể TestRuns. | NOT NULL | `1` | Shop_QaDb.sys.columns (qae.TestRuns.DurationMs, VERIFIED_MIGRATION) |
| 16 | `StartedAtUtc` | WorkerRegistration.StartedAtUtc | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ StartedAtUtc của thực thể TestRuns. | Optional | `2026-11-28T08:00:00Z` | Shop_QaDb.sys.columns (qae.TestRuns.StartedAtUtc, VERIFIED_MIGRATION) |
| 17 | `FinishedAtUtc` | TestRunRecord.FinishedAtUtc | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ FinishedAtUtc của thực thể TestRuns. | Optional | `2026-11-28T08:00:00Z` | Shop_QaDb.sys.columns (qae.TestRuns.FinishedAtUtc, VERIFIED_MIGRATION) |
| 18 | `CreatedAtUtc` | RequirementItem.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | SYSUTCDATETIME() | - | - | - | IX | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_QaDb.sys.columns (qae.TestRuns.CreatedAtUtc, VERIFIED_MIGRATION) |
| 19 | `RowVer` | Dynamic / SP-mapped | `byte[]` | `ROWVERSION (BINARY(8))` | - | - | - | NO | - | - | - | - | - | ROWVERSION/CONCURRENCY_TOKEN | NO | Concurrency Token do SQL Server tự động sinh (Optimistic Concurrency Control). | NOT NULL | `0x00000000000007D1` | Shop_QaDb.sys.columns (qae.TestRuns.RowVer, VERIFIED_MIGRATION) |

## TBL-QA-PLATFORM-EXECUTIONJOBS — `qae.ExecutionJobs`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_QaDb` / `qae` / `ExecutionJobs` |
| Entity Name / Owner Service | `ExecutionJob` / `ERP.QA (Api + Worker)` |
| Business Description | Bảng dữ liệu nghiệp vụ qae.ExecutionJobs thuộc ERP.QA (Api + Worker) (Shop_QaDb). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `JobId` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `-` |
| DDL / Migration Source Paths | `QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql:L197` |
| Verification Status / Known Issues | `VERIFIED_MIGRATION` · None verified |

### Chi tiết Toàn bộ Cột (9 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `JobId` | ExecutionJobItem.JobId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | NEWID() | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng ExecutionJobs. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_QaDb.sys.columns (qae.ExecutionJobs.JobId, VERIFIED_MIGRATION) |
| 2 | `TestRunId` | LiveExecutionLogEntry.TestRunId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | qae.TestRuns.TestRunId | - | - | - | NO | Khóa ngoại tham chiếu tới qae.TestRuns.TestRunId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_QaDb.sys.columns (qae.ExecutionJobs.TestRunId, VERIFIED_MIGRATION) |
| 3 | `Priority` | RequirementItem.Priority | `int` | `INT` | - | - | - | NO | 10 | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ Priority của thực thể ExecutionJobs. | NOT NULL | `1` | Shop_QaDb.sys.columns (qae.ExecutionJobs.Priority, VERIFIED_MIGRATION) |
| 4 | `Status` | WorkerRegistration.Status | `string` | `VARCHAR(20)` | 20 | - | - | NO | 'QUEUED' | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ Status của thực thể ExecutionJobs. | NOT NULL | `ACTIVE` | Shop_QaDb.sys.columns (qae.ExecutionJobs.Status, VERIFIED_MIGRATION) |
| 5 | `AttemptNo` | TestRunRecord.AttemptNo | `int` | `INT` | - | - | - | NO | 1 | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AttemptNo của thực thể ExecutionJobs. | NOT NULL | `1` | Shop_QaDb.sys.columns (qae.ExecutionJobs.AttemptNo, VERIFIED_MIGRATION) |
| 6 | `MaxRetries` | ExecutionJobItem.MaxRetries | `int` | `INT` | - | - | - | NO | 1 | - | - | - | - | - | NO | Thuộc tính nghiệp vụ MaxRetries của thực thể ExecutionJobs. | NOT NULL | `1` | Shop_QaDb.sys.columns (qae.ExecutionJobs.MaxRetries, VERIFIED_MIGRATION) |
| 7 | `WorkerId` | WorkerRegistration.WorkerId | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ WorkerId của thực thể ExecutionJobs. | Optional | `sample_value` | Shop_QaDb.sys.columns (qae.ExecutionJobs.WorkerId, VERIFIED_MIGRATION) |
| 8 | `LeaseExpiresAtUtc` | ExecutionJobItem.LeaseExpiresAtUtc | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LeaseExpiresAtUtc của thực thể ExecutionJobs. | Optional | `2026-11-28T08:00:00Z` | Shop_QaDb.sys.columns (qae.ExecutionJobs.LeaseExpiresAtUtc, VERIFIED_MIGRATION) |
| 9 | `CreatedAtUtc` | RequirementItem.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | SYSUTCDATETIME() | - | - | - | IX | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_QaDb.sys.columns (qae.ExecutionJobs.CreatedAtUtc, VERIFIED_MIGRATION) |

## TBL-QA-PLATFORM-TESTRESULTS — `qae.TestResults`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_QaDb` / `qae` / `TestResults` |
| Entity Name / Owner Service | `TestResult` / `ERP.QA (Api + Worker)` |
| Business Description | Bảng dữ liệu nghiệp vụ qae.TestResults thuộc ERP.QA (Api + Worker) (Shop_QaDb). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `ResultId` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | RecordedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `-` |
| DDL / Migration Source Paths | `QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql:L214` |
| Verification Status / Known Issues | `VERIFIED_MIGRATION` · None verified |

### Chi tiết Toàn bộ Cột (12 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `ResultId` | NormalizedTestResult.ResultId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | NEWID() | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng TestResults. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_QaDb.sys.columns (qae.TestResults.ResultId, VERIFIED_MIGRATION) |
| 2 | `TestRunId` | LiveExecutionLogEntry.TestRunId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | qae.TestRuns.TestRunId | - | IX | - | NO | Khóa ngoại tham chiếu tới qae.TestRuns.TestRunId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_QaDb.sys.columns (qae.TestResults.TestRunId, VERIFIED_MIGRATION) |
| 3 | `TestCaseCode` | NormalizedTestResult.TestCaseCode | `string` | `VARCHAR(120)` | 120 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TestCaseCode của thực thể TestResults. | NOT NULL | `TES-001` | Shop_QaDb.sys.columns (qae.TestResults.TestCaseCode, VERIFIED_MIGRATION) |
| 4 | `AttemptNo` | TestRunRecord.AttemptNo | `int` | `INT` | - | - | - | NO | 1 | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AttemptNo của thực thể TestResults. | NOT NULL | `1` | Shop_QaDb.sys.columns (qae.TestResults.AttemptNo, VERIFIED_MIGRATION) |
| 5 | `Status` | WorkerRegistration.Status | `string` | `VARCHAR(20)` | 20 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ Status của thực thể TestResults. | NOT NULL | `ACTIVE` | Shop_QaDb.sys.columns (qae.TestResults.Status, VERIFIED_MIGRATION) |
| 6 | `FailureCategory` | NormalizedTestResult.FailureCategory | `string?` | `VARCHAR(40)` | 40 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ FailureCategory của thực thể TestResults. | Optional | `sample_value` | Shop_QaDb.sys.columns (qae.TestResults.FailureCategory, VERIFIED_MIGRATION) |
| 7 | `DurationMs` | NormalizedTestResult.DurationMs | `long` | `BIGINT` | - | - | - | NO | 0 | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DurationMs của thực thể TestResults. | NOT NULL | `1` | Shop_QaDb.sys.columns (qae.TestResults.DurationMs, VERIFIED_MIGRATION) |
| 8 | `ExpectedText` | DefectRecord.ExpectedText | `string?` | `NVARCHAR(1000)` | 1000 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ExpectedText của thực thể TestResults. | Optional | `sample_value` | Shop_QaDb.sys.columns (qae.TestResults.ExpectedText, VERIFIED_MIGRATION) |
| 9 | `ActualText` | DefectRecord.ActualText | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ActualText của thực thể TestResults. | Optional | `sample_value` | Shop_QaDb.sys.columns (qae.TestResults.ActualText, VERIFIED_MIGRATION) |
| 10 | `AssertionsJson` | Dynamic / SP-mapped | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Dữ liệu bán cấu trúc định dạng JSON (AssertionsJson). | Optional | `{"sample":true}` | Shop_QaDb.sys.columns (qae.TestResults.AssertionsJson, VERIFIED_MIGRATION) |
| 11 | `IsFlaky` | NormalizedTestResult.IsFlaky | `bool` | `BIT` | - | - | - | NO | 0 | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsFlaky của thực thể TestResults. | NOT NULL | `0 (false)` | Shop_QaDb.sys.columns (qae.TestResults.IsFlaky, VERIFIED_MIGRATION) |
| 12 | `RecordedAtUtc` | NormalizedTestResult.RecordedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | SYSUTCDATETIME() | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ RecordedAtUtc của thực thể TestResults. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_QaDb.sys.columns (qae.TestResults.RecordedAtUtc, VERIFIED_MIGRATION) |

## TBL-QA-PLATFORM-DEFECTS — `qad.Defects`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_QaDb` / `qad` / `Defects` |
| Entity Name / Owner Service | `Defect` / `ERP.QA (Api + Worker)` |
| Business Description | Bảng dữ liệu nghiệp vụ qad.Defects thuộc ERP.QA (Api + Worker) (Shop_QaDb). |
| Data Classification / Aggregate Root | Transaction Data / **Yes** |
| Primary Key / FKs / Indexes | `DefectId` · FKs: 0 · UQs: 1 · CHECKs: 0 · Indexes: 3 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedBy, CreatedAtUtc, UpdatedAtUtc · Optimistic Lock (ROWVERSION) |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `-` |
| DDL / Migration Source Paths | `QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql:L235` |
| Verification Status / Known Issues | `VERIFIED_MIGRATION` · None verified |

### Chi tiết Toàn bộ Cột (18 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `DefectId` | DefectRecord.DefectId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | NEWID() | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng Defects. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_QaDb.sys.columns (qad.Defects.DefectId, VERIFIED_MIGRATION) |
| 2 | `DefectCode` | DefectRecord.DefectCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ DefectCode của thực thể Defects. | NOT NULL; UNIQUE | `DEF-001` | Shop_QaDb.sys.columns (qad.Defects.DefectCode, VERIFIED_MIGRATION) |
| 3 | `Fingerprint` | DefectRecord.Fingerprint | `string` | `VARCHAR(128)` | 128 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Fingerprint của thực thể Defects. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qad.Defects.Fingerprint, VERIFIED_MIGRATION) |
| 4 | `Title` | RequirementItem.Title | `string` | `NVARCHAR(300)` | 300 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Title của thực thể Defects. | NOT NULL | `Mẫu Defects` | Shop_QaDb.sys.columns (qad.Defects.Title, VERIFIED_MIGRATION) |
| 5 | `ModuleName` | RequirementItem.ModuleName | `string` | `VARCHAR(80)` | 80 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ModuleName của thực thể Defects. | NOT NULL | `Mẫu Defects` | Shop_QaDb.sys.columns (qad.Defects.ModuleName, VERIFIED_MIGRATION) |
| 6 | `Severity` | DefectRecord.Severity | `string` | `VARCHAR(20)` | 20 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ Severity của thực thể Defects. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qad.Defects.Severity, VERIFIED_MIGRATION) |
| 7 | `Priority` | RequirementItem.Priority | `string` | `VARCHAR(10)` | 10 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Priority của thực thể Defects. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qad.Defects.Priority, VERIFIED_MIGRATION) |
| 8 | `Status` | WorkerRegistration.Status | `string` | `VARCHAR(30)` | 30 | - | - | NO | 'NEW' | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ Status của thực thể Defects. | NOT NULL | `ACTIVE` | Shop_QaDb.sys.columns (qad.Defects.Status, VERIFIED_MIGRATION) |
| 9 | `Category` | ServiceHealthItem.Category | `string` | `VARCHAR(40)` | 40 | - | - | NO | 'PRODUCT_BUG' | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Category của thực thể Defects. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qad.Defects.Category, VERIFIED_MIGRATION) |
| 10 | `TestRunId` | LiveExecutionLogEntry.TestRunId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TestRunId của thực thể Defects. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_QaDb.sys.columns (qad.Defects.TestRunId, VERIFIED_MIGRATION) |
| 11 | `TestCaseCode` | NormalizedTestResult.TestCaseCode | `string?` | `VARCHAR(120)` | 120 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TestCaseCode của thực thể Defects. | Optional | `DEF-001` | Shop_QaDb.sys.columns (qad.Defects.TestCaseCode, VERIFIED_MIGRATION) |
| 12 | `ExpectedText` | DefectRecord.ExpectedText | `string?` | `NVARCHAR(1000)` | 1000 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ExpectedText của thực thể Defects. | Optional | `sample_value` | Shop_QaDb.sys.columns (qad.Defects.ExpectedText, VERIFIED_MIGRATION) |
| 13 | `ActualText` | DefectRecord.ActualText | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ActualText của thực thể Defects. | Optional | `sample_value` | Shop_QaDb.sys.columns (qad.Defects.ActualText, VERIFIED_MIGRATION) |
| 14 | `RecommendedFix` | DefectRecord.RecommendedFix | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RecommendedFix của thực thể Defects. | Optional | `sample_value` | Shop_QaDb.sys.columns (qad.Defects.RecommendedFix, VERIFIED_MIGRATION) |
| 15 | `CreatedBy` | TestCaseVersionRecord.CreatedBy | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qad.Defects.CreatedBy, VERIFIED_MIGRATION) |
| 16 | `CreatedAtUtc` | RequirementItem.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | SYSUTCDATETIME() | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_QaDb.sys.columns (qad.Defects.CreatedAtUtc, VERIFIED_MIGRATION) |
| 17 | `UpdatedAtUtc` | LiveExecutionState.UpdatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | SYSUTCDATETIME() | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_QaDb.sys.columns (qad.Defects.UpdatedAtUtc, VERIFIED_MIGRATION) |
| 18 | `RowVer` | Dynamic / SP-mapped | `byte[]` | `ROWVERSION (BINARY(8))` | - | - | - | NO | - | - | - | - | - | ROWVERSION/CONCURRENCY_TOKEN | NO | Concurrency Token do SQL Server tự động sinh (Optimistic Concurrency Control). | NOT NULL | `0x00000000000007D1` | Shop_QaDb.sys.columns (qad.Defects.RowVer, VERIFIED_MIGRATION) |

## TBL-QA-PLATFORM-EVIDENCEFILES — `qaf.EvidenceFiles`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_QaDb` / `qaf` / `EvidenceFiles` |
| Entity Name / Owner Service | `EvidenceFile` / `ERP.QA (Api + Worker)` |
| Business Description | Bảng dữ liệu nghiệp vụ qaf.EvidenceFiles thuộc ERP.QA (Api + Worker) (Shop_QaDb). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `EvidenceId` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `-` |
| DDL / Migration Source Paths | `QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql:L262` |
| Verification Status / Known Issues | `VERIFIED_MIGRATION` · None verified |

### Chi tiết Toàn bộ Cột (10 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `EvidenceId` | EvidenceRecord.EvidenceId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | NEWID() | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng EvidenceFiles. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_QaDb.sys.columns (qaf.EvidenceFiles.EvidenceId, VERIFIED_MIGRATION) |
| 2 | `TestRunId` | LiveExecutionLogEntry.TestRunId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | qae.TestRuns.TestRunId | - | - | - | NO | Khóa ngoại tham chiếu tới qae.TestRuns.TestRunId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_QaDb.sys.columns (qaf.EvidenceFiles.TestRunId, VERIFIED_MIGRATION) |
| 3 | `EvidenceType` | EvidenceRecord.EvidenceType | `string` | `VARCHAR(40)` | 40 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ EvidenceType của thực thể EvidenceFiles. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qaf.EvidenceFiles.EvidenceType, VERIFIED_MIGRATION) |
| 4 | `FileName` | EvidenceRecord.FileName | `string` | `NVARCHAR(260)` | 260 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ FileName của thực thể EvidenceFiles. | NOT NULL | `Mẫu EvidenceFiles` | Shop_QaDb.sys.columns (qaf.EvidenceFiles.FileName, VERIFIED_MIGRATION) |
| 5 | `StorageRef` | EvidenceRecord.StorageRef | `string` | `NVARCHAR(500)` | 500 | - | - | NO | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (StorageRef, không có Foreign Key vật lý). | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qaf.EvidenceFiles.StorageRef, VERIFIED_MIGRATION) |
| 6 | `SizeBytes` | EvidenceRecord.SizeBytes | `long` | `BIGINT` | - | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SizeBytes của thực thể EvidenceFiles. | NOT NULL | `1` | Shop_QaDb.sys.columns (qaf.EvidenceFiles.SizeBytes, VERIFIED_MIGRATION) |
| 7 | `Sha256Hash` | EvidenceRecord.Sha256Hash | `string` | `VARCHAR(64)` | 64 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Sha256Hash của thực thể EvidenceFiles. | NOT NULL | `e3b0c44298fc1c149afbf4c8996fb924...` | Shop_QaDb.sys.columns (qaf.EvidenceFiles.Sha256Hash, VERIFIED_MIGRATION) |
| 8 | `IsRedacted` | EvidenceRecord.IsRedacted | `bool` | `BIT` | - | - | - | NO | 1 | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsRedacted của thực thể EvidenceFiles. | NOT NULL | `0 (false)` | Shop_QaDb.sys.columns (qaf.EvidenceFiles.IsRedacted, VERIFIED_MIGRATION) |
| 9 | `RetentionUntilUtc` | EvidenceRecord.RetentionUntilUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RetentionUntilUtc của thực thể EvidenceFiles. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_QaDb.sys.columns (qaf.EvidenceFiles.RetentionUntilUtc, VERIFIED_MIGRATION) |
| 10 | `CreatedAtUtc` | RequirementItem.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | SYSUTCDATETIME() | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_QaDb.sys.columns (qaf.EvidenceFiles.CreatedAtUtc, VERIFIED_MIGRATION) |

## TBL-QA-PLATFORM-QUALITYGATERESULTS — `qag.QualityGateResults`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_QaDb` / `qag` / `QualityGateResults` |
| Entity Name / Owner Service | `QualityGateResult` / `ERP.QA (Api + Worker)` |
| Business Description | Bảng dữ liệu nghiệp vụ qag.QualityGateResults thuộc ERP.QA (Api + Worker) (Shop_QaDb). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `GateResultId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | EvaluatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `-` |
| DDL / Migration Source Paths | `QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql:L280` |
| Verification Status / Known Issues | `VERIFIED_MIGRATION` · None verified |

### Chi tiết Toàn bộ Cột (7 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `GateResultId` | QualityGateEvaluation.GateResultId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | NEWID() | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng QualityGateResults. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_QaDb.sys.columns (qag.QualityGateResults.GateResultId, VERIFIED_MIGRATION) |
| 2 | `PolicyCode` | QualityGateEvaluation.PolicyCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PolicyCode của thực thể QualityGateResults. | NOT NULL | `QUA-001` | Shop_QaDb.sys.columns (qag.QualityGateResults.PolicyCode, VERIFIED_MIGRATION) |
| 3 | `ReleaseTag` | QualityGateEvaluation.ReleaseTag | `string` | `VARCHAR(80)` | 80 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ReleaseTag của thực thể QualityGateResults. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qag.QualityGateResults.ReleaseTag, VERIFIED_MIGRATION) |
| 4 | `Verdict` | QualityGateEvaluation.Verdict | `string` | `VARCHAR(30)` | 30 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Verdict của thực thể QualityGateResults. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qag.QualityGateResults.Verdict, VERIFIED_MIGRATION) |
| 5 | `EvaluatedBy` | QualityGateEvaluation.EvaluatedBy | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ EvaluatedBy của thực thể QualityGateResults. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (qag.QualityGateResults.EvaluatedBy, VERIFIED_MIGRATION) |
| 6 | `SummaryJson` | Dynamic / SP-mapped | `string` | `NVARCHAR(MAX)` | MAX | - | - | NO | - | - | - | - | - | - | NO | Dữ liệu bán cấu trúc định dạng JSON (SummaryJson). | NOT NULL | `{"sample":true}` | Shop_QaDb.sys.columns (qag.QualityGateResults.SummaryJson, VERIFIED_MIGRATION) |
| 7 | `EvaluatedAtUtc` | QualityGateEvaluation.EvaluatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | SYSUTCDATETIME() | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ EvaluatedAtUtc của thực thể QualityGateResults. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_QaDb.sys.columns (qag.QualityGateResults.EvaluatedAtUtc, VERIFIED_MIGRATION) |

## TBL-QA-PLATFORM-AUDITLOGS — `aud.AuditLogs`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_QaDb` / `aud` / `AuditLogs` |
| Entity Name / Owner Service | `AuditLog` / `ERP.QA (Api + Worker)` |
| Business Description | Bảng dữ liệu nghiệp vụ aud.AuditLogs thuộc ERP.QA (Api + Worker) (Shop_QaDb). |
| Data Classification / Aggregate Root | Audit Data / **No** |
| Primary Key / FKs / Indexes | `AuditId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | OccurredAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Append-Only (Immutable Trigger) · `-` |
| DDL / Migration Source Paths | `QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql:L295` |
| Verification Status / Known Issues | `VERIFIED_MIGRATION` · None verified |

### Chi tiết Toàn bộ Cột (10 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `AuditId` | QaAuditLogRecord.AuditId | `long` | `BIGINT` | - | - | - | NO | - | PK | - | - | IX | IDENTITY | NO | Khóa chính định danh duy nhất bản ghi của bảng AuditLogs. | NOT NULL; PK | `1` | Shop_QaDb.sys.columns (aud.AuditLogs.AuditId, VERIFIED_MIGRATION) |
| 2 | `Actor` | QaAuditLogRecord.Actor | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Actor của thực thể AuditLogs. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (aud.AuditLogs.Actor, VERIFIED_MIGRATION) |
| 3 | `ActorRole` | QaAuditLogRecord.ActorRole | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ActorRole của thực thể AuditLogs. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (aud.AuditLogs.ActorRole, VERIFIED_MIGRATION) |
| 4 | `ActionType` | QaAuditLogRecord.ActionType | `string` | `VARCHAR(60)` | 60 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ActionType của thực thể AuditLogs. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (aud.AuditLogs.ActionType, VERIFIED_MIGRATION) |
| 5 | `TargetType` | QaAuditLogRecord.TargetType | `string` | `VARCHAR(40)` | 40 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TargetType của thực thể AuditLogs. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (aud.AuditLogs.TargetType, VERIFIED_MIGRATION) |
| 6 | `TargetId` | QaAuditLogRecord.TargetId | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TargetId của thực thể AuditLogs. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (aud.AuditLogs.TargetId, VERIFIED_MIGRATION) |
| 7 | `Outcome` | QaAuditLogRecord.Outcome | `string` | `VARCHAR(20)` | 20 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Outcome của thực thể AuditLogs. | NOT NULL | `sample_value` | Shop_QaDb.sys.columns (aud.AuditLogs.Outcome, VERIFIED_MIGRATION) |
| 8 | `CorrelationId` | NormalizedTestResult.CorrelationId | `string?` | `VARCHAR(80)` | 80 | - | - | YES | - | - | - | - | - | - | NO | Mã tương quan truy vết phân tán xuyên Microservices (X-Correlation-Id). | Optional | `sample_value` | Shop_QaDb.sys.columns (aud.AuditLogs.CorrelationId, VERIFIED_MIGRATION) |
| 9 | `DetailsJson` | QaAuditLogRecord.DetailsJson | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Dữ liệu bán cấu trúc định dạng JSON (DetailsJson). | Optional | `{"sample":true}` | Shop_QaDb.sys.columns (aud.AuditLogs.DetailsJson, VERIFIED_MIGRATION) |
| 10 | `OccurredAtUtc` | QaAuditLogRecord.OccurredAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | SYSUTCDATETIME() | - | - | - | IX | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ OccurredAtUtc của thực thể AuditLogs. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_QaDb.sys.columns (aud.AuditLogs.OccurredAtUtc, VERIFIED_MIGRATION) |
