# SettingsService — 14. Constraint Specification (`Shop_SettingsDb`)

> Tổng số ràng buộc đã xác minh: **37** (PK: 10, FK: 6, UNIQUE: 0, CHECK: 0, DEFAULT: 21).

| Constraint Name | Type | Table | Columns | Referenced Table | Referenced Columns | Delete Behavior | Update Behavior | Rule | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| PK_cfg_BranchSettings | PK | cfg.BranchSettings | OrganizationId, BranchCode, SettingKey | - | - | - | - | PK (OrganizationId, BranchCode, SettingKey) [CLUSTERED] | Shop_SettingsDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_cfg_FeatureFlags | PK | cfg.FeatureFlags | FeatureKey | - | - | - | - | PK (FeatureKey) [CLUSTERED] | Shop_SettingsDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_cfg_SettingAuditLogs | PK | cfg.SettingAuditLogs | AuditId | - | - | - | - | PK (AuditId) [CLUSTERED] | Shop_SettingsDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_cfg_SettingDefinitions | PK | cfg.SettingDefinitions | SettingKey | - | - | - | - | PK (SettingKey) [CLUSTERED] | Shop_SettingsDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_cfg_SettingGroups | PK | cfg.SettingGroups | GroupCode | - | - | - | - | PK (GroupCode) [CLUSTERED] | Shop_SettingsDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_cfg_SettingVersions | PK | cfg.SettingVersions | VersionId | - | - | - | - | PK (VersionId) [CLUSTERED] | Shop_SettingsDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_cfg_SystemSettings | PK | cfg.SystemSettings | SettingKey | - | - | - | - | PK (SettingKey) [CLUSTERED] | Shop_SettingsDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_cfg_TenantFeatures | PK | cfg.TenantFeatures | OrganizationId, FeatureKey | - | - | - | - | PK (OrganizationId, FeatureKey) [CLUSTERED] | Shop_SettingsDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_cfg_TenantSettings | PK | cfg.TenantSettings | OrganizationId, SettingKey | - | - | - | - | PK (OrganizationId, SettingKey) [CLUSTERED] | Shop_SettingsDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_cfg_UserSettings | PK | cfg.UserSettings | UserId, SettingKey | - | - | - | - | PK (UserId, SettingKey) [CLUSTERED] | Shop_SettingsDb.sys.key_constraints (VERIFIED_RUNTIME) |
| FK_cfg_Branch_Def | FK | cfg.BranchSettings | SettingKey | cfg.SettingDefinitions | SettingKey | NO_ACTION | NO_ACTION | FOREIGN KEY (SettingKey) REFERENCES cfg.SettingDefinitions(SettingKey) ON DELETE NO_ACTION | Shop_SettingsDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_cfg_Def_Group | FK | cfg.SettingDefinitions | GroupCode | cfg.SettingGroups | GroupCode | NO_ACTION | NO_ACTION | FOREIGN KEY (GroupCode) REFERENCES cfg.SettingGroups(GroupCode) ON DELETE NO_ACTION | Shop_SettingsDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK__SystemSet__Setti__30F848ED | FK | cfg.SystemSettings | SettingKey | cfg.SettingDefinitions | SettingKey | NO_ACTION | NO_ACTION | FOREIGN KEY (SettingKey) REFERENCES cfg.SettingDefinitions(SettingKey) ON DELETE NO_ACTION | Shop_SettingsDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_cfg_TenantFeat_Flag | FK | cfg.TenantFeatures | FeatureKey | cfg.FeatureFlags | FeatureKey | NO_ACTION | NO_ACTION | FOREIGN KEY (FeatureKey) REFERENCES cfg.FeatureFlags(FeatureKey) ON DELETE NO_ACTION | Shop_SettingsDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_cfg_Tenant_Def | FK | cfg.TenantSettings | SettingKey | cfg.SettingDefinitions | SettingKey | NO_ACTION | NO_ACTION | FOREIGN KEY (SettingKey) REFERENCES cfg.SettingDefinitions(SettingKey) ON DELETE NO_ACTION | Shop_SettingsDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_cfg_User_Def | FK | cfg.UserSettings | SettingKey | cfg.SettingDefinitions | SettingKey | NO_ACTION | NO_ACTION | FOREIGN KEY (SettingKey) REFERENCES cfg.SettingDefinitions(SettingKey) ON DELETE NO_ACTION | Shop_SettingsDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| DF__BranchSet__Versi__3B75D760 | DEFAULT | cfg.BranchSettings | VersionNo | - | - | - | - | DEFAULT ((1)) | Shop_SettingsDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__BranchSet__Updat__3C69FB99 | DEFAULT | cfg.BranchSettings | UpdatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_SettingsDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__FeatureFl__Defau__440B1D61 | DEFAULT | cfg.FeatureFlags | DefaultEnabled | - | - | - | - | DEFAULT ((1)) | Shop_SettingsDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__FeatureFl__IsAct__44FF419A | DEFAULT | cfg.FeatureFlags | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_SettingsDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SettingAu__Creat__4BAC3F29 | DEFAULT | cfg.SettingAuditLogs | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_SettingsDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SettingDe__DataT__29572725 | DEFAULT | cfg.SettingDefinitions | DataType | - | - | - | - | DEFAULT ('STRING') | Shop_SettingsDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SettingDe__IsTen__2A4B4B5E | DEFAULT | cfg.SettingDefinitions | IsTenantOverridable | - | - | - | - | DEFAULT ((1)) | Shop_SettingsDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SettingDe__IsBra__2B3F6F97 | DEFAULT | cfg.SettingDefinitions | IsBranchOverridable | - | - | - | - | DEFAULT ((1)) | Shop_SettingsDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SettingDe__IsUse__2C3393D0 | DEFAULT | cfg.SettingDefinitions | IsUserOverridable | - | - | - | - | DEFAULT ((0)) | Shop_SettingsDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SettingDe__IsSen__2D27B809 | DEFAULT | cfg.SettingDefinitions | IsSensitive | - | - | - | - | DEFAULT ((0)) | Shop_SettingsDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SettingDe__Displ__2E1BDC42 | DEFAULT | cfg.SettingDefinitions | DisplayOrder | - | - | - | - | DEFAULT ((0)) | Shop_SettingsDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SettingGr__Displ__24927208 | DEFAULT | cfg.SettingGroups | DisplayOrder | - | - | - | - | DEFAULT ((0)) | Shop_SettingsDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SettingGr__IsAct__25869641 | DEFAULT | cfg.SettingGroups | IsActive | - | - | - | - | DEFAULT ((1)) | Shop_SettingsDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SettingVe__Chang__4E88ABD4 | DEFAULT | cfg.SettingVersions | ChangedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_SettingsDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SystemSet__Versi__31EC6D26 | DEFAULT | cfg.SystemSettings | VersionNo | - | - | - | - | DEFAULT ((1)) | Shop_SettingsDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SystemSet__Updat__32E0915F | DEFAULT | cfg.SystemSettings | UpdatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_SettingsDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__TenantFea__Updat__48CFD27E | DEFAULT | cfg.TenantFeatures | UpdatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_SettingsDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__TenantSet__Versi__36B12243 | DEFAULT | cfg.TenantSettings | VersionNo | - | - | - | - | DEFAULT ((1)) | Shop_SettingsDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__TenantSet__Updat__37A5467C | DEFAULT | cfg.TenantSettings | UpdatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_SettingsDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__UserSetti__Versi__403A8C7D | DEFAULT | cfg.UserSettings | VersionNo | - | - | - | - | DEFAULT ((1)) | Shop_SettingsDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__UserSetti__Updat__412EB0B6 | DEFAULT | cfg.UserSettings | UpdatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_SettingsDb.sys.default_constraints (VERIFIED_RUNTIME) |
