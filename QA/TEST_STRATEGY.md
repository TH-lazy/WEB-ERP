# TEST STRATEGY — ERP ELITE V6.2

> **Mục tiêu chiến lược**: Xây dựng hệ thống kiểm thử độc lập, tái chạy được (repeatable), có chứng cứ máy đọc được (machine-readable), loại bỏ hoàn toàn "test giả / mirror test" và bảo vệ toàn vẹn tiền – hàng – quyền – dữ liệu trên kiến trúc 10 Microservices.

---

## 1. Tháp Kiểm Thử & Khung Tự Động Hóa (Automation Pyramid)

| Tầng kiểm thử | Công cụ sử dụng | Vị trí mã nguồn QA | Mục tiêu chính |
| :--- | :--- | :--- | :--- |
| **1. Domain, Financial Oracle & Security Unit/Contract** | xUnit (.NET 8), Reflection & Real Middleware Invocation | [QA/automation/dotnet/ERP.QaAuditTests](./QA/automation/dotnet/ERP.QaAuditTests/ERP.QaAuditTests.csproj) | Kiểm chứng công thức tài chính bằng Oracle độc lập; gọi trực tiếp class/middleware/controller thật (chống fake mirror tests). |
| **2. Database Integrity & Concurrency** | `sqlcmd` + T-SQL QA Scripts (tách biệt hoàn toàn khỏi `API/`) | [readonly_integrity_audit.sql](./QA/automation/sql/readonly_integrity_audit.sql), [isolated_sp_and_concurrency_suite.sql](./QA/automation/sql/isolated_sp_and_concurrency_suite.sql) | Kiểm chứng toàn vẹn dữ liệu, ràng buộc, TVP, trigger bất biến, RLS `SESSION_CONTEXT`, khóa `UPDLOCK/HOLDLOCK`, `RowVersion`. |
| **3. API Gateway & Microservices Security/Contract** | Node HTTP Probes + xUnit Integration | [gateway-live-security-probe.mjs](./QA/automation/e2e/gateway-live-security-probe.mjs) | Kiểm chứng HTTP thực tế: OWASP headers, `/events` block, `Transfer-Encoding: chunked` DoS, Rate Limit 429, Correlation-Id, AuthN/AuthZ. |
| **4. UI/UX, 16-Port Isolation & PWA E2E** | Playwright + Node 16-Port Harness | [playwright-16ports-audit.mjs](./QA/automation/e2e/playwright-16ports-audit.mjs) | Kiểm chứng 8 Storefronts + 8 Admin Portals, route guard, responsive viewport, PWA manifest/SW, console/network errors, screenshots. |
| **5. Performance, Concurrency & Resilience** | k6 + Controlled Fault Injection | [k6-erp-enterprise-suite.js](./QA/automation/perf/k6-erp-enterprise-suite.js) | Smoke, Baseline, Load, Stress, Spike, Anti-Oversell 50 VU race; đo p50/p95/p99, error rate, DB lock waits, phục hồi sau mất dịch vụ. |

---

## 2. Nguyên Tắc Thiết Kế Kiểm Thử Bắt Buộc

1. **Độc lập Expected Result (Oracle Independence)**: Mọi bài toán tài chính (Voucher Proration, VAT, MWAC, Exact COGS, Double-Entry GL, Loyalty Clawback) được tính lại bằng công thức độc lập theo chuẩn kế toán VAS/TT200, không sao chép hàm của production.
2. **Không dùng Mirror Test**: Phát hiện `16/74` test hiện có trong `API/TESTS/ERP.UnitTests/` chỉ kiểm tra hàm tự copy cục bộ hoặc biến local. Toàn bộ bộ QA mới **bắt buộc** gọi vào assembly/controller/middleware/SP thật.
3. **Truy vết & Dọn dẹp bằng `TestRunId` & `X-Correlation-Id`**:
   - Mỗi lượt chạy sinh `TestRunId` dạng `QA-<TYPE>-<UTC_TIMESTAMP>`.
   - Mọi request HTTP đính kèm header `X-Correlation-Id: <TestRunId>-<CaseId>`.
   - Mọi test ghi DB trên môi trường QA độc lập phải bọc trong `BEGIN TRAN ... ROLLBACK TRAN` hoặc dọn sạch bản ghi mang tag `TestRunId`.
4. **Không Hardcode Secret / Không lộ dữ liệu nhạy cảm**:
   - Đọc token/connection string từ biến môi trường (`QA_BEARER_TOKEN`, `QA_SQL_SERVER`, `ERP_GATEWAY_URL`).
   - Toàn bộ request/response evidence lưu trong `QA/reports/` phải che `Authorization`, `password`, `refreshToken`, `secretBase32`.
5. **Tách biệt SQL QA khỏi Production Code**:
   - Tôn trọng luật `Zero Inline T-SQL` trong `API/**/*.cs` (`Rules.md`).
   - Toàn bộ SQL kiểm chứng QA nằm trong `QA/automation/sql/`, không tác động vào cổng kiểm tra CI của `API/`.
6. **Báo cáo Machine-Readable & Tích hợp CI/CD**:
   - `.NET xUnit` xuất chuẩn `.trx` (`QA/reports/qa_audit_dotnet_results.trx`).
   - E2E & Gateway Probes xuất chuẩn `.json` (`QA/reports/*.json`).
   - SQL Audit xuất chuẩn pipe-delimited text (`QA/reports/sql_readonly_integrity_audit.txt`).
   - Đề xuất tách CI thành 2 tầng: **PR Gate** (Build + Unit + Contract + Security Unit) và **Nightly / Pre-Release Gate** (Docker Compose QA Stack + SQL SP Suite + Playwright 16-Port + k6 Anti-Oversell).

---

## 3. Chiến Lược Xử Lý Blocker & Báo Cáo Trung Thực

- Khi thành phần hạ tầng chưa sẵn sàng (Docker stopped, k6/Redis/RabbitMQ/Meilisearch offline, Playwright Chromium chưa cài local), ca kiểm thử phụ thuộc phải ghi rõ trạng thái **`BLOCKED`** kèm nguyên nhân kỹ thuật và danh sách điều kiện gỡ chặn.
- Tuyệt đối không chuyển `BLOCKED` hoặc `FAIL` thành `PASS`, không dùng `sleep` tùy tiện để che race condition, không tắt validation/auth để vượt test.
