# TEST EXECUTION LOG — ERP ELITE V6.2 QA AUDIT

> **Audit Run Date**: `2026-11-27` (UTC+7)  
> **QA Workspace**: `<repo-root>`  
> **Production Code Modified**: **0 files** (Strict Audit Mode)  
> **Real Database Writes**: **0 rows** (Strict Read-Only on `ADMIN`)

---

## 1. Bảng Nhật Ký Thực Thi Các Bộ Kiểm Thử (Chronological Log)

| # | Timestamp | Test Run ID / Suite | Command Executed | Scope | Total | Passed | Failed | Blocked | Evidence Artifact |
| :-: | :--- | :--- | :--- | :--- | :-: | :-: | :-: | :-: | :--- |
| 1 | `2026-11-27 21:33` | **Existing Solution Build & Unit Suite** | `dotnet build API/ERP_ELITE.sln -c Release` & `dotnet test API/TESTS/ERP.UnitTests/ERP.UnitTests.csproj` | 12 .NET projects + 74 existing xUnit tests (Note: 16/74 flagged as fake/mirror tests in `BUG-QA-01`) | 74 | 74 | 0 | 0 | Console verified (`0 warnings, 0 errors`, 2.44s) |
| 2 | `2026-11-27 21:33` | **Project Verify Gate + WEB ESLint** | `scripts/verify-project.ps1 -Quick` & `WEB: npm run lint` | Pure-ASCII scripts, Manifest integrity, Port 5100 consistency, Zero Inline T-SQL, ESLint | 5 | 5 | 0 | 0 | Console verified (0 ESLint errors) |
| 3 | `2026-11-27 21:38` | **SQL Read-Only Integrity Audit (`ADMIN`)** | `sqlcmd -S ADMIN -E -f 65001 -i QA/automation/sql/readonly_integrity_audit.sql` | 9 `Shop_*` DBs, 123 tables, 193 SPs, GL invariants, Inventory balances, Outbox, Password hashes, RLS | 8 | 5 | 3 | 0 | [sql_readonly_integrity_audit.txt](./QA/reports/sql_readonly_integrity_audit.txt), [sql_deployed_sps.txt](./QA/reports/sql_deployed_sps.txt) |
| 4 | `2026-11-27 21:42` | **Independent .NET QA Audit Suite (`ERP.QaAuditTests`)** | `dotnet test QA/automation/dotnet/ERP.QaAuditTests/ERP.QaAuditTests.csproj -c Release --logger trx` | 7 Financial Oracle tests + 10 Real Security/Controller/Handler tests + 6 Contract/Architecture tests (**15 real bugs reproduced on production assemblies!**) | 23 | 23* | 0* | 0 | [qa_audit_dotnet_results.trx](./QA/reports/qa_audit_dotnet_results.trx), [qa_audit_dotnet_output.txt](./QA/reports/qa_audit_dotnet_output.txt) |
| 5 | `2026-11-27 21:42` | **16-Port Web / PWA / Header / DoS Audit** | `node QA/automation/e2e/playwright-16ports-audit.mjs` | Live `multi-port-web-server.mjs` (`:5001–5008`, `:6001–6008`), PWA manifest/sw.js, OWASP headers, URI DoS probe | 22 | 19 | 2 | 1 | [web_16ports_audit_report.json](./QA/reports/web_16ports_audit_report.json), [web_16ports_audit_output.txt](./QA/reports/web_16ports_audit_output.txt) |
| 6 | `2026-11-27 21:44` | **Live Isolated `ApiGateway` Security Probe (`:5199`)** | `node QA/automation/e2e/gateway-live-security-probe.mjs` | Live `ApiGateway.dll` on `:5199`: `/health`, OWASP headers, `/metrics`, 3 `/events` blocks, 16MB `Content-Length`, 16MB `Transfer-Encoding: chunked`, 22× `/api/auth/login` rate limit | 8 | 7 | 1 | 0 | [gateway_live_security_probe.json](./QA/reports/gateway_live_security_probe.json), [gateway_live_security_probe.txt](./QA/reports/gateway_live_security_probe.txt) |
| 7 | `2026-11-27` | **Isolated SQL SP Write & Concurrency Suite** | `QA/automation/sql/isolated_sp_and_concurrency_suite.sql` | Write SPs, RowVersion conflicts, Locking, Trigger, RLS write verification | 25 | 0 | 0 | 25 | **BLOCKED**: Docker daemon stopped; shared `ADMIN` DB protected from writes |
| 8 | `2026-11-27` | **Playwright Chromium Visual & Full UI E2E** | `playwright-16ports-audit.mjs` (browser section) | 8 Storefronts + 8 Admins + Handheld PWA visual/responsive/console/network | 16 | 0 | 0 | 16 | **BLOCKED**: `playwright` package not installed in local `node_modules` & backend offline |
| 9 | `2026-11-27` | **k6 Performance, Oversell & Chaos Resilience** | `QA/automation/perf/k6-erp-enterprise-suite.js` | Smoke, Baseline, Load, Stress, Spike, 50-VU Anti-Oversell, Redis/RabbitMQ/SQL fault injection | 6 | 0 | 0 | 6 | **BLOCKED**: `k6` CLI not installed; Docker/Redis/RabbitMQ/Meilisearch offline |

> *Lưu ý quan trọng về Suite #4 (`ERP.QaAuditTests`): 23/23 xUnit test chạy xanh vì **15/23 test là test tái hiện lỗi (Bug Reproduction Tests)** xác nhận hành vi lỗi hiện tại tồn tại trong mã nguồn production (`FIN02–05, FIN07, SEC01–09, CONTRACT03–05`), và **8/23 test là kiểm chứng tính đúng đắn** (`FIN01, FIN06, SEC10, CONTRACT01, CONTRACT02, CONTRACT06`). Khi lập trình viên sửa lỗi, 15 test tái hiện lỗi sẽ được đảo assertion thành regression test chặn tái phát!*

---

## 2. Danh Sách Blocker Môi Trường Đã Ghi Nhận

| Blocker ID | Nguyên nhân gốc | Phạm vi kiểm thử bị ảnh hưởng | Điều kiện gỡ Blocker |
| :--- | :--- | :--- | :--- |
| `BLK-ENV-01` | Docker Desktop daemon đang tắt (`npipe:////./pipe/dockerDesktopLinuxEngine`) | Testcontainers, Docker Compose full stack, Redis, RabbitMQ, Meilisearch, Chaos/Fault Injection | Khởi động Docker Desktop và chạy `docker compose -f docker-compose.qa.yml up -d` |
| `BLK-ENV-02` | SQL Server `ADMIN` chứa 9 DB có dữ liệu sẵn (phải bảo vệ read-only); instance trống `ADMIN\MSSQLSERVER25` chưa được phê duyệt tạo DB QA | Toàn bộ write/destructive SQL SP tests, live API E2E, Concurrency SQL tests | Phê duyệt cấp phát DB QA cô lập (Docker SQL 2022 hoặc `ADMIN\MSSQLSERVER25`) |
| `BLK-ENV-03` | `playwright` chưa cài trong `node_modules` và `k6` chưa cài trên host | Headless Chromium E2E/Visual regression trên 16 cổng & k6 p50/p95/p99 benchmark | `npm i -D @playwright/test && npx playwright install chromium` và cài `k6` |
