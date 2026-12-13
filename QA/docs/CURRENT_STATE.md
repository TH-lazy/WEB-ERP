# CURRENT STATE — ERP ELITE V6.2 (Phase 0 Discovery Baseline)

> **Verified Date**: 2026-11-27  
> **Workspace**: `<repo-root>`  
> **Method**: Direct source scan (`API/`, `WEB/`, `SQL/`, `scripts/`, `tests/`) + read-only SQL catalog query against protected shared SQL instance + build/test execution. Zero production code modified.

## 1. Baseline vs Verified Reality

| Metric | V6.2 Dossier Reference | Verified Actual (2026-11-27) | Variance |
| :--- | :---: | :---: | :--- |
| .NET Projects (`API/ERP_ELITE.sln`) | 12 | **12** (10 services + `ERP.BuildingBlocks` + `ERP.UnitTests`) | Match (Release build: 0 warnings, 0 errors) |
| Runtime Services | 10 | **10** (`ApiGateway :5100`, `Identity :5101`, `Product :5102`, `Order :5103`, `Purchase :5104`, `Crm :5105`, `Settings :5106`, `Platform :5107`, `Accounting :5108`, `Inventory :5165`) | Match |
| REST Business Endpoints | 161 | **168** across 17 controller files (22 classes) + 10 `/health`, `/metrics`, `/.well-known/jwks.json` | **+7** (`PricingController` +6, `CategoriesController` +1) |
| SQL Databases (`Shop_*`) | 9 | **9** deployed on protected shared SQL instance | Match |
| SQL Tables | 140 | **123** deployed (`142` `CREATE TABLE` across 45 `.sql` files incl. legacy) | **-17** deployed vs dossier |
| Stored Procedures | 184 | **193** deployed (`195` in scripts; incl. SSMS diagram SPs in `Shop_CatalogDb`) | **+9** |
| IAM Permissions / Organizations | 56 / 11 | **56** permissions / **11** organizations (8 stores + 3 legacy) / **19** PBKDF2 users | Match |
| Frontend (`WEB/src`) | 51 `.jsx`, 16 ports + PWA | **54** `.jsx`, **16** `.js`, 11 API services, 39 routes, 16-port static server, PWA | **+3** `.jsx` |
| Catalog Products / Inventory Rows | 43,235 / 75,770 | **43,235** products (`34,849` active) / **55,675** inventory balance rows | **-20,095** inventory rows (after V6.3 cross-industry cleanup) |
| Existing Unit Tests (`ERP.UnitTests`) | 69 | **74/74 Passed** — **16/74 (21.6%) are fake/mirror tests not testing production code** | **+5 tests**, critical quality flaw |

## 2. Environment Readiness on Host
- **Available**: `.NET 8/9/10 SDK`, `Node v26.13.1`, `sqlcmd`, `Shared SQL Server` (protected real DB — read-only), `SQL Server <ISOLATED_SQL_INSTANCE>` (empty instance — candidate isolated `Shop_QaDb` host).
- **Unavailable / Stopped**: Docker Desktop daemon offline, Redis `:6379` stopped, RabbitMQ `:5672/:15672` stopped, Meilisearch `:7700` stopped, `k6` CLI not in PATH, Playwright Chromium package not in local `node_modules`.

## 3. Reusable Assets Identified
- `API/INFRASTRUCTURE/ERP.BuildingBlocks/`: `ApiResponse<T>`, `PagedResult<T>`, `CorrelationIdMiddleware`, `GlobalExceptionMiddleware`, `HmacSignatureHelper`, `FormulaPricingEngine` (as reference contract — QA Financial Oracle remains independent!).
- `deploy.manifest.json` & `scripts/verify-project.ps1`: Deployment manifest and Zero Inline T-SQL enforcement pattern.
- `QA/automation/dotnet/ERP.QaAuditTests`: 23 real financial, security, and contract audit tests already operational.
- `WEB/src/styles/global.css`: Design token aesthetics (Enterprise Slate / Pure Light) adapted for `QA/web/`.
