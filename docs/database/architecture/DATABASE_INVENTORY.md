# Database Inventory — ERP ELITE

> **Tổng số Database:** 10 (9 `VERIFIED_RUNTIME` + 1 `VERIFIED_MIGRATION`)
> **Tổng hợp toàn hệ thống:** 36 Schemas · 138 Tables · 1567 Columns · 138 PKs · 135 FKs · 283 Indexes · 200 Stored Procedures · 13 TVPs · 2 Triggers · 1 RLS Policy.

## 1. Bảng Tổng hợp Danh mục Database

| DB ID | Database Name | Owner Service | DBMS | Version | Schemas | Tables | Columns | PKs | FKs | Indexes | SPs | Data/Log (MB) | Criticality | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| DB-IDENTITY | Shop_IdentityDb | IdentityService | Microsoft SQL Server | 15.0.2000.5 | dbo, iam, msg | 31 | 301 | 31 | 26 | 68 | 47 | 8.0 / 8.0 | Tier-0 (Critical) | VERIFIED_RUNTIME |
| DB-SETTINGS | Shop_SettingsDb | SettingsService | Microsoft SQL Server | 15.0.2000.5 | cfg, dbo | 10 | 69 | 10 | 6 | 11 | 6 | 8.0 / 8.0 | Tier-1 (High) | VERIFIED_RUNTIME |
| DB-CATALOG | Shop_CatalogDb | ProductService | Microsoft SQL Server | 15.0.2000.5 | cat, dbo, sec | 17 | 171 | 17 | 21 | 33 | 31 | 328.0 / 584.0 | Tier-1 (High) | VERIFIED_RUNTIME |
| DB-INVENTORY | Shop_InventoryDb | InventoryService | Microsoft SQL Server | 15.0.2000.5 | dbo, inv, msg | 25 | 427 | 25 | 43 | 64 | 38 | 200.0 / 456.0 | Tier-0 (Critical) | VERIFIED_RUNTIME |
| DB-ORDER | Shop_OrderDb | OrderService | Microsoft SQL Server | 15.0.2000.5 | dbo, msg, ord | 14 | 182 | 14 | 16 | 30 | 23 | 8.0 / 8.0 | Tier-0 (Critical) | VERIFIED_RUNTIME |
| DB-PURCHASE | Shop_PurchaseDb | PurchaseService | Microsoft SQL Server | 15.0.2000.5 | dbo, pur | 6 | 71 | 6 | 5 | 10 | 13 | 8.0 / 8.0 | Tier-1 (High) | VERIFIED_RUNTIME |
| DB-CRM | Shop_CrmDb | CrmService | Microsoft SQL Server | 15.0.2000.5 | crm, dbo, msg | 8 | 70 | 8 | 5 | 14 | 14 | 8.0 / 8.0 | Tier-1 (High) | VERIFIED_RUNTIME |
| DB-PLATFORM | Shop_PlatformDb | PlatformService | Microsoft SQL Server | 15.0.2000.5 | dbo, fil, msg, ntf, sub, wf | 8 | 88 | 8 | 3 | 14 | 14 | 8.0 / 8.0 | Tier-2 (Medium) | VERIFIED_RUNTIME |
| DB-ACCOUNTING | Shop_AccountingDb | AccountingService | Microsoft SQL Server | 15.0.2000.5 | acc, dbo, msg | 4 | 28 | 4 | 2 | 9 | 7 | 8.0 / 8.0 | Tier-0 (Critical) | VERIFIED_RUNTIME |
| DB-QA | Shop_QaDb | ERP.QA (Api + Worker) | Microsoft SQL Server | NOT_VERIFIED (Defined for SQL Server 2022 in QA/deployment/docker-compose.qa.yml; local defaults to JsonFile) | aud, qac, qad, qae, qaf, qag, qar, qat | 15 | 160 | 15 | 8 | 30 | 7 | 0.0 / 0.0 | Tier-2 (Support/Governance) | VERIFIED_MIGRATION |


## 2. Hồ sơ Chi tiết Từng Database

### DB-IDENTITY — `Shop_IdentityDb`

| Thuộc tính | Nội dung |
|---|---|
| Database Name | `Shop_IdentityDb` |
| Owner Service | `IdentityService` (`SVC-IDENTITY`) |
| DBMS | Microsoft SQL Server (Express Edition (64-bit)) |
| DBMS Version | `15.0.2000.5` (Compat: `150`, Collation: `SQL_Latin1_General_CP1_CI_AS`) |
| Database Provider | Microsoft.Data.SqlClient 6.1.4 + Dapper 2.1.66 (Zero Inline T-SQL / 100% Stored Procedures) |
| Schema | `dbo, iam, msg` (3 schemas) |
| DbContext | `IdentityDbContext (Dapper SqlConnection Factory)` |
| Migration Version | V6.4 (deploy.manifest.json + SQL/Table/01..13 + SQL/Func/02..08) |
| Table Count | **31** |
| Column Count | **301** |
| Index Count | **68** |
| Foreign Key Count | **26** (PK: 31, UQ: 11, CHECK: 2, DEFAULT: 107) |
| Programmability | Stored Procedures: **47** · Views: **3** · Functions: **0** · Triggers: **1** · TVPs: **4** · RLS: **0** |
| Data Classification | Restricted / Confidential (Security & PII) |
| Multi-Tenancy | Shared Database / Shared Schema (OrganizationId discriminator) |
| Criticality | Tier-0 (Critical) |
| Backup Strategy | UNKNOWN / NOT CONFIGURED (Recovery Model = SIMPLE trên SQL Server 2019 Express; không tìm thấy script/schedule backup tự động trong workspace) |
| Evidence | Live SQL Server ADMIN catalog (VERIFIED_RUNTIME) + deploy.manifest.json |
| Verification Status | `VERIFIED_RUNTIME` |
### DB-SETTINGS — `Shop_SettingsDb`

| Thuộc tính | Nội dung |
|---|---|
| Database Name | `Shop_SettingsDb` |
| Owner Service | `SettingsService` (`SVC-SETTINGS`) |
| DBMS | Microsoft SQL Server (Express Edition (64-bit)) |
| DBMS Version | `15.0.2000.5` (Compat: `150`, Collation: `SQL_Latin1_General_CP1_CI_AS`) |
| Database Provider | Microsoft.Data.SqlClient 6.1.4 + Dapper 2.1.66 (Zero Inline T-SQL / 100% Stored Procedures) |
| Schema | `cfg, dbo` (2 schemas) |
| DbContext | `SettingsDbContext (Dapper SqlConnection Factory)` |
| Migration Version | V6.4 (deploy.manifest.json + SQL/Table/01..13 + SQL/Func/02..08) |
| Table Count | **10** |
| Column Count | **69** |
| Index Count | **11** |
| Foreign Key Count | **6** (PK: 10, UQ: 0, CHECK: 0, DEFAULT: 21) |
| Programmability | Stored Procedures: **6** · Views: **0** · Functions: **0** · Triggers: **0** · TVPs: **1** · RLS: **0** |
| Data Classification | Internal / Configuration |
| Multi-Tenancy | Shared Database / Shared Schema (OrganizationId discriminator) |
| Criticality | Tier-1 (High) |
| Backup Strategy | UNKNOWN / NOT CONFIGURED (Recovery Model = SIMPLE trên SQL Server 2019 Express; không tìm thấy script/schedule backup tự động trong workspace) |
| Evidence | Live SQL Server ADMIN catalog (VERIFIED_RUNTIME) + deploy.manifest.json |
| Verification Status | `VERIFIED_RUNTIME` |
### DB-CATALOG — `Shop_CatalogDb`

| Thuộc tính | Nội dung |
|---|---|
| Database Name | `Shop_CatalogDb` |
| Owner Service | `ProductService` (`SVC-PRODUCT`) |
| DBMS | Microsoft SQL Server (Express Edition (64-bit)) |
| DBMS Version | `15.0.2000.5` (Compat: `150`, Collation: `SQL_Latin1_General_CP1_CI_AS`) |
| Database Provider | Microsoft.Data.SqlClient 6.1.4 + Dapper 2.1.66 (Zero Inline T-SQL / 100% Stored Procedures) |
| Schema | `cat, dbo, sec` (3 schemas) |
| DbContext | `CatalogDbContext (Dapper SqlConnection Factory)` |
| Migration Version | V6.4 (deploy.manifest.json + SQL/Table/01..13 + SQL/Func/02..08) |
| Table Count | **17** |
| Column Count | **171** |
| Index Count | **33** |
| Foreign Key Count | **21** (PK: 17, UQ: 1, CHECK: 2, DEFAULT: 55) |
| Programmability | Stored Procedures: **31** · Views: **0** · Functions: **3** · Triggers: **0** · TVPs: **0** · RLS: **1** |
| Data Classification | Internal / Public Catalog |
| Multi-Tenancy | Shared Database / Shared Schema (OrganizationId discriminator) + Fail-Open RLS on cat.Products |
| Criticality | Tier-1 (High) |
| Backup Strategy | UNKNOWN / NOT CONFIGURED (Recovery Model = SIMPLE trên SQL Server 2019 Express; không tìm thấy script/schedule backup tự động trong workspace) |
| Evidence | Live SQL Server ADMIN catalog (VERIFIED_RUNTIME) + deploy.manifest.json |
| Verification Status | `VERIFIED_RUNTIME` |
### DB-INVENTORY — `Shop_InventoryDb`

| Thuộc tính | Nội dung |
|---|---|
| Database Name | `Shop_InventoryDb` |
| Owner Service | `InventoryService` (`SVC-INVENTORY`) |
| DBMS | Microsoft SQL Server (Express Edition (64-bit)) |
| DBMS Version | `15.0.2000.5` (Compat: `150`, Collation: `SQL_Latin1_General_CP1_CI_AS`) |
| Database Provider | Microsoft.Data.SqlClient 6.1.4 + Dapper 2.1.66 (Zero Inline T-SQL / 100% Stored Procedures) |
| Schema | `dbo, inv, msg` (3 schemas) |
| DbContext | `InventoryDbContext (Dapper SqlConnection Factory)` |
| Migration Version | V6.4 (deploy.manifest.json + SQL/Table/01..13 + SQL/Func/02..08) |
| Table Count | **25** |
| Column Count | **427** |
| Index Count | **64** |
| Foreign Key Count | **43** (PK: 25, UQ: 5, CHECK: 18, DEFAULT: 76) |
| Programmability | Stored Procedures: **38** · Views: **2** · Functions: **1** · Triggers: **0** · TVPs: **2** · RLS: **0** |
| Data Classification | Internal / Financial-Operational |
| Multi-Tenancy | Shared Database / Shared Schema (OrganizationId discriminator) |
| Criticality | Tier-0 (Critical) |
| Backup Strategy | UNKNOWN / NOT CONFIGURED (Recovery Model = SIMPLE trên SQL Server 2019 Express; không tìm thấy script/schedule backup tự động trong workspace) |
| Evidence | Live SQL Server ADMIN catalog (VERIFIED_RUNTIME) + deploy.manifest.json |
| Verification Status | `VERIFIED_RUNTIME` |
### DB-ORDER — `Shop_OrderDb`

| Thuộc tính | Nội dung |
|---|---|
| Database Name | `Shop_OrderDb` |
| Owner Service | `OrderService` (`SVC-ORDER`) |
| DBMS | Microsoft SQL Server (Express Edition (64-bit)) |
| DBMS Version | `15.0.2000.5` (Compat: `150`, Collation: `SQL_Latin1_General_CP1_CI_AS`) |
| Database Provider | Microsoft.Data.SqlClient 6.1.4 + Dapper 2.1.66 (Zero Inline T-SQL / 100% Stored Procedures) |
| Schema | `dbo, msg, ord` (3 schemas) |
| DbContext | `OrderDbContext (Dapper SqlConnection Factory)` |
| Migration Version | V6.4 (deploy.manifest.json + SQL/Table/01..13 + SQL/Func/02..08) |
| Table Count | **14** |
| Column Count | **182** |
| Index Count | **30** |
| Foreign Key Count | **16** (PK: 14, UQ: 10, CHECK: 8, DEFAULT: 56) |
| Programmability | Stored Procedures: **23** · Views: **0** · Functions: **0** · Triggers: **0** · TVPs: **3** · RLS: **0** |
| Data Classification | Confidential / Financial & PII |
| Multi-Tenancy | Shared Database / Shared Schema (OrganizationId discriminator) |
| Criticality | Tier-0 (Critical) |
| Backup Strategy | UNKNOWN / NOT CONFIGURED (Recovery Model = SIMPLE trên SQL Server 2019 Express; không tìm thấy script/schedule backup tự động trong workspace) |
| Evidence | Live SQL Server ADMIN catalog (VERIFIED_RUNTIME) + deploy.manifest.json |
| Verification Status | `VERIFIED_RUNTIME` |
### DB-PURCHASE — `Shop_PurchaseDb`

| Thuộc tính | Nội dung |
|---|---|
| Database Name | `Shop_PurchaseDb` |
| Owner Service | `PurchaseService` (`SVC-PURCHASE`) |
| DBMS | Microsoft SQL Server (Express Edition (64-bit)) |
| DBMS Version | `15.0.2000.5` (Compat: `150`, Collation: `SQL_Latin1_General_CP1_CI_AS`) |
| Database Provider | Microsoft.Data.SqlClient 6.1.4 + Dapper 2.1.66 (Zero Inline T-SQL / 100% Stored Procedures) |
| Schema | `dbo, pur` (2 schemas) |
| DbContext | `PurchaseDbContext (Dapper SqlConnection Factory)` |
| Migration Version | V6.4 (deploy.manifest.json + SQL/Table/01..13 + SQL/Func/02..08) |
| Table Count | **6** |
| Column Count | **71** |
| Index Count | **10** |
| Foreign Key Count | **5** (PK: 6, UQ: 3, CHECK: 1, DEFAULT: 24) |
| Programmability | Stored Procedures: **13** · Views: **0** · Functions: **0** · Triggers: **0** · TVPs: **2** · RLS: **0** |
| Data Classification | Confidential / Financial & Partner Data |
| Multi-Tenancy | Shared Database / Shared Schema (OrganizationId discriminator) |
| Criticality | Tier-1 (High) |
| Backup Strategy | UNKNOWN / NOT CONFIGURED (Recovery Model = SIMPLE trên SQL Server 2019 Express; không tìm thấy script/schedule backup tự động trong workspace) |
| Evidence | Live SQL Server ADMIN catalog (VERIFIED_RUNTIME) + deploy.manifest.json |
| Verification Status | `VERIFIED_RUNTIME` |
### DB-CRM — `Shop_CrmDb`

| Thuộc tính | Nội dung |
|---|---|
| Database Name | `Shop_CrmDb` |
| Owner Service | `CrmService` (`SVC-CRM`) |
| DBMS | Microsoft SQL Server (Express Edition (64-bit)) |
| DBMS Version | `15.0.2000.5` (Compat: `150`, Collation: `SQL_Latin1_General_CP1_CI_AS`) |
| Database Provider | Microsoft.Data.SqlClient 6.1.4 + Dapper 2.1.66 (Zero Inline T-SQL / 100% Stored Procedures) |
| Schema | `crm, dbo, msg` (3 schemas) |
| DbContext | `CrmDbContext (Dapper SqlConnection Factory)` |
| Migration Version | V6.4 (deploy.manifest.json + SQL/Table/01..13 + SQL/Func/02..08) |
| Table Count | **8** |
| Column Count | **70** |
| Index Count | **14** |
| Foreign Key Count | **5** (PK: 8, UQ: 4, CHECK: 2, DEFAULT: 24) |
| Programmability | Stored Procedures: **14** · Views: **0** · Functions: **0** · Triggers: **0** · TVPs: **0** · RLS: **0** |
| Data Classification | Confidential / PII & Financial |
| Multi-Tenancy | Shared Database / Shared Schema (OrganizationId discriminator) |
| Criticality | Tier-1 (High) |
| Backup Strategy | UNKNOWN / NOT CONFIGURED (Recovery Model = SIMPLE trên SQL Server 2019 Express; không tìm thấy script/schedule backup tự động trong workspace) |
| Evidence | Live SQL Server ADMIN catalog (VERIFIED_RUNTIME) + deploy.manifest.json |
| Verification Status | `VERIFIED_RUNTIME` |
### DB-PLATFORM — `Shop_PlatformDb`

| Thuộc tính | Nội dung |
|---|---|
| Database Name | `Shop_PlatformDb` |
| Owner Service | `PlatformService` (`SVC-PLATFORM`) |
| DBMS | Microsoft SQL Server (Express Edition (64-bit)) |
| DBMS Version | `15.0.2000.5` (Compat: `150`, Collation: `SQL_Latin1_General_CP1_CI_AS`) |
| Database Provider | Microsoft.Data.SqlClient 6.1.4 + Dapper 2.1.66 (Zero Inline T-SQL / 100% Stored Procedures) |
| Schema | `dbo, fil, msg, ntf, sub, wf` (6 schemas) |
| DbContext | `PlatformDbContext (Dapper SqlConnection Factory)` |
| Migration Version | V6.4 (deploy.manifest.json + SQL/Table/01..13 + SQL/Func/02..08) |
| Table Count | **8** |
| Column Count | **88** |
| Index Count | **14** |
| Foreign Key Count | **3** (PK: 8, UQ: 3, CHECK: 0, DEFAULT: 48) |
| Programmability | Stored Procedures: **14** · Views: **0** · Functions: **0** · Triggers: **0** · TVPs: **0** · RLS: **0** |
| Data Classification | Internal / SaaS Operations |
| Multi-Tenancy | Shared Database / Shared Schema (OrganizationId discriminator) |
| Criticality | Tier-2 (Medium) |
| Backup Strategy | UNKNOWN / NOT CONFIGURED (Recovery Model = SIMPLE trên SQL Server 2019 Express; không tìm thấy script/schedule backup tự động trong workspace) |
| Evidence | Live SQL Server ADMIN catalog (VERIFIED_RUNTIME) + deploy.manifest.json |
| Verification Status | `VERIFIED_RUNTIME` |
### DB-ACCOUNTING — `Shop_AccountingDb`

| Thuộc tính | Nội dung |
|---|---|
| Database Name | `Shop_AccountingDb` |
| Owner Service | `AccountingService` (`SVC-ACCOUNTING`) |
| DBMS | Microsoft SQL Server (Express Edition (64-bit)) |
| DBMS Version | `15.0.2000.5` (Compat: `150`, Collation: `SQL_Latin1_General_CP1_CI_AS`) |
| Database Provider | Microsoft.Data.SqlClient 6.1.4 + Dapper 2.1.66 (Zero Inline T-SQL / 100% Stored Procedures) |
| Schema | `acc, dbo, msg` (3 schemas) |
| DbContext | `AccountingDbContext (Dapper SqlConnection Factory)` |
| Migration Version | V6.4 (deploy.manifest.json + SQL/Table/01..13 + SQL/Func/02..08) |
| Table Count | **4** |
| Column Count | **28** |
| Index Count | **9** |
| Foreign Key Count | **2** (PK: 4, UQ: 2, CHECK: 2, DEFAULT: 11) |
| Programmability | Stored Procedures: **7** · Views: **0** · Functions: **0** · Triggers: **0** · TVPs: **1** · RLS: **0** |
| Data Classification | Restricted / Financial Regulatory |
| Multi-Tenancy | Shared Database / Shared Schema (OrganizationId discriminator) |
| Criticality | Tier-0 (Critical) |
| Backup Strategy | UNKNOWN / NOT CONFIGURED (Recovery Model = SIMPLE trên SQL Server 2019 Express; không tìm thấy script/schedule backup tự động trong workspace) |
| Evidence | Live SQL Server ADMIN catalog (VERIFIED_RUNTIME) + deploy.manifest.json |
| Verification Status | `VERIFIED_RUNTIME` |
### DB-QA — `Shop_QaDb`

| Thuộc tính | Nội dung |
|---|---|
| Database Name | `Shop_QaDb` |
| Owner Service | `ERP.QA (Api + Worker)` (`SVC-QA-PLATFORM`) |
| DBMS | Microsoft SQL Server (NOT_VERIFIED) |
| DBMS Version | `NOT_VERIFIED (Defined for SQL Server 2022 in QA/deployment/docker-compose.qa.yml; local defaults to JsonFile)` (Compat: `None`, Collation: `NOT_VERIFIED (SQL Server default)`) |
| Database Provider | Microsoft.Data.SqlClient 6.1.4 + Dapper 2.1.66 (Zero Inline T-SQL / 100% Stored Procedures) |
| Schema | `aud, qac, qad, qae, qaf, qag, qar, qat` (8 schemas) |
| DbContext | `SqlQaStoredProcedureClient / JsonFileQaRepository` |
| Migration Version | Migration 01+02 (QA/sql/migrations & procedures) |
| Table Count | **15** |
| Column Count | **160** |
| Index Count | **30** |
| Foreign Key Count | **8** (PK: 15, UQ: 8, CHECK: 0, DEFAULT: 70) |
| Programmability | Stored Procedures: **7** · Views: **0** · Functions: **0** · Triggers: **1** · TVPs: **0** · RLS: **0** |
| Data Classification | Internal / QA Engineering |
| Multi-Tenancy | Single-Tenant / Platform-Scoped (Isolated QA) |
| Criticality | Tier-2 (Support/Governance) |
| Backup Strategy | UNKNOWN / NOT CONFIGURED (Recovery Model = SIMPLE trên SQL Server 2019 Express; không tìm thấy script/schedule backup tự động trong workspace) |
| Evidence | QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql & 02_Shop_QaDb_StoredProcedures.sql (VERIFIED_MIGRATION) |
| Verification Status | `VERIFIED_MIGRATION` |
