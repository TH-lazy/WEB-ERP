# SettingsService — 16. Business Rules & 17. State Machine

## 16. Business Rules Đang Được Thực thi (`ENFORCED`)

| Rule ID | Rule Name | Description | Trigger | Validation | Enforcement Layer | Related Tables | Expected Result | Test Case | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| BR-CFG-001 | 5-Level Hierarchical Setting Resolution | Giải quyết giá trị thiết lập theo thứ tự ưu tiên: User > Branch > Tenant > System > Default, tuân thủ cờ IsTenantOverridable / IsBranchOverridable / IsUserOverridable. | GET /api/settings/effective & PUT /api/settings/* | SettingsInheritanceResolver.Resolve & SP cfg.usp_Settings_UpsertBatch (THROW 50002) | Application + Database SP | cfg.SettingDefinitions, cfg.SystemSettings, cfg.TenantSettings, cfg.BranchSettings, cfg.UserSettings | Chặn ghi đè chính sách bảo mật ở cấp thấp hơn | TEST-CFG-001 | SettingsAppService.cs:L15-L33; SQL/Func/08_Settings.sql:L122-L208 |


## 17. State Machine

_Not Applicable — Service chủ yếu quản lý Master/Configuration/Ledger CRUD (trạng thái nhị phân `IsActive` hoặc Append-Only)._
