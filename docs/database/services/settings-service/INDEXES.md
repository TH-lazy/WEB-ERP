# SettingsService — 15. Index Specification (`Shop_SettingsDb`)

> Tổng số Index đã xác minh: **11** (`VERIFIED_RUNTIME`).
> *Lưu ý phân tích hiệu năng:* Không có thống kê workload production / execution plan tại môi trường local; mọi nhận định tối ưu được đánh dấu là `Static Analysis / Performance Risk Candidate`.

| Index Name | Table | Key Columns | Included Columns | Sort Order | Unique | Filter | Query Purpose | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| PK_cfg_BranchSettings | cfg.BranchSettings | OrganizationId, BranchCode, SettingKey | - | OrganizationId ASC, BranchCode ASC, SettingKey ASC | YES | - | Primary Key Clustered/Lookup | Shop_SettingsDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_cfg_FeatureFlags | cfg.FeatureFlags | FeatureKey | - | FeatureKey ASC | YES | - | Primary Key Clustered/Lookup | Shop_SettingsDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_cfg_SettingAuditLogs | cfg.SettingAuditLogs | AuditId | - | AuditId ASC | YES | - | Primary Key Clustered/Lookup | Shop_SettingsDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_cfg_SettingAuditLogs_Org_Created | cfg.SettingAuditLogs | OrganizationId, CreatedAtUtc | - | OrganizationId ASC, CreatedAtUtc DESC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_SettingsDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_cfg_SettingDefinitions | cfg.SettingDefinitions | SettingKey | - | SettingKey ASC | YES | - | Primary Key Clustered/Lookup | Shop_SettingsDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_cfg_SettingGroups | cfg.SettingGroups | GroupCode | - | GroupCode ASC | YES | - | Primary Key Clustered/Lookup | Shop_SettingsDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_cfg_SettingVersions | cfg.SettingVersions | VersionId | - | VersionId ASC | YES | - | Primary Key Clustered/Lookup | Shop_SettingsDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_cfg_SystemSettings | cfg.SystemSettings | SettingKey | - | SettingKey ASC | YES | - | Primary Key Clustered/Lookup | Shop_SettingsDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_cfg_TenantFeatures | cfg.TenantFeatures | OrganizationId, FeatureKey | - | OrganizationId ASC, FeatureKey ASC | YES | - | Primary Key Clustered/Lookup | Shop_SettingsDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_cfg_TenantSettings | cfg.TenantSettings | OrganizationId, SettingKey | - | OrganizationId ASC, SettingKey ASC | YES | - | Primary Key Clustered/Lookup | Shop_SettingsDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_cfg_UserSettings | cfg.UserSettings | UserId, SettingKey | - | UserId ASC, SettingKey ASC | YES | - | Primary Key Clustered/Lookup | Shop_SettingsDb.sys.indexes (VERIFIED_RUNTIME) |
