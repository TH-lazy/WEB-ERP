# SettingsService — 12. Entity Relationship Diagram (ERD)

> Sơ đồ dưới đây chỉ biểu diễn **Khóa ngoại vật lý (Physical Foreign Keys)** nội bộ của `Shop_SettingsDb`. Các tham chiếu logic xuyên service KHÔNG được vẽ thành FK vật lý (xem mục 21 tại [INTEGRATION.md](./INTEGRATION.md)).

```mermaid
erDiagram
    cfg_BranchSettings {
        uniqueidentifier OrganizationId PK
        varchar BranchCode PK
        varchar SettingKey PK,FK
        nvarchar SettingValue
        int VersionNo
    }
    cfg_FeatureFlags {
        varchar FeatureKey PK
        nvarchar FeatureName
        varchar ModuleCode
        bit DefaultEnabled
        nvarchar Description
        bit IsActive
    }
    cfg_SettingAuditLogs {
        bigint AuditId PK
        varchar ScopeLevel
        uniqueidentifier OrganizationId
        varchar BranchCode
        uniqueidentifier UserId
    }
    cfg_SettingDefinitions {
        varchar SettingKey PK
        varchar GroupCode FK
        nvarchar DisplayName
        varchar DataType
        nvarchar DefaultValue
    }
    cfg_SettingGroups {
        varchar GroupCode PK
        nvarchar GroupName
        nvarchar Description
        int DisplayOrder
        bit IsActive
    }
    cfg_SettingVersions {
        bigint VersionId PK
        varchar ScopeLevel
        varchar ScopeTargetId
        varchar SettingKey
        int VersionNo
    }
    cfg_SystemSettings {
        varchar SettingKey PK,FK
        nvarchar SettingValue
        int VersionNo
        datetime2 UpdatedAtUtc
        varchar UpdatedBy
    }
    cfg_TenantFeatures {
        uniqueidentifier OrganizationId PK
        varchar FeatureKey PK,FK
        bit IsEnabled
        datetime2 UpdatedAtUtc
        varchar UpdatedBy
    }
    cfg_TenantSettings {
        uniqueidentifier OrganizationId PK
        varchar SettingKey PK,FK
        nvarchar SettingValue
        int VersionNo
        datetime2 UpdatedAtUtc
    }
    cfg_UserSettings {
        uniqueidentifier UserId PK
        varchar SettingKey PK,FK
        nvarchar SettingValue
        int VersionNo
        datetime2 UpdatedAtUtc
    }
    cfg_SettingDefinitions ||--}| cfg_BranchSettings : "SettingKey"
    cfg_SettingGroups ||--}| cfg_SettingDefinitions : "GroupCode"
    cfg_SettingDefinitions ||--}| cfg_SystemSettings : "SettingKey"
    cfg_FeatureFlags ||--}| cfg_TenantFeatures : "FeatureKey"
    cfg_SettingDefinitions ||--}| cfg_TenantSettings : "SettingKey"
    cfg_SettingDefinitions ||--}| cfg_UserSettings : "SettingKey"
```

## Danh sách Quan hệ Khóa ngoại Vật lý (6 quan hệ)

| Source Table | Source Columns | Target Table | Target Columns | Cardinality | Optional | Kind | Delete Behavior |
| --- | --- | --- | --- | --- | --- | --- | --- |
| cfg.BranchSettings | SettingKey | cfg.SettingDefinitions | SettingKey | 1..N : 1 | No | Physical FK | NO_ACTION |
| cfg.SettingDefinitions | GroupCode | cfg.SettingGroups | GroupCode | 1..N : 1 | No | Physical FK | NO_ACTION |
| cfg.SystemSettings | SettingKey | cfg.SettingDefinitions | SettingKey | 1..N : 1 | No | Physical FK | NO_ACTION |
| cfg.TenantFeatures | FeatureKey | cfg.FeatureFlags | FeatureKey | 1..N : 1 | No | Physical FK | NO_ACTION |
| cfg.TenantSettings | SettingKey | cfg.SettingDefinitions | SettingKey | 1..N : 1 | No | Physical FK | NO_ACTION |
| cfg.UserSettings | SettingKey | cfg.SettingDefinitions | SettingKey | 1..N : 1 | No | Physical FK | NO_ACTION |
