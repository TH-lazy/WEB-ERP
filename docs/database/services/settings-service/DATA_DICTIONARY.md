# SettingsService — 13. Data Dictionary Đầy đủ (`Shop_SettingsDb`)

> Bao phủ **100%** đối tượng phát hiện: **10 bảng** và **69 cột** (`VERIFIED_RUNTIME`).

## TBL-SETTINGS-BRANCHSETTINGS — `cfg.BranchSettings`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_SettingsDb` / `cfg` / `BranchSettings` |
| Entity Name / Owner Service | `BranchSetting` / `SettingsService` |
| Business Description | Bảng dữ liệu nghiệp vụ cfg.BranchSettings thuộc SettingsService (Shop_SettingsDb). |
| Data Classification / Aggregate Root | Configuration Data / **No** |
| Primary Key / FKs / Indexes | `BranchCode, OrganizationId, SettingKey` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | UpdatedAtUtc, UpdatedBy · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `0` |
| DDL / Migration Source Paths | `SQL/Table/SettingsDb_01_Tables.sql:L94` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (7 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `OrganizationId` | SettingAuditLogDto.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_SettingsDb.sys.columns (cfg.BranchSettings.OrganizationId, VERIFIED_RUNTIME) |
| 2 | `BranchCode` | SettingAuditLogDto.BranchCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng BranchSettings. | NOT NULL; PK | `BRA-001` | Shop_SettingsDb.sys.columns (cfg.BranchSettings.BranchCode, VERIFIED_RUNTIME) |
| 3 | `SettingKey` | SettingDefinitionDto.SettingKey | `string` | `VARCHAR(120)` | 120 | - | - | NO | - | PK | cfg.SettingDefinitions.SettingKey | - | IX | - | NO | Khóa ngoại tham chiếu tới cfg.SettingDefinitions.SettingKey. | NOT NULL; PK | `sample_value` | Shop_SettingsDb.sys.columns (cfg.BranchSettings.SettingKey, VERIFIED_RUNTIME) |
| 4 | `SettingValue` | SettingKeyValueInput.SettingValue | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SettingValue của thực thể BranchSettings. | Optional | `sample_value` | Shop_SettingsDb.sys.columns (cfg.BranchSettings.SettingValue, VERIFIED_RUNTIME) |
| 5 | `VersionNo` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ VersionNo của thực thể BranchSettings. | NOT NULL | `1` | Shop_SettingsDb.sys.columns (cfg.BranchSettings.VersionNo, VERIFIED_RUNTIME) |
| 6 | `UpdatedAtUtc` | FeatureFlagDto.UpdatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_SettingsDb.sys.columns (cfg.BranchSettings.UpdatedAtUtc, VERIFIED_RUNTIME) |
| 7 | `UpdatedBy` | FeatureFlagDto.UpdatedBy | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_SettingsDb.sys.columns (cfg.BranchSettings.UpdatedBy, VERIFIED_RUNTIME) |

## TBL-SETTINGS-FEATUREFLAGS — `cfg.FeatureFlags`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_SettingsDb` / `cfg` / `FeatureFlags` |
| Entity Name / Owner Service | `FeatureFlag` / `SettingsService` |
| Business Description | Bảng dữ liệu nghiệp vụ cfg.FeatureFlags thuộc SettingsService (Shop_SettingsDb). |
| Data Classification / Aggregate Root | Configuration Data / **No** |
| Primary Key / FKs / Indexes | `FeatureKey` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `8` |
| DDL / Migration Source Paths | `SQL/Table/SettingsDb_01_Tables.sql:L126` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (6 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `FeatureKey` | FeatureFlagDto.FeatureKey | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng FeatureFlags. | NOT NULL; PK | `sample_value` | Shop_SettingsDb.sys.columns (cfg.FeatureFlags.FeatureKey, VERIFIED_RUNTIME) |
| 2 | `FeatureName` | FeatureFlagDto.FeatureName | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ FeatureName của thực thể FeatureFlags. | NOT NULL | `Mẫu FeatureFlags` | Shop_SettingsDb.sys.columns (cfg.FeatureFlags.FeatureName, VERIFIED_RUNTIME) |
| 3 | `ModuleCode` | FeatureFlagDto.ModuleCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ModuleCode của thực thể FeatureFlags. | NOT NULL | `FEA-001` | Shop_SettingsDb.sys.columns (cfg.FeatureFlags.ModuleCode, VERIFIED_RUNTIME) |
| 4 | `DefaultEnabled` | FeatureFlagDto.DefaultEnabled | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DefaultEnabled của thực thể FeatureFlags. | NOT NULL | `1 (true)` | Shop_SettingsDb.sys.columns (cfg.FeatureFlags.DefaultEnabled, VERIFIED_RUNTIME) |
| 5 | `Description` | SettingGroupDto.Description | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Description của thực thể FeatureFlags. | Optional | `127.0.0.1` | Shop_SettingsDb.sys.columns (cfg.FeatureFlags.Description, VERIFIED_RUNTIME) |
| 6 | `IsActive` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_SettingsDb.sys.columns (cfg.FeatureFlags.IsActive, VERIFIED_RUNTIME) |

## TBL-SETTINGS-SETTINGAUDITLOGS — `cfg.SettingAuditLogs`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_SettingsDb` / `cfg` / `SettingAuditLogs` |
| Entity Name / Owner Service | `SettingAuditLog` / `SettingsService` |
| Business Description | Bảng dữ liệu nghiệp vụ cfg.SettingAuditLogs thuộc SettingsService (Shop_SettingsDb). |
| Data Classification / Aggregate Root | Audit Data / **No** |
| Primary Key / FKs / Indexes | `AuditId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `0` |
| DDL / Migration Source Paths | `SQL/Table/SettingsDb_01_Tables.sql:L155` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (10 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `AuditId` | SettingAuditLogDto.AuditId | `long` | `BIGINT` | - | - | - | NO | - | PK | - | - | IX | IDENTITY | NO | Khóa chính định danh duy nhất bản ghi của bảng SettingAuditLogs. | NOT NULL; PK | `1` | Shop_SettingsDb.sys.columns (cfg.SettingAuditLogs.AuditId, VERIFIED_RUNTIME) |
| 2 | `ScopeLevel` | SettingAuditLogDto.ScopeLevel | `string` | `VARCHAR(20)` | 20 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ScopeLevel của thực thể SettingAuditLogs. | NOT NULL | `sample_value` | Shop_SettingsDb.sys.columns (cfg.SettingAuditLogs.ScopeLevel, VERIFIED_RUNTIME) |
| 3 | `OrganizationId` | SettingAuditLogDto.OrganizationId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | IX | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_SettingsDb.sys.columns (cfg.SettingAuditLogs.OrganizationId, VERIFIED_RUNTIME) |
| 4 | `BranchCode` | SettingAuditLogDto.BranchCode | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ BranchCode của thực thể SettingAuditLogs. | Optional | `SET-001` | Shop_SettingsDb.sys.columns (cfg.SettingAuditLogs.BranchCode, VERIFIED_RUNTIME) |
| 5 | `UserId` | SettingAuditLogDto.UserId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ UserId của thực thể SettingAuditLogs. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_SettingsDb.sys.columns (cfg.SettingAuditLogs.UserId, VERIFIED_RUNTIME) |
| 6 | `SettingKey` | SettingDefinitionDto.SettingKey | `string` | `VARCHAR(120)` | 120 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SettingKey của thực thể SettingAuditLogs. | NOT NULL | `sample_value` | Shop_SettingsDb.sys.columns (cfg.SettingAuditLogs.SettingKey, VERIFIED_RUNTIME) |
| 7 | `OldValue` | SettingAuditLogDto.OldValue | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ OldValue của thực thể SettingAuditLogs. | Optional | `sample_value` | Shop_SettingsDb.sys.columns (cfg.SettingAuditLogs.OldValue, VERIFIED_RUNTIME) |
| 8 | `NewValue` | SettingAuditLogDto.NewValue | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ NewValue của thực thể SettingAuditLogs. | Optional | `sample_value` | Shop_SettingsDb.sys.columns (cfg.SettingAuditLogs.NewValue, VERIFIED_RUNTIME) |
| 9 | `ActorUsername` | SettingAuditLogDto.ActorUsername | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `Mẫu SettingAuditLogs` | Shop_SettingsDb.sys.columns (cfg.SettingAuditLogs.ActorUsername, VERIFIED_RUNTIME) |
| 10 | `CreatedAtUtc` | SettingAuditLogDto.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | IX | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_SettingsDb.sys.columns (cfg.SettingAuditLogs.CreatedAtUtc, VERIFIED_RUNTIME) |

## TBL-SETTINGS-SETTINGDEFINITIONS — `cfg.SettingDefinitions`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_SettingsDb` / `cfg` / `SettingDefinitions` |
| Entity Name / Owner Service | `SettingDefinition` / `SettingsService` |
| Business Description | Bảng dữ liệu nghiệp vụ cfg.SettingDefinitions thuộc SettingsService (Shop_SettingsDb). |
| Data Classification / Aggregate Root | Configuration Data / **No** |
| Primary Key / FKs / Indexes | `SettingKey` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **Yes** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `16` |
| DDL / Migration Source Paths | `SQL/Table/SettingsDb_01_Tables.sql:L43` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (12 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `SettingKey` | SettingDefinitionDto.SettingKey | `string` | `VARCHAR(120)` | 120 | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng SettingDefinitions. | NOT NULL; PK | `sample_value` | Shop_SettingsDb.sys.columns (cfg.SettingDefinitions.SettingKey, VERIFIED_RUNTIME) |
| 2 | `GroupCode` | SettingGroupDto.GroupCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | cfg.SettingGroups.GroupCode | - | - | - | NO | Khóa ngoại tham chiếu tới cfg.SettingGroups.GroupCode. | NOT NULL | `SET-001` | Shop_SettingsDb.sys.columns (cfg.SettingDefinitions.GroupCode, VERIFIED_RUNTIME) |
| 3 | `DisplayName` | SettingDefinitionDto.DisplayName | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ DisplayName của thực thể SettingDefinitions. | NOT NULL | `Mẫu SettingDefinitions` | Shop_SettingsDb.sys.columns (cfg.SettingDefinitions.DisplayName, VERIFIED_RUNTIME) |
| 4 | `DataType` | SettingDefinitionDto.DataType | `string` | `VARCHAR(30)` | 30 | - | - | NO | ('STRING') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DataType của thực thể SettingDefinitions. | NOT NULL | `sample_value` | Shop_SettingsDb.sys.columns (cfg.SettingDefinitions.DataType, VERIFIED_RUNTIME) |
| 5 | `DefaultValue` | SettingDefinitionDto.DefaultValue | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DefaultValue của thực thể SettingDefinitions. | Optional | `sample_value` | Shop_SettingsDb.sys.columns (cfg.SettingDefinitions.DefaultValue, VERIFIED_RUNTIME) |
| 6 | `AllowedValuesJson` | SettingDefinitionDto.AllowedValuesJson | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Dữ liệu bán cấu trúc định dạng JSON (AllowedValuesJson). | Optional | `{"sample":true}` | Shop_SettingsDb.sys.columns (cfg.SettingDefinitions.AllowedValuesJson, VERIFIED_RUNTIME) |
| 7 | `IsTenantOverridable` | SettingDefinitionDto.IsTenantOverridable | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsTenantOverridable của thực thể SettingDefinitions. | NOT NULL | `0 (false)` | Shop_SettingsDb.sys.columns (cfg.SettingDefinitions.IsTenantOverridable, VERIFIED_RUNTIME) |
| 8 | `IsBranchOverridable` | SettingDefinitionDto.IsBranchOverridable | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsBranchOverridable của thực thể SettingDefinitions. | NOT NULL | `0 (false)` | Shop_SettingsDb.sys.columns (cfg.SettingDefinitions.IsBranchOverridable, VERIFIED_RUNTIME) |
| 9 | `IsUserOverridable` | SettingDefinitionDto.IsUserOverridable | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsUserOverridable của thực thể SettingDefinitions. | NOT NULL | `0 (false)` | Shop_SettingsDb.sys.columns (cfg.SettingDefinitions.IsUserOverridable, VERIFIED_RUNTIME) |
| 10 | `IsSensitive` | SettingDefinitionDto.IsSensitive | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsSensitive của thực thể SettingDefinitions. | NOT NULL | `0 (false)` | Shop_SettingsDb.sys.columns (cfg.SettingDefinitions.IsSensitive, VERIFIED_RUNTIME) |
| 11 | `Description` | SettingGroupDto.Description | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Description của thực thể SettingDefinitions. | Optional | `127.0.0.1` | Shop_SettingsDb.sys.columns (cfg.SettingDefinitions.Description, VERIFIED_RUNTIME) |
| 12 | `DisplayOrder` | SettingGroupDto.DisplayOrder | `int` | `INT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DisplayOrder của thực thể SettingDefinitions. | NOT NULL | `1` | Shop_SettingsDb.sys.columns (cfg.SettingDefinitions.DisplayOrder, VERIFIED_RUNTIME) |

## TBL-SETTINGS-SETTINGGROUPS — `cfg.SettingGroups`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_SettingsDb` / `cfg` / `SettingGroups` |
| Entity Name / Owner Service | `SettingGroup` / `SettingsService` |
| Business Description | Bảng dữ liệu nghiệp vụ cfg.SettingGroups thuộc SettingsService (Shop_SettingsDb). |
| Data Classification / Aggregate Root | Reference / Configuration Data / **No** |
| Primary Key / FKs / Indexes | `GroupCode` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `10` |
| DDL / Migration Source Paths | `SQL/Table/SettingsDb_01_Tables.sql:L29` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (5 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `GroupCode` | SettingGroupDto.GroupCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng SettingGroups. | NOT NULL; PK | `SET-001` | Shop_SettingsDb.sys.columns (cfg.SettingGroups.GroupCode, VERIFIED_RUNTIME) |
| 2 | `GroupName` | SettingGroupDto.GroupName | `string` | `NVARCHAR(150)` | 150 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ GroupName của thực thể SettingGroups. | NOT NULL | `Mẫu SettingGroups` | Shop_SettingsDb.sys.columns (cfg.SettingGroups.GroupName, VERIFIED_RUNTIME) |
| 3 | `Description` | SettingGroupDto.Description | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Description của thực thể SettingGroups. | Optional | `127.0.0.1` | Shop_SettingsDb.sys.columns (cfg.SettingGroups.Description, VERIFIED_RUNTIME) |
| 4 | `DisplayOrder` | SettingGroupDto.DisplayOrder | `int` | `INT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DisplayOrder của thực thể SettingGroups. | NOT NULL | `1` | Shop_SettingsDb.sys.columns (cfg.SettingGroups.DisplayOrder, VERIFIED_RUNTIME) |
| 5 | `IsActive` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_SettingsDb.sys.columns (cfg.SettingGroups.IsActive, VERIFIED_RUNTIME) |

## TBL-SETTINGS-SETTINGVERSIONS — `cfg.SettingVersions`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_SettingsDb` / `cfg` / `SettingVersions` |
| Entity Name / Owner Service | `SettingVersion` / `SettingsService` |
| Business Description | Bảng dữ liệu nghiệp vụ cfg.SettingVersions thuộc SettingsService (Shop_SettingsDb). |
| Data Classification / Aggregate Root | Configuration Data / **No** |
| Primary Key / FKs / Indexes | `VersionId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `0` |
| DDL / Migration Source Paths | `SQL/Table/SettingsDb_01_Tables.sql:L177` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (8 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `VersionId` | Dynamic / SP-mapped | `long` | `BIGINT` | - | - | - | NO | - | PK | - | - | IX | IDENTITY | NO | Khóa chính định danh duy nhất bản ghi của bảng SettingVersions. | NOT NULL; PK | `1` | Shop_SettingsDb.sys.columns (cfg.SettingVersions.VersionId, VERIFIED_RUNTIME) |
| 2 | `ScopeLevel` | SettingAuditLogDto.ScopeLevel | `string` | `VARCHAR(20)` | 20 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ScopeLevel của thực thể SettingVersions. | NOT NULL | `sample_value` | Shop_SettingsDb.sys.columns (cfg.SettingVersions.ScopeLevel, VERIFIED_RUNTIME) |
| 3 | `ScopeTargetId` | Dynamic / SP-mapped | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ScopeTargetId của thực thể SettingVersions. | NOT NULL | `sample_value` | Shop_SettingsDb.sys.columns (cfg.SettingVersions.ScopeTargetId, VERIFIED_RUNTIME) |
| 4 | `SettingKey` | SettingDefinitionDto.SettingKey | `string` | `VARCHAR(120)` | 120 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SettingKey của thực thể SettingVersions. | NOT NULL | `sample_value` | Shop_SettingsDb.sys.columns (cfg.SettingVersions.SettingKey, VERIFIED_RUNTIME) |
| 5 | `VersionNo` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ VersionNo của thực thể SettingVersions. | NOT NULL | `1` | Shop_SettingsDb.sys.columns (cfg.SettingVersions.VersionNo, VERIFIED_RUNTIME) |
| 6 | `ValueSnapshot` | Dynamic / SP-mapped | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | Optional | `sample_value` | Shop_SettingsDb.sys.columns (cfg.SettingVersions.ValueSnapshot, VERIFIED_RUNTIME) |
| 7 | `ChangedBy` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ChangedBy của thực thể SettingVersions. | Optional | `sample_value` | Shop_SettingsDb.sys.columns (cfg.SettingVersions.ChangedBy, VERIFIED_RUNTIME) |
| 8 | `ChangedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ ChangedAtUtc của thực thể SettingVersions. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_SettingsDb.sys.columns (cfg.SettingVersions.ChangedAtUtc, VERIFIED_RUNTIME) |

## TBL-SETTINGS-SYSTEMSETTINGS — `cfg.SystemSettings`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_SettingsDb` / `cfg` / `SystemSettings` |
| Entity Name / Owner Service | `SystemSetting` / `SettingsService` |
| Business Description | Bảng dữ liệu nghiệp vụ cfg.SystemSettings thuộc SettingsService (Shop_SettingsDb). |
| Data Classification / Aggregate Root | Configuration Data / **No** |
| Primary Key / FKs / Indexes | `SettingKey` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | UpdatedAtUtc, UpdatedBy · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `0` |
| DDL / Migration Source Paths | `SQL/Table/SettingsDb_01_Tables.sql:L64` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (5 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `SettingKey` | SettingDefinitionDto.SettingKey | `string` | `VARCHAR(120)` | 120 | - | - | NO | - | PK | cfg.SettingDefinitions.SettingKey | - | IX | - | NO | Khóa ngoại tham chiếu tới cfg.SettingDefinitions.SettingKey. | NOT NULL; PK | `sample_value` | Shop_SettingsDb.sys.columns (cfg.SystemSettings.SettingKey, VERIFIED_RUNTIME) |
| 2 | `SettingValue` | SettingKeyValueInput.SettingValue | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SettingValue của thực thể SystemSettings. | Optional | `sample_value` | Shop_SettingsDb.sys.columns (cfg.SystemSettings.SettingValue, VERIFIED_RUNTIME) |
| 3 | `VersionNo` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ VersionNo của thực thể SystemSettings. | NOT NULL | `1` | Shop_SettingsDb.sys.columns (cfg.SystemSettings.VersionNo, VERIFIED_RUNTIME) |
| 4 | `UpdatedAtUtc` | FeatureFlagDto.UpdatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_SettingsDb.sys.columns (cfg.SystemSettings.UpdatedAtUtc, VERIFIED_RUNTIME) |
| 5 | `UpdatedBy` | FeatureFlagDto.UpdatedBy | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_SettingsDb.sys.columns (cfg.SystemSettings.UpdatedBy, VERIFIED_RUNTIME) |

## TBL-SETTINGS-TENANTFEATURES — `cfg.TenantFeatures`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_SettingsDb` / `cfg` / `TenantFeatures` |
| Entity Name / Owner Service | `TenantFeature` / `SettingsService` |
| Business Description | Bảng dữ liệu nghiệp vụ cfg.TenantFeatures thuộc SettingsService (Shop_SettingsDb). |
| Data Classification / Aggregate Root | Configuration Data / **No** |
| Primary Key / FKs / Indexes | `FeatureKey, OrganizationId` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | UpdatedAtUtc, UpdatedBy · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `4` |
| DDL / Migration Source Paths | `SQL/Table/SettingsDb_01_Tables.sql:L140` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (5 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `OrganizationId` | SettingAuditLogDto.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_SettingsDb.sys.columns (cfg.TenantFeatures.OrganizationId, VERIFIED_RUNTIME) |
| 2 | `FeatureKey` | FeatureFlagDto.FeatureKey | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | PK | cfg.FeatureFlags.FeatureKey | - | IX | - | NO | Khóa ngoại tham chiếu tới cfg.FeatureFlags.FeatureKey. | NOT NULL; PK | `sample_value` | Shop_SettingsDb.sys.columns (cfg.TenantFeatures.FeatureKey, VERIFIED_RUNTIME) |
| 3 | `IsEnabled` | FeatureFlagDto.IsEnabled | `bool` | `BIT` | - | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsEnabled của thực thể TenantFeatures. | NOT NULL | `1 (true)` | Shop_SettingsDb.sys.columns (cfg.TenantFeatures.IsEnabled, VERIFIED_RUNTIME) |
| 4 | `UpdatedAtUtc` | FeatureFlagDto.UpdatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_SettingsDb.sys.columns (cfg.TenantFeatures.UpdatedAtUtc, VERIFIED_RUNTIME) |
| 5 | `UpdatedBy` | FeatureFlagDto.UpdatedBy | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_SettingsDb.sys.columns (cfg.TenantFeatures.UpdatedBy, VERIFIED_RUNTIME) |

## TBL-SETTINGS-TENANTSETTINGS — `cfg.TenantSettings`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_SettingsDb` / `cfg` / `TenantSettings` |
| Entity Name / Owner Service | `TenantSetting` / `SettingsService` |
| Business Description | Bảng dữ liệu nghiệp vụ cfg.TenantSettings thuộc SettingsService (Shop_SettingsDb). |
| Data Classification / Aggregate Root | Configuration Data / **No** |
| Primary Key / FKs / Indexes | `OrganizationId, SettingKey` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | UpdatedAtUtc, UpdatedBy · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `11` |
| DDL / Migration Source Paths | `SQL/Table/SettingsDb_01_Tables.sql:L78` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (6 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `OrganizationId` | SettingAuditLogDto.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_SettingsDb.sys.columns (cfg.TenantSettings.OrganizationId, VERIFIED_RUNTIME) |
| 2 | `SettingKey` | SettingDefinitionDto.SettingKey | `string` | `VARCHAR(120)` | 120 | - | - | NO | - | PK | cfg.SettingDefinitions.SettingKey | - | IX | - | NO | Khóa ngoại tham chiếu tới cfg.SettingDefinitions.SettingKey. | NOT NULL; PK | `sample_value` | Shop_SettingsDb.sys.columns (cfg.TenantSettings.SettingKey, VERIFIED_RUNTIME) |
| 3 | `SettingValue` | SettingKeyValueInput.SettingValue | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SettingValue của thực thể TenantSettings. | Optional | `sample_value` | Shop_SettingsDb.sys.columns (cfg.TenantSettings.SettingValue, VERIFIED_RUNTIME) |
| 4 | `VersionNo` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ VersionNo của thực thể TenantSettings. | NOT NULL | `1` | Shop_SettingsDb.sys.columns (cfg.TenantSettings.VersionNo, VERIFIED_RUNTIME) |
| 5 | `UpdatedAtUtc` | FeatureFlagDto.UpdatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_SettingsDb.sys.columns (cfg.TenantSettings.UpdatedAtUtc, VERIFIED_RUNTIME) |
| 6 | `UpdatedBy` | FeatureFlagDto.UpdatedBy | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_SettingsDb.sys.columns (cfg.TenantSettings.UpdatedBy, VERIFIED_RUNTIME) |

## TBL-SETTINGS-USERSETTINGS — `cfg.UserSettings`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_SettingsDb` / `cfg` / `UserSettings` |
| Entity Name / Owner Service | `UserSetting` / `SettingsService` |
| Business Description | Bảng dữ liệu nghiệp vụ cfg.UserSettings thuộc SettingsService (Shop_SettingsDb). |
| Data Classification / Aggregate Root | Configuration Data / **No** |
| Primary Key / FKs / Indexes | `SettingKey, UserId` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | UpdatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `0` |
| DDL / Migration Source Paths | `SQL/Table/SettingsDb_01_Tables.sql:L111` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (5 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `UserId` | SettingAuditLogDto.UserId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng UserSettings. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_SettingsDb.sys.columns (cfg.UserSettings.UserId, VERIFIED_RUNTIME) |
| 2 | `SettingKey` | SettingDefinitionDto.SettingKey | `string` | `VARCHAR(120)` | 120 | - | - | NO | - | PK | cfg.SettingDefinitions.SettingKey | - | IX | - | NO | Khóa ngoại tham chiếu tới cfg.SettingDefinitions.SettingKey. | NOT NULL; PK | `sample_value` | Shop_SettingsDb.sys.columns (cfg.UserSettings.SettingKey, VERIFIED_RUNTIME) |
| 3 | `SettingValue` | SettingKeyValueInput.SettingValue | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SettingValue của thực thể UserSettings. | Optional | `sample_value` | Shop_SettingsDb.sys.columns (cfg.UserSettings.SettingValue, VERIFIED_RUNTIME) |
| 4 | `VersionNo` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ VersionNo của thực thể UserSettings. | NOT NULL | `1` | Shop_SettingsDb.sys.columns (cfg.UserSettings.VersionNo, VERIFIED_RUNTIME) |
| 5 | `UpdatedAtUtc` | FeatureFlagDto.UpdatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_SettingsDb.sys.columns (cfg.UserSettings.UpdatedAtUtc, VERIFIED_RUNTIME) |
