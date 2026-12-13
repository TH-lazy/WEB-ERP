# Verification Log — ERP ELITE

| Timestamp (UTC) | Hoạt động kiểm chứng | Phạm vi | Phương pháp | Kết quả |
|---|---|---|---|---|
| `2026-11-28T17:03:22Z` | Discovery Workspace & Configs | Toàn bộ `<repo-root>` | File scan + đọc `docker-compose.yml`, `deploy.manifest.json`, `.deploy-state.json`, `ci.yml`, `*.csproj`, `appsettings*.json` | Thành công (11 services, 10 DBs, 51 SQL files) |
| `2026-11-28T17:03:22Z` | Read-Only SQL Catalog Extraction | 9 ERP DBs trên máy chủ SQL dùng chung | `extract_runtime_metadata.py` (`SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED; SELECT ... FROM sys.*`) | Thành công 9/9 DB (`VERIFIED_RUNTIME`) |
| `2026-11-28T17:03:22Z` | Read-Only Integrity Audit | 9 ERP DBs trên máy chủ SQL dùng chung | `sqlcmd -S <SQL_SERVER_HOST> -E -C -i QA/automation/sql/readonly_integrity_audit.sql` | Thành công phần 1–8a; phát hiện lỗi drift `cat.ProductAttributeValues` ở dòng 147 (`DRIFT-005`) |
| `2026-11-28T17:03:22Z` | QA Database DDL & SP Static Parse | `Shop_QaDb` | Phân tích `01_Shop_QaDb_Schema_Tables.sql` & `02_Shop_QaDb_StoredProcedures.sql` | Thành công 15 bảng, 160 cột, 8 FK, 7 SP, 1 Trigger (`VERIFIED_MIGRATION`) |
| `2026-11-28T17:03:22Z` | Static C# Codebase Analysis | 12 dự án C# (`API/`, `QA/src/`) | `extract_source_metadata.py` + đọc trực tiếp các `Services/`, `Workers/`, `Program.cs`, `BuildingBlocks/` | Thành công (169 SP calls khớp 100% runtime DB, 0 missing SP) |
