# ERP.QA (Api + Worker) — 30-33. Migrations, Seed Data, Performance & Backup

## 30. Migration & Schema Versioning
- **Phiên bản hiện hành:** Migration 01+02 (QA/sql/migrations & procedures)
- **Các file SQL chính liên quan:**
- `QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql`
- `QA/sql/procedures/02_Shop_QaDb_StoredProcedures.sql`
- **Cơ chế triển khai:** `scripts/deploy-sql-and-seed.ps1` theo dõi SHA-256 tại `.deploy-state.json` (rerunnable idempotent scripts).

## 31. Seed Data
- Nạp dữ liệu mẫu đa ngành (8 cửa hàng) qua `SQL/Table/Dữ liệu mẫu/00_MultiIndustry_Seed_AllDb.sql`, `02_Scraped_Catalog_Seed.sql` và các khối `MERGE`/`IF NOT EXISTS` trong script V1–V6.

## 32. Performance (Static Analysis)
- **Dung lượng Runtime:** Data `0.00 MB`, Log `0.00 MB`.
- **Tổng số Index:** 30 indexes; sử dụng Dapper + SP + TVP (`0` TVPs) + `QueryMultipleAsync`.
- **Lưu ý:** Chưa có Execution Plan / DMV Wait Stats thực tế (đánh dấu `Static Analysis / Performance Risk Candidate`).

## 33. Backup and Recovery
- **Recovery Model hiện tại:** `NOT_VERIFIED` (`VERIFIED_MIGRATION`).
- **Backup Strategy:** UNKNOWN / NOT CONFIGURED (Recovery Model = SIMPLE trên SQL Server 2019 Express; không tìm thấy script/schedule backup tự động trong workspace)
