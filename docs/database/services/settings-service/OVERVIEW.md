# SettingsService — Service & Database Overview (`SVC-SETTINGS`)

## 1. Service Overview
- **Service ID:** `SVC-SETTINGS` | **Tên Service:** `SettingsService` | **Port:** `:5106`
- **Project Path:** `API/SETTINGS_SERVICE/SettingsService/SettingsService.csproj`
- **Technology Stack:** .NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4
- **Background Workers:** None
- **Source Metrics:** 6 file C# · 9 Models/DTOs · 13 HTTP Endpoints · 6 Stored Procedures được gọi.

## 2. Business Responsibility
Quản lý định nghĩa cấu hình phân tầng (User > Branch > Tenant > System > Default), Feature Flags theo doanh nghiệp (TenantFeatures), phiên bản cấu hình và lịch sử thay đổi cấu hình.

## 3. Bounded Context
**Hierarchical Configuration & Feature Flags** — Quyền sở hữu: **Owner (Source of Truth)**.

## 4. Database Overview
- **Database ID:** `DB-SETTINGS` | **Database Name:** `Shop_SettingsDb`
- **DBMS:** Microsoft SQL Server `15.0.2000.5` (Express Edition (64-bit))
- **Compatibility Level:** `150` | **Collation:** `SQL_Latin1_General_CP1_CI_AS` | **Recovery Model:** `SIMPLE`
- **Dung lượng cấp phát (Runtime):** Data `8.00 MB` · Log `8.00 MB`
- **Tổng số đối tượng:** 2 Schemas · **10 Tables** · **69 Columns** · 10 PKs · 6 FKs · 0 UQs · 0 CHECKs · 21 DEFAULTs · **11 Indexes** · **6 SPs** · 0 Views · 0 Functions · 0 Triggers · 1 TVPs · 0 RLS Policies.

## 5. Database Provider
Microsoft.Data.SqlClient 6.1.4 + Dapper 2.1.66 (Zero Inline T-SQL / 100% Stored Procedures)

## 6. DbContext
- **Class:** `SettingsDbContext (Dapper SqlConnection Factory)`
- **Source Path:** `API/SETTINGS_SERVICE/SettingsService/Data/SettingsDbContext.cs`
- **Cơ chế:** Không dùng EF Core; triển khai Connection Factory (`CreateConnection() => new SqlConnection(_connectionString)`) kết hợp Dapper `CommandType.StoredProcedure`.

## 7. Schema Inventory
| Schema | Vai trò | Số bảng |
| --- | --- | --- |
| cfg | Schema thuộc Shop_SettingsDb | 10 |
| dbo | Schema thuộc Shop_SettingsDb | 0 |


## 8. Table Inventory
| Table ID | Table | Phân loại | AR | Primary Key | Cols | FKs | Idx | Approx Rows | Tenant Isolation | Concurrency | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| TBL-SETTINGS-BRANCHSETTINGS | cfg.BranchSettings | Configuration Data | No | BranchCode, OrganizationId, SettingKey | 7 | 1 | 1 | 0 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-SETTINGS-FEATUREFLAGS | cfg.FeatureFlags | Configuration Data | No | FeatureKey | 6 | 0 | 1 | 8 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-SETTINGS-SETTINGAUDITLOGS | cfg.SettingAuditLogs | Audit Data | No | AuditId | 10 | 0 | 2 | 0 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-SETTINGS-SETTINGDEFINITIONS | cfg.SettingDefinitions | Configuration Data | No | SettingKey | 12 | 1 | 1 | 16 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-SETTINGS-SETTINGGROUPS | cfg.SettingGroups | Reference / Configuration Data | No | GroupCode | 5 | 0 | 1 | 10 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-SETTINGS-SETTINGVERSIONS | cfg.SettingVersions | Configuration Data | No | VersionId | 8 | 0 | 1 | 0 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-SETTINGS-SYSTEMSETTINGS | cfg.SystemSettings | Configuration Data | No | SettingKey | 5 | 1 | 1 | 0 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-SETTINGS-TENANTFEATURES | cfg.TenantFeatures | Configuration Data | No | FeatureKey, OrganizationId | 5 | 1 | 1 | 4 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-SETTINGS-TENANTSETTINGS | cfg.TenantSettings | Configuration Data | No | OrganizationId, SettingKey | 6 | 1 | 1 | 11 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-SETTINGS-USERSETTINGS | cfg.UserSettings | Configuration Data | No | SettingKey, UserId | 5 | 1 | 1 | 0 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
