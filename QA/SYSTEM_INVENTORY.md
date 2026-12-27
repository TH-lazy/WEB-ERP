# SYSTEM INVENTORY — ERP ELITE V6.2 (KIỂM KÊ ĐỘC LẬP TỪ MÃ NGUỒN & HẠ TẦNG THỰC TẾ)

> **Ngày kiểm kê**: `2026-11-27`  
> **Workspace**: `<repo-root>`  
> **Phương pháp**: Quét trực tiếp toàn bộ cây mã nguồn `API/`, `SQL/`, `WEB/`, `scripts/`, `tests/`, `.github/workflows/ci.yml`, `deploy.manifest.json`, `docker-compose.yml` và truy vấn **READ-ONLY** trên Shared SQL Server — tuyệt đối không tin mặc định số liệu tài liệu cũ.  
> **Bằng chứng đính kèm**: `QA/reports/sql_readonly_integrity_audit.txt` *(local artifact)*, `QA/reports/sql_deployed_sps.txt` *(local artifact)*

---

## 1. Đối Chiếu Chênh Lệch: Tài Liệu Baseline (`ERP_ELITE_SYSTEM_DOSSIER.md`) vs Thực Tế

| Hạng mục | Tài liệu V6.2 công bố | Thực tế kiểm kê (2026-11-27) | Chênh lệch & Nhận định QA |
| :--- | :---: | :---: | :--- |
| **File C# (`API/`, trừ `bin/obj`)** | `92` | **`95`** | `+3` file (phát sinh module V6.3 Formula Pricing & Category) |
| **Controller files** | `16` | **`17`** | Thêm `PricingController.cs` (6 endpoints) |
| **REST Endpoints nghiệp vụ (`[Http*]`)** | `161` | **`168`** | `+7` endpoints (`PricingController`: 6, `CategoriesController`: +1 `POST /merge`) |
| **File `.sql` trong `SQL/`** | `41` | **`45`** | Thêm 4 script V6 (`09_..`, `10_..`, `11_..`, `12_..`) |
| **Số `CREATE TABLE` trong `SQL/`** | `140` | **`142`** (triển khai thực trên máy chủ SQL dùng chung: **`123`** bảng) | Chênh lệch do một số file cũ trong `SQL/ERM/OLD_version/` không nằm trong `deploy.manifest.json` |
| **Số Stored Procedures** | `184` | **`195`** trong file `.sql` (**`193`** đang tồn tại trên máy chủ SQL dùng chung, gồm vài `dbo.sp_*diagram*`) | Tăng so với baseline do nhóm SP `cat.usp_PriceSchedule_*`, `cat.usp_PricingFormula_*`, `cat.usp_Category_Merge` |
| **File Frontend `.jsx` / `.js`** | `51` `.jsx` | **`54`** `.jsx` + **`16`** `.js` | Thêm `FormulaPosPage.jsx`, `CategoryManagement.jsx`, v.v. |
| **Số quyền IAM (`iam.Permissions`)** | `48` | **`56`** (truy vấn thực tế trên `Shop_IdentityDb`) | `+8` quyền chưa được cập nhật lại vào Dossier |
| **Số tổ chức (`iam.Organizations`)** | `8` cửa hàng | **`11`** bản ghi trên DB (8 cửa hàng đơn ngành + 3 org legacy) | Cần kiểm soát chặt dữ liệu legacy org (`60000000-...`) |
| **Sản phẩm (`cat.Products`)** | `~1.505` | **`43.235`** tổng (`34.849` active, `8.386` inactive) | Khác biệt lớn (gấp ~28x) so với tài liệu |
| **Tồn kho (`inv.InventoryBalances`)** | `1.499` | **`55.675`** bản ghi (`11` dòng có `AvgCost = 0` khi `QtyOnHand > 0`) | Dữ liệu thực tế lớn hơn nhiều, xuất hiện tồn kho giá vốn `0` |
| **Số lượng xUnit Test (`ERP.UnitTests`)** | `69/69` | **`74/74`** (thêm 5 test `FormulaPricingAndCategoryTests`) | **Lưu ý QA**: `16/74` test (`21.6%`) là test giả/mirror không gọi production code! |
| **SQL Server RLS** | *"Đang hoạt động bảo vệ `cat.Products`"* | Policy `is_enabled=1`, nhưng **`0` lời gọi `sp_set_session_context`** trong toàn bộ `API/` | **Lệch nghiêm trọng**: RLS không hoạt động ở runtime vì `SESSION_CONTEXT` luôn `NULL`! |
| **Password Plaintext Fallback** | *"Đã xóa ở mọi môi trường"* | Plaintext đã bỏ, nhưng legacy unsalted SHA-256 vẫn mở ở `Development` | `19/19` user trong DB hiện tại đã ở định dạng `PBKDF2` |
| **Outbox/Inbox Workers** | `OrderService`, `IdentityService` | `InventoryService` ghi `msg.OutboxMessages` (**18 bản ghi Pending tồn đọng**) nhưng **KHÔNG có Outbox Worker** | Sự kiện kho `StockReserved`/`StockCommitted`/`InventoryReceiptCreated` bị kẹt vĩnh viễn |
| **`deploy.manifest.json`** | Nguồn chân lý duy nhất | Khai báo **trùng lặp** `SQL/Table/03_MultiStore_SingleIndustry_Ecosystem.sql` ở dòng 28 và 30 | Cố ý chạy lại sau `02_Scraped_Catalog_Seed.sql`, nhưng dễ gây hiểu nhầm khi audit SHA-256 |

---

## 2. Kiểm Kê Solution & Microservices (`API/ERP_ELITE.sln`)

Tổng cộng **12 `.csproj`** (.NET 8.0, build Release `0 Warning(s), 0 Error(s)`):

| # | Project / Service | Port | Database & Schema | Controllers | Endpoints | Background Workers |
| :-: | :--- | :-: | :--- | :-: | :-: | :--- |
| 1 | `ApiGateway` ([Program.cs](../API/API_GATEWAY/ApiGateway/Program.cs)) | `5100` | *(Stateless Proxy)* | Minimal API | Proxy + `/health` + `/metrics` | — |
| 2 | `IdentityService` ([Program.cs](../API/IDENTITY_SERVICE/IdentityService/IdentityService/Program.cs)) | `5101` | `Shop_IdentityDb` (`iam`, `msg`) | 2 (`Auth`, `IamAdmin`: 3 classes) | **37** (`18 + 19`) | `IdentityOutboxWorker` |
| 3 | `ProductService` ([Program.cs](../API/PRODUCT_SERVICE/ProductService/Program.cs)) | `5102` | `Shop_CatalogDb` (`cat`, `sec`) | 5 (`Products`, `Categories`, `Brands`, `Units`, `Pricing`) | **28** (`13+5+2+2+6`) | *(Không có)* |
| 4 | `OrderService` ([Program.cs](../API/ORDER_SERVICE/OrderService/Program.cs)) | `5103` | `Shop_OrderDb` (`ord`, `msg`) | 2 (`Orders`, `Payments`) | **15** (`12 + 3`) | `OrderExpirationWorker`, `OutboxRelayWorker` |
| 5 | `PurchaseService` ([Program.cs](../API/PURCHASE_SERVICE/PurchaseService/Program.cs)) | `5104` | `Shop_PurchaseDb` (`pur`) | 1 file / 2 classes (`Suppliers`, `PurchaseOrders`) | **13** (`8 + 5`) | *(Không có)* |
| 6 | `CrmService` ([Program.cs](../API/CRM_SERVICE/CrmService/Program.cs)) | `5105` | `Shop_CrmDb` (`crm`, `msg`) | 3 (`Customers`, `Loyalty`, `CrmEvents`) | **14** (`9 + 3 + 2`) | *(Không có)* |
| 7 | `SettingsService` ([Program.cs](../API/SETTINGS_SERVICE/SettingsService/Program.cs)) | `5106` | `Shop_SettingsDb` (`cfg`) | 1 file / 2 classes (`Settings`, `Features`) | **13** (`11 + 2`) | *(Không có)* |
| 8 | `PlatformService` ([Program.cs](../API/PLATFORM_SERVICE/PlatformService/Program.cs)) | `5107` | `Shop_PlatformDb` (`ntf`, `fil`, `sub`, `wf`, `msg`) | 1 file / 4 classes (`Notifications`, `Files`, `Subscriptions`, `Workflows`) | **15** (`4+4+3+4`) | *(Không có)* |
| 9 | `AccountingService` ([Program.cs](../API/ACCOUNTING_SERVICE/AccountingService/Program.cs)) | `5108` | `Shop_AccountingDb` (`acc`, `msg`) | 1 (`Accounting`) | **7** | *(Không có)* |
| 10 | `InventoryService` ([Program.cs](../API/INVENTORY_SERVICE/InventoryService/Program.cs)) | `5165` | `Shop_InventoryDb` (`inv`, `msg`) | 1 (`InventoryBalance`) | **26** | *(Không có — 18 outbox pending)* |
| 11 | `ERP.BuildingBlocks` | Lib | — | — | — | Shared Middleware, AuthZ, Tenancy, Cache, RabbitMQ HTTP, Resilience, Pricing |
| 12 | `ERP.UnitTests` | Test | — | — | 74 xUnit tests | Unit & Security Tests (lưu ý: 16/74 test dạng tautological/mirror) |

**Tổng REST Endpoints nghiệp vụ**: **`168`** (+ `10` endpoint `/health`, `10` endpoint `/metrics`, `1` `/.well-known/jwks.json`).

---

## 3. Kiểm Kê Cơ Sở Dữ Liệu (Triển Khai Thực Tế Trên Shared SQL Server — Read-Only)

| Database | Bảng | Stored Procs | Triggers | Active RLS | TVPs | Ghi chú kiểm kê |
| :--- | :-: | :-: | :-: | :-: | :-: | :--- |
| `Shop_AccountingDb` | 4 | 7 | 0 | 0 | 1 | `acc.JournalLines` có cột sai chính tả `LineNumte`; 3 JE mẫu cân đối (`328.490.000`) |
| `Shop_CatalogDb` | 17 | 31 | 0 | 1 | 0 | RLS `sec.TenantSecurityPolicy` bật nhưng không wire `SESSION_CONTEXT`; `43.235` SP |
| `Shop_CrmDb` | 8 | 14 | 0 | 0 | 0 | `4` khách hàng; 0 overpaid AR |
| `Shop_IdentityDb` | 31 | 47 | 1 | 0 | 4 | Trigger `TR_IAM_AuthAuditLogs_Immutable`; `19` users (100% PBKDF2), `56` perms, `0` MFA |
| `Shop_InventoryDb` | 25 | 38 | 0 | 0 | 2 | `55.675` balances, `13` kho, `11` dòng `AvgCost=0 & QtyOnHand>0`, `18` Outbox Pending |
| `Shop_OrderDb` | 14 | 23 | 0 | 0 | 3 | `7` đơn, `12` dòng hàng — **12/12 dòng `UnitCostSnapshot IS NULL`** |
| `Shop_PlatformDb` | 8 | 14 | 0 | 0 | 0 | `ntf`, `fil`, `sub`, `wf`, `msg` |
| `Shop_PurchaseDb` | 6 | 13 | 0 | 0 | 2 | `11` NCC (0 NULL org), `1` PO, 0 overpaid AP |
| `Shop_SettingsDb` | 10 | 6 | 0 | 0 | 1 | Phân cấp kế thừa 5 tầng + Feature flags |
| **Tổng cộng** | **123** | **193** | **1** | **1** | **13** | 0 Inline T-SQL trong toàn bộ `API/**/*.cs` |

---

## 4. Kiểm Kê Frontend (`WEB/` — React 19 + Vite 8 + PWA)

- **Tổng tệp mã nguồn**: `54` `.jsx`, `16` `.js`, `11` API service modules trong `WEB/src/services/`.
- **Kiến trúc đa cổng** ([multi-port-web-server.mjs](../scripts/multi-port-web-server.mjs)):
  - **8 Storefronts (`:5001`..`:5008`)**: Mobile, PC, Appliance (`ECOSYSTEM_SSO`); Fashion, Footwear, Jewelry, Beauty, F&B (`ISOLATED`).
  - **8 Admin Portals (`:6001`..`:6008`)**: 33 route quản trị chia 4 nhóm `PURCHASE` (3), `MANAGE` (15), `REPORT` (6), `SALES` (9) + `/admin/login`.
  - **Dev Hub (`:5173`)**: Chạy song song cả Storefront và Admin.
  - **Handheld PWA (`/admin/handheld`)**: `manifest.webmanifest` + `sw.js` (Network-First cache fallback). **Phát hiện nghiêm trọng**: nút "Đồng bộ ngay" chỉ gọi `GET getBalances` giả lập, không đẩy dữ liệu kiểm đếm lên server!

---

## 5. Kiểm Kê Hạ Tầng, Công Cụ & Trạng Thái Môi Trường Hiện Tại

| Thành phần | Trạng thái lúc kiểm tra | Phiên bản / Chi tiết | Khả năng kiểm thử an toàn |
| :--- | :--- | :--- | :--- |
| **.NET SDK** | Có sẵn | `8.0.420`, `9.0.102`, `10.0.201`, `10.0.300` | Chạy `dotnet build` & `dotnet test` trực tiếp |
| **Node.js / npm** | Có sẵn | `v26.13.1` / `11.20.0` | Chạy ESLint, Vite build, HTTP/E2E Node scripts |
| **Shared SQL Server** | Đang chạy (`:1433`) | Chứa 9 `Shop_*` DB dữ liệu hiện có | **CHỈ READ-ONLY** (cấm destructive/write test) |
| **SQL Server `<ISOLATED_SQL_INSTANCE>`** | Đang chạy | **0 user DB** (trống hoàn toàn) | Ứng viên lập môi trường QA DB độc lập sau khi được phê duyệt |
| **Docker Desktop Daemon** | **STOPPED** | CLI `29.2.1` cài sẵn, daemon chưa chạy | **BLOCKED** cho Docker Compose / Testcontainers |
| **Redis (`:6379`)** | **NOT RUNNING** | Không lắng nghe cổng `6379` | **BLOCKED** cho test multi-replica cache & distributed revoked SID |
| **RabbitMQ (`:5672/:15672`)** | **NOT RUNNING** | Không lắng nghe cổng `5672`/`15672` | **BLOCKED** cho test broker fan-out / broker outage |
| **Meilisearch (`:7700`)** | **NOT RUNNING** | Không lắng nghe cổng `7700` | **BLOCKED** cho test đồng bộ/tìm kiếm Meilisearch |
| **10 Backend Services (`:5100..5165`)** | **NOT RUNNING** | Chỉ `ApiGateway` test được stateless ở cổng `:5199` | **BLOCKED** cho full-stack integration trên DB thật (cần isolated stack) |
| **Playwright Package** | Không có trong `node_modules` | CLI cache `1.65.1`, chưa cài local package | HTTP/PWA/Header/DoS 16 cổng chạy được; headless Chromium full UI **BLOCKED** chờ cài `playwright` local |
| **k6 CLI** | **NOT INSTALLED** | Không tìm thấy `k6` trong `PATH` | **BLOCKED** cho load/stress/spike/soak; đã soạn sẵn script QA k6 |

---

## 6. Phân Loại Phạm Vi Nghiệp Vụ (Triển Khai vs Thiếu vs Chưa Rõ)

1. **Đã triển khai & có thể kiểm thử ngay (Code + Unit/Contract/Stateless Gateway/Static 16-Port/Read-Only SQL)**:
   - Domain rules (Voucher Proration, Order State Machine, Payment Status, Formula Pricing, Double-Entry validation, Vietnamese normalizer, TOTP, PBKDF2, HMAC, TenantAuthPolicy, PermissionEvaluator).
   - Gateway security middleware (OWASP headers, `/events` blocking, body limit, rate limiting, correlation ID).
   - Static 16-port SPA server, PWA manifest/SW, Read-only SQL invariants across 9 DBs.
2. **Đã triển khai một phần / Có lỗi kiến trúc nghiêm trọng**:
   - Exact COGS (fallback 72% khi thanh toán trước giao hàng; 12/12 dòng DB đang `NULL`).
   - SQL RLS (có policy nhưng chưa gọi `sp_set_session_context`).
   - Handheld PWA Offline Sync (giả lập bằng `GET`, mất dữ liệu thật).
   - Multi-Level Workflow (tách rời hoàn toàn khỏi PO/Return/Adjustment; thiếu SoD và kiểm tra Role).
   - Formula POS (`FormulaPosPage.jsx` gửi sai kiểu `Guid` và sai đơn vị VAT `100x`).
3. **Chưa triển khai thực sự (Stub/Display Only)**:
   - SaaS Subscription Quota Enforcement (`MaxUsers`/`MaxProducts`/`MaxWarehouses`/`MaxStorageMb` chưa chặn ở bất kỳ service nào).
   - RabbitMQ Consumers đa node (chỉ có publisher HTTP quản trị, mặc định `Enabled=false`).
   - `InventoryService` Outbox Worker (18 message Pending không có consumer/worker xử lý).
   - Sandbox VNPay/MoMo/GHN/HĐĐT XML chữ ký số.
4. **Thiếu thông tin nghiệp vụ cần BA/Product Owner phê duyệt**:
   - SLA hiệu năng chính thức (p95, p99, TPS, error rate mục tiêu).
   - Quy tắc làm tròn kế toán/VAT theo từng ngành (VND nguyên vs 2 số thập phân; `MidpointRounding.AwayFromZero` vs `ToEven`).
   - Chính sách hạch toán khi Thanh toán trước Giao hàng (Doanh thu chưa thực hiện `3387` hay ghi nhận khi `Shipped`?).
   - Quy định miễn trừ/xử lý điểm Loyalty khi hoàn trả từng phần vượt số dư điểm hiện có (có được âm điểm hay khấu trừ vào tiền hoàn?).
