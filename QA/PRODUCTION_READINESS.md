# PRODUCTION READINESS REPORT — ERP ELITE V6.2

> **Audit Date**: `2026-11-27`  
> **Prepared By**: Independent Enterprise QA Engineering & Audit Team  
> **Target System**: ERP ELITE V6.2 / V6.3 (`<repo-root>`)

---

## 1. Kết Luận Điều Hành (Executive Go / No-Go Verdict)

# 🔴 VERDICT: **NO-GO** (KHÔNG ĐẠT ĐIỀU KIỆN TRIỂN KHAI PRODUCTION)

Hệ thống **ERP ELITE V6.2** sở hữu nền tảng kiến trúc Microservices kỷ luật cao (12 project .NET 8 sạch warning, 100% Stored Procedures không Inline T-SQL, 0 SA password leak, 19/19 user đã chuẩn hóa PBKDF2, Gateway có OWASP headers/Rate Limiting/chặn `/events`).

**TUY NHIÊN**, cuộc kiểm toán độc lập đã **tái hiện và xác nhận 39 lỗi/khiếm khuyết**, trong đó có **6 lỗi `Blocker`** và **13 lỗi `Critical`** tác động trực tiếp đến **tiền, thuế VAT, sổ cái kế toán, cô lập đa tổ chức (Multi-Tenant), đặc quyền `SYS_ADMIN`, tồn kho, mất dữ liệu kiểm kho PWA và khả năng sập toàn bộ 16 cổng web chỉ bằng 1 gói tin**. Đồng thời, các luồng chịu tải (k6), E2E trình duyệt (Playwright), SQL concurrency ghi thực tế và phục hồi thảm họa (Redis/RabbitMQ/Meilisearch) **chưa được kiểm chứng** do thiếu môi trường QA cô lập.

Theo tiêu chuẩn Production Readiness bắt buộc: **KHÔNG THỂ ĐƯA RA KẾT LUẬN GO hoặc CONDITIONAL GO** khi còn bất kỳ lỗi `Blocker`/`Critical` nào ảnh hưởng đến tiền, bảo mật, tồn kho hoặc dữ liệu.

---

## 2. Bảng Tổng Hợp Chỉ Số Kiểm Thử & Độ Phủ (Coverage Summary)

### 2.1. Tổng hợp Thực thi Kiểm thử (Test Execution Summary)

| Phân loại | Số lượng | Ghi chú minh bạch |
| :--- | :-: | :--- |
| **Tổng Test Case / Probe đã thiết kế & theo dõi** | **187** | Gồm Existing Unit (74), Verify/Lint (5), SQL RO (8), Independent QA Audit (23), 16-Port Web (22), Live Gateway (8), Isolated SQL Write (25), Browser E2E (16), k6 Perf/Chaos (6) |
| **Passed (Xác minh đạt chuẩn độc lập)** | **113*** | Gồm 58 real existing unit tests + 5 verify/lint + 5 SQL RO + 8 QA oracle/contract checks + 19 web port/PWA checks + 7 live Gateway checks (+ 16 existing fake/mirror tests được gắn cờ riêng) |
| **Failed / Defects Confirmed (Tái hiện lỗi thực tế)** | **21** | 15 bug-repro assertions xác nhận lỗi trong `ERP.QaAuditTests` + 3 SQL RO fails (`AvgCost=0`/Pending Outbox/Null `UnitCostSnapshot`/RLS) + 2 Web fails (`BUG-WEB-01`, `BUG-WEB-02`) + 1 Gateway fail (`BUG-GW-01`) |
| **Blocked (Thiếu môi trường QA cô lập / công cụ)** | **47** | 25 Isolated SQL write/concurrency + 16 Playwright Chromium + 6 k6 Perf/Chaos (xem `BLK-ENV-01..03`) |
| **Not Run (UAT)** | **6** | Chờ khắc phục P0 & dựng môi trường Staging/QA |
| **Not Applicable** | **0** | — |

### 2.2. Độ phủ theo Tầng Hệ thống (Coverage by Layer)

| Tầng kiểm thử | Phạm vi kiểm kê | Độ phủ thiết kế & Audit | Độ phủ thực thi Live E2E | Đánh giá |
| :--- | :--- | :-: | :-: | :--- |
| **Requirements** | 22 nhóm yêu cầu (`REQUIREMENT_MATRIX.md`) | **100%** | ~27% | 6 yêu cầu nghiệp vụ còn mơ hồ cần BA chốt (SLA, kỳ kế toán, chuẩn làm tròn VND, thời điểm ghi COGS) |
| **API Endpoints** | **168** business + **21** operational | **100%** cataloged | **38%** (Gateway live + real controller/handler audit; 62% blocked trên live DB) | Phát hiện lỗ hổng BOLA/AuthZ trên 7/9 services |
| **Stored Procedures** | **193** deployed SPs (9 DBs) | **100%** đối chiếu tồn tại (`CONTRACT06`) + **26** SP trọng yếu audit sâu | **Read-Only 100%** (9 DBs) / **Write 0%** (Blocked) | Phát hiện lỗi locking (`UPDLOCK` ngoài TX), thiếu sổ thẻ kho ở `usp_Issue`, sai hạch toán trả hàng |
| **UI / 16 Ports / PWA** | 8 Storefronts + 8 Admins + Handheld PWA | **100%** route & port inventory | **100%** HTTP/PWA/DoS probe / **0%** Chromium Visual | Tái hiện 1-request DoS sập 16 cổng, vỡ Formula POS checkout, fake Handheld sync |
| **Business Flows** | 14 chuỗi nghiệp vụ đa bước | **100%** | **Code/Oracle Audited** / Live Multi-Service `BLOCKED` | 11/14 chuỗi có lỗi nghiêm trọng đã xác nhận |
| **Code Coverage** | `ERP.UnitTests` | Chưa đo bằng Coverlet/ReportGenerator | N/A | Cảnh báo: **21.6% (`16/74`) unit test hiện có là fake/mirror test** |

---

## 3. Tóm Tắt Phát Hiện Trọng Yếu Bắt Buộc Khắc Phục Trước Khi Go-Live (P0 Gate)

### 3.1. Nhóm Tài Chính, Thuế & Kế Toán (6 Blocker/Critical/Major P0)
1. **`BUG-FIN-00` (Blocker)**: `POST /api/orders` tin hoàn toàn `UnitPrice`/`LineDiscount`/`OrderDiscountAmount` từ client -> khách mua hàng `0 VND`.
2. **`BUG-FIN-03` & `BUG-FE-01` (Blocker)**: `FormulaPosPage.jsx` gửi chuỗi non-GUID vào `ProductRef`/`VariantRef` (100% HTTP 400) và truyền `TaxRate = 0.10` sang `OrderService` chia thêm 100 -> **thất thu 99% thuế VAT**.
3. **`BUG-FIN-06` (Blocker)**: Split Payment phát nhiều sự kiện `OrderPaid` mang toàn bộ `GrandTotal` -> **nhân đôi Doanh thu/VAT/COGS trên Sổ cái GL và thổi phồng Loyalty**.
4. **`BUG-ACC-02` (Critical)**: `acc.usp_Event_PostOrderReturned` không đảo VAT `3331`, không hoàn nhập giá vốn `156/632`, luôn hạch toán `112`.
5. **`BUG-FIN-01` (Major)** & **`BUG-FIN-04` (Major)** & **`BUG-FIN-07` (Major)**: Chấp nhận `TaxRate` âm giảm 50% tiền đơn; trả tiền trước giao hàng ghi COGS giả `0.72` (trên DB thật `12/12` dòng thiếu `UnitCostSnapshot`); Webhook ghi GL với `OrganizationId = Guid.Empty`, `COGS = 0`, VAT cứng 10%.

### 3.2. Nhóm Bảo Mật & Cô Lập Đa Tổ Chức (11 Critical P0)
1. **`BUG-SEC-06` (Critical)**: `CUSTOMER` gọi trực tiếp `POST /api/InventoryBalance/reserve` & `/release` khóa sạch tồn kho toàn chuỗi; `GET /warehouse/{w}/variant/{v}` ẩn danh lộ giá vốn `AvgCost`.
2. **`BUG-SEC-01` (Critical)** & **`BUG-MT-01..04` (Critical)**: Khách `ISOLATED` spoof `X-Organization-Id` sang cửa hàng khác; Admin/Staff Tenant A thao tác chéo trên Users, Roles, Payments/Refunds, POs, Suppliers, Customers/AR, Products, Inventory Documents/Transfers và Workflows của Tenant B.
3. **`BUG-SEC-02` & `BUG-SEC-03` (Critical)**: Cache-Invalidation Inversion làm quyền đã thu hồi vẫn dùng được trên JWT cũ; mọi endpoint `[Authorize]` trơn bỏ qua hoàn toàn `iam:revoked_sid:{sid}`!
4. **`BUG-SEC-08` (Critical)**: Non-`SYS_ADMIN` có thể gán vai trò `SYS_ADMIN` qua `PUT /api/users/{id}/roles` do truyền `Array.Empty<string>()` vào `EvaluatePrivilegeCeiling`.
5. **`BUG-SEC-04`, `BUG-SEC-05`, `BUG-SEC-09`, `BUG-SEC-10` (Critical)**: Webhook bỏ qua replay check khi thiếu header & không ký timestamp & có dev secret fallback; File Upload Stored XSS qua untrusted `Content-Type`; JWT fallback secret không Fail-Closed ở Production.
6. **`BUG-DB-01` (Major)**: SQL Server RLS chưa từng được gọi `sp_set_session_context` ở runtime (trả toàn bộ `43.235` dòng).

### 3.3. Nhóm Hạ Tầng, Dữ Liệu, Concurrency & Độ Tin Cậy (5 Blocker/Major P0)
1. **`BUG-WEB-01` (Blocker)**: `GET /%E0%A4%A` đánh sập toàn bộ 16 cổng web bằng 1 request ẩn danh (đã tái hiện trực tiếp).
2. **`BUG-PWA-01` (Blocker)**: Handheld PWA Offline Sync là giả lập (`GET getBalances`), làm mất 100% dữ liệu kiểm kho ngoại tuyến.
3. **`BUG-GW-01` (Major)**: `Transfer-Encoding: chunked` vượt rào 15MB của `ApiGateway` gây OOM DoS (đã tái hiện trực tiếp với 16MB).
4. **`BUG-DB-02`, `BUG-DB-05`, `BUG-DIST-01` (Major)**: `inv.usp_Issue` không ghi sổ thẻ kho; `pur.usp_PurchaseOrder_RecordReceipt` đặt `UPDLOCK` ngoài `BEGIN TRAN` (lọt Over-Receiving đồng thời); `OutboxRelayWorker` nuốt lỗi HTTP từ `Crm`/`Accounting`/`Platform` và đánh dấu `Processed` gây mất bút toán GL/Loyalty vĩnh viễn; `InventoryService` kẹt `18` Outbox Pending vì không có worker.

---

## 4. Kết Quả Hiệu Năng, Hạn Chế & Rủi Ro Tồn Đọng

- **Performance Baseline**: **CHƯA ĐO ĐƯỢC (`BLOCKED`)** do `k6` chưa cài và stack cô lập chưa khởi chạy. Không tự đặt SLA — đề xuất đội ngũ phê duyệt ngưỡng mục tiêu sơ bộ (VD: `p95 < 500ms` đọc danh mục, `p95 < 800ms` tạo đơn/reserve, `0%` lỗi 5xx, `0` oversell ở 50 VU đồng thời) rồi chạy [k6-erp-enterprise-suite.js](./QA/automation/perf/k6-erp-enterprise-suite.js).
- **Rủi ro tồn đọng chưa kiểm chứng**:
  1. Hành vi thực tế của Redis/RabbitMQ/Meilisearch khi mất kết nối đột ngột (Chaos / Failover / Recovery RTO-RPO).
  2. Deadlock & tốc độ khóa SQL Server dưới tải ghi thực tế (50–100 kết nối song song).
  3. Tương thích trình duyệt chéo (Chromium/Firefox/WebKit), accessibility (WCAG), và visual regression trên 16 cổng × 5 theme.
  4. Kiểm thử tích hợp Sandbox đối tác thật (VNPay/VietQR/GHN/HĐĐT).

---

## 5. Lộ Trình Đạt Điều Kiện Go-Live (Remediation Roadmap)

1. **Sprint Khẩn cấp 1 — Vá 19 lỗi Blocker/Critical (P0)**: Server-authoritative pricing & VAT, tách sự kiện Split Payment vs Revenue Recognition, sửa hạch toán trả hàng TT200, vá toàn bộ Multi-Tenant BOLA & AuthZ (`TenantContext`, `PermissionAuthorizationHandler`, `JwtBearerEvents` revoked_sid, Privilege Ceiling, Inventory `/reserve`/`AvgCost`, File Upload MIME, Webhook HMAC+Timestamp, Fail-Closed secrets), sửa `FormulaPosPage`, `HandheldScannerPage`, `multi-port-web-server.mjs`, `ApiGateway` chunked body guard.
2. **Sprint Khẩn cấp 2 — Toàn vẹn Dữ liệu, Concurrency & Outbox**: Đưa `UPDLOCK` vào trong `BEGIN TRAN` (`pur.usp_PurchaseOrder_RecordReceipt`), thêm ledger cho `inv.usp_Issue`, khóa MWAC + Idempotency cho `inv.usp_ReceiptPO_Create`, sửa `OutboxRelayWorker` fail-closed + triển khai RabbitMQ consumers thật, nối `sp_set_session_context` cho RLS.
3. **Sprint Kiểm chứng 3 — Full-Stack QA Re-Audit**: Khởi chạy Docker QA stack độc lập, chạy toàn bộ `isolated_sp_and_concurrency_suite.sql`, thay 16 fake tests bằng real tests, chạy Playwright Chromium 16 cổng + `k6-erp-enterprise-suite.js` (6 kịch bản) và cấp chứng nhận **GO** chỉ khi `0` Blocker/Critical mở.
