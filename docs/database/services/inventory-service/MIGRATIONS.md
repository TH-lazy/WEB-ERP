# InventoryService — 30-33. Migrations, Seed Data, Performance & Backup

## 30. Migration & Schema Versioning
- **Phiên bản hiện hành:** V6.4 (deploy.manifest.json + SQL/Table/01..13 + SQL/Func/02..08)
- **Các file SQL chính liên quan:**
- `SQL/Table/InventoryDb_01_Tables.sql`
- `SQL/Table/04_V4_Workflows_Serial_Fefo_Reports.sql`
- `SQL/Table/05_V5_Events_Cogs_SupplierAp_Rls.sql`
- `SQL/Table/12_V6_Strict_Tenant_Industry_Isolation.sql`
- `SQL/Table/13_V6_MasterData_Business_Enrichment.sql`
- `SQL/Func/05_Inventory_Api_Queries.sql`
- `SQL/Func/06_InventoryReceipt_Procedures.sql`
- **Cơ chế triển khai:** `scripts/deploy-sql-and-seed.ps1` theo dõi SHA-256 tại `.deploy-state.json` (rerunnable idempotent scripts).

## 31. Seed Data
- Nạp dữ liệu mẫu đa ngành (8 cửa hàng) qua `SQL/Table/Dữ liệu mẫu/00_MultiIndustry_Seed_AllDb.sql`, `02_Scraped_Catalog_Seed.sql` và các khối `MERGE`/`IF NOT EXISTS` trong script V1–V6.

## 32. Performance (Static Analysis)
- **Dung lượng Runtime:** Data `200.00 MB`, Log `456.00 MB`.
- **Tổng số Index:** 64 indexes; sử dụng Dapper + SP + TVP (`2` TVPs) + `QueryMultipleAsync`.
- **Lưu ý:** Chưa có Execution Plan / DMV Wait Stats thực tế (đánh dấu `Static Analysis / Performance Risk Candidate`).

## 33. Backup and Recovery
- **Recovery Model hiện tại:** `SIMPLE` (`VERIFIED_RUNTIME`).
- **Backup Strategy:** UNKNOWN / NOT CONFIGURED (Recovery Model = SIMPLE trên SQL Server 2019 Express; không tìm thấy script/schedule backup tự động trong workspace)
