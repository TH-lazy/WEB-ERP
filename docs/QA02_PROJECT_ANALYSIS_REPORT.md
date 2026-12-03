# Báo Cáo Phân Tích Dự Án & Đánh Giá Độc Lập — **ERP ELITE**

---

## 01. Document Control

| Thuộc tính | Giá trị |
| :--- | :--- |
| **Document ID** | `ERP-QA02-ANALYSIS-001` |
| **Version** | `1.2.0` |
| **Status** | `Independently Verified (QA-02 Round-2 Audit)` |
| **Diataxis Quadrant** | `Explanation` (Đánh giá kiến trúc/kỹ thuật) & `Reference` (Kiểm kê hệ thống, Bằng chứng kiểm thử & Log gốc, Danh mục đề xuất nâng cấp) |
| **Author** | `QA-02 Independent Assurance` (v1.0.0 & tái xác minh độc lập v1.2.0) · Cập nhật gate/evidence v1.1.0 bởi `DEV-01` |
| **Reviewer** | `Project Owner` & `Independent Review Gate` |
| **Audit Date** | `2026-12-02` |
| **Git Branch** | `agentstudio/8ae240c5540443b5befd922b75b53e6c` |
| **Base Commit SHA** | `031ad583dd4206f71e0ab70ff04e93703619f5bd` |
| **Independent Review Verdict** | **`FAIL` (NO-GO cho Production)** |

---

## 02. Revision History

| Version | Date | Author | Mô tả thay đổi |
| :--- | :--- | :--- | :--- |
| `1.0.0` | `2026-12-02` | `QA-02` | Phát hành báo cáo phân tích dự án độc lập đầu tiên từ kiểm tra mã nguồn, chạy build/test/SCA thực tế, bổ sung 5 kiểm thử kiểm toán trong `ERP.QaAuditTests` và 6 đề xuất nâng cấp chuẩn `IMP-*`. |
| `1.1.0` | `2026-12-02` | `DEV-01` | Khắc phục các yêu cầu từ vòng nghiệm thu (`REQUEST_CHANGES`): bổ sung `ERP_ELITE.sln` tại thư mục gốc để giải quyết lỗi `MSB1003` cho gate build/test; gắn trait tách biệt `CONTRACT07`–`CONTRACT11` khỏi gate hồi quy thường trực (`Category=AuditSnapshot`, `Role=DefectDetector`, `RegressionGate=Excluded`); loại bỏ phụ thuộc tệp cục bộ ở `CONTRACT10`; phân định rạch ròi mức bằng chứng tĩnh/in-process so với HTTP live cho `CONTRACT07`/`CONTRACT11`; đính chính trạng thái môi trường Python; bổ sung phụ lục log thực thi gốc đầy đủ và cập nhật phân loại `ACCEPT`/`DEFER` của các `IMP-*`. |
| `1.2.0` | `2026-12-02` | `QA-02` | Tái xác minh độc lập toàn bộ 4 lệnh build, 6 lệnh test, `verify-project.ps1 -Quick`, và 2 lệnh SCA NuGet trên working tree hiện tại; cập nhật log thực thi nguyên văn không rút gọn ở Phụ lục 16.2; giải trình dứt điểm nguyên nhân khác biệt Python giữa các profile Windows (`Administrator` cài per-user vs `hieu` không có trên `PATH`); bổ sung tổng lũy kế trong `QA/BUG_REGISTER.md`. |

---

## 03. Approval History

| Vai trò | Người duyệt | Trạng thái | Ngày | Ghi chú |
| :--- | :--- | :--- | :--- | :--- |
| **Project Owner** | *(Chờ phê duyệt)* | `Pending` | — | Phê duyệt lộ trình xử lý P0 và cấp phép triển khai các `IMP-*` |
| **QA-02 Reviewer** | `QA-02 Independent Assurance` | `Submitted (FAIL)` | `2026-12-02` | Không thay đổi mã nguồn production; không commit/push/deploy |

---

## 04. Table of Contents

1. [Document Control](#01-document-control)
2. [Revision History](#02-revision-history)
3. [Approval History](#03-approval-history)
4. [Table of Contents](#04-table-of-contents)
5. [Executive Summary](#05-executive-summary)
6. [Purpose & Scope](#06-purpose--scope)
7. [Definitions & Abbreviations](#07-definitions--abbreviations)
8. [Current State Analysis](#08-current-state-analysis)
9. [Requirements & Quality Gate Alignment](#09-requirements--quality-gate-alignment)
10. [Detailed Specification — Core Flow & Test Verification](#10-detailed-specification--core-flow--test-verification)
11. [Diagrams & Data Models](#11-diagrams--data-models)
12. [Business Rules & Invariants Verified](#12-business-rules--invariants-verified)
13. [Risks, Defects & Constraints](#13-risks-defects--constraints)
14. [Acceptance Criteria for Production Readiness](#14-acceptance-criteria-for-production-readiness)
15. [Recommendations — Formal Improvement Proposals (`IMP-*`)](#15-recommendations--formal-improvement-proposals-imp-)
16. [References & Appendices](#16-references--appendices)

---

## 05. Executive Summary

**Kết luận độc lập QA-02: `FAIL` (NO-GO cho Production).**

**ERP ELITE** là nền tảng ERP & Thương mại đa kênh (Omnichannel Commerce) đa thuê bao (multi-tenant), đa ngành hàng xây dựng trên **.NET 8 Microservices** (10 runtime services + `ERP.BuildingBlocks`), **React 19 + Vite 8** (Storefront & Admin Backoffice), **SQL Server Database-per-Service** (100% Stored Procedures, `0` Inline T-SQL), và một **Nền tảng QA độc lập (`QA/`)** (`IMPLEMENTED`).

Đợt phân tích và xác minh độc lập ngày `2026-12-02` xác nhận:
- **Điểm mạnh đã kiểm chứng (`IMPLEMENTED`)**:
  - `ERP_ELITE.sln` (root solution mới bổ sung cho gate, tham chiếu đúng 12 projects của `API/ERP_ELITE.sln`) và `API/ERP_ELITE.sln` đều build sạch ở cả `Debug` và `Release` (`0 Warning(s), 0 Error(s)`).
  - `QA/src/ERP.QA.sln` (8 projects) build sạch (`0 Warning(s), 0 Error(s)`) và `0` gói NuGet có lỗ hổng SCA.
  - Quy tắc `Zero Inline T-SQL` trên `API/**/*.cs` và quy tắc Pure-ASCII PowerShell đều **PASS**.
  - Bộ unit test hồi quy `ERP.UnitTests` (chạy trực tiếp và qua `dotnet test` tại root) đạt `91/91 PASS` (tuy nhiên cần lưu ý cảnh báo chất lượng về fake/mirror tests ở `BUG-QA-01`).
- **Điểm nghẽn & Lỗi nghiêm trọng (Blockers / Criticals) đã xác minh theo mức bằng chứng cụ thể**:
  1. **`BUG-O2C-01` (Blocker — `[CODE-ANALYSIS + HANDLER-UNIT]`, `CONTRACT07` AuditSnapshot)**: Kiểm tra mã JSX (`CheckoutPage.jsx` L108–117 gọi `orderService.recordPayment` cho mọi đơn phi-COD sau `createOrder`), metadata `[Authorize(Policy = "order.orders.update")]` của `PaymentsController.RecordPayment` (L23–25), và thực thi in-process `PermissionAuthorizationHandler` cho principal `CUSTOMER` trả `HasSucceeded = false`. **Lưu ý mức bằng chứng:** Phản hồi HTTP `403 Forbidden` thực tế và trạng thái đơn hàng/giữ kho sau yêu cầu trên ứng dụng đang chạy **chưa được xác minh live** (cần E2E trên QA stack).
  2. **`BUG-FIN-00`, `BUG-FIN-03`, `BUG-FIN-06`, `BUG-ACC-02` (Blocker/Critical)**: Khách hàng có thể gửi `UnitPrice = 0` hoặc `OrderDiscountAmount` tùy ý (`POST /api/orders`); `FormulaPosPage.jsx` gửi non-GUID & lệch VAT `100×`; Split Payment bắn nhiều sự kiện `OrderPaid` làm nhân đôi Doanh thu/VAT/COGS trên Sổ cái GL.
  3. **`BUG-SEC-01..10`, `BUG-SEC-15`, `BUG-MT-01..04` (Critical/Major)**: Khách `ISOLATED` spoof `X-Organization-Id`; `PermissionAuthorizationHandler` dính Cache-Invalidation Inversion và không kiểm tra `revoked_sid` trên `[Authorize]` trơn; `InventoryBalanceController.Reserve/Release` mở cho mọi `CUSTOMER`; fallback cứng `DevFallbackKey` / `ERP_ELITE_WEBHOOK_HMAC_SECRET_DEV` không Fail-Closed ở Production; `CorrelationIdDelegatingHandler` cấp token `SYSTEM` wildcard 12 quyền (`CONTRACT09`, AuditSnapshot).
  4. **`BUG-OPS-01` (Critical — `[REPRODUCED-CLI + CODE-ANALYSIS]`, `CONTRACT08` AuditSnapshot)**: `scripts/verify-project.ps1 -Quick` **FAIL 33 mục** (`exit 1`) trên bản clone sạch (32 tệp `SQL/` và `WEB/.env` bị `.gitignore`), `deploy.manifest.json` lặp `03_MultiStore_SingleIndustry_Ecosystem.sql`, `docker-compose.yml` thiếu toàn bộ secret (`ERP_JWT_SECRET`, `ERP_WEBHOOK_HMAC_SECRET`), thiếu 4 URL liên dịch vụ (`Crm`, `Accounting`, `Platform`, `Purchase`), thiếu SQL schema bootstrap, và **Redis (`AddStackExchangeRedisCache`) chưa từng được đăng ký** trong bất kỳ microservice nào (`0` lời gọi) khiến thu hồi phiên/quyền không đồng bộ xuyên service.
  5. **`BUG-SCA-01` (Critical — `[REPRODUCED-SCA]` bằng `dotnet list package --vulnerable`)**: 10 projects trong `API/ERP_ELITE.sln` phụ thuộc bắc cầu vào `System.Security.Cryptography.Pkcs 8.0.1` (**High** `GHSA-846f-f764-76mx`, **Moderate** `GHSA-2fmv-rv2c-59x7`); `ERP.BuildingBlocks` & `ApiGateway` phụ thuộc `Microsoft.IdentityModel.JsonWebTokens 7.0.3` & `System.IdentityModel.Tokens.Jwt 7.0.3` (**Moderate** `GHSA-59j7-ghrg-fj52`).

---

## 06. Purpose & Scope

- **Đối tượng đọc**: Project Owner, Tech Lead, Backend/Frontend Engineers, DevOps/SRE, và QA Team.
- **Mục tiêu**: Phân tích toàn diện kiến trúc thực tế, truy vết luồng nghiệp vụ cốt lõi (Order-to-Cash), rà soát bảo mật/cấu hình/SCA/vận hành, chạy kiểm thử độc lập có bằng chứng và lập danh mục đề xuất nâng cấp có kiểm soát phê duyệt.
- **In-Scope (`IMPLEMENTED` trong phiên)**:
  - Khảo sát toàn bộ kho mã nguồn `API/`, `WEB/`, `QA/`, `docs/`, `scripts/`, `tests/`, `docker-compose.yml`, `deploy.manifest.json`, `.gitignore`.
  - Xác minh build, chạy thực tế `verify-project.ps1 -Quick`, `ERP.UnitTests`, `ERP.QaAuditTests` (bao gồm 5 test kiểm toán mới bổ sung), `ERP.QA.PlatformTests`, và quét SCA NuGet (`dotnet list package --vulnerable --include-transitive`).
  - Bổ sung `ERP_ELITE.sln` tại thư mục gốc workspace (tham chiếu đúng 12 projects của `API/ERP_ELITE.sln` gồm `ERP.UnitTests`) để khắc phục lỗi `MSB1003` khi chạy gate `dotnet build`/`dotnet test` từ thư mục gốc mà không sửa mã nguồn dịch vụ.
  - Cập nhật `QA/BUG_REGISTER.md` và tách vai trò bộ kiểm toán `QA/automation/dotnet/ERP.QaAuditTests/ProjectAnalysisAuditTests.cs` (`Category=AuditSnapshot`, `Role=DefectDetector`, `RegressionGate=Excluded`).
- **Out-of-Scope / `BLOCKED` trong phiên**:
  - Không chỉnh sửa mã nguồn production (`API/` services, `WEB/`, `docker-compose.yml`, `deploy.manifest.json`, `scripts/`).
  - Không `git commit`, `git push` hoặc `deploy`.
  - Không cài đặt `node_modules` / `.venv`, không khởi chạy stack Docker/SQL Server live, không chạy Playwright E2E live, `k6` load test hay `pytest` scraper (xem bảng phân tách `BLOCKED` / `NOT_EXECUTED` ở Mục 10.3).

---

## 07. Definitions & Abbreviations

| Thuật ngữ | Định nghĩa |
| :--- | :--- |
| **`IMPLEMENTED`** | Thành phần/hành vi đã xác minh tồn tại trực tiếp trong mã nguồn hiện hành |
| **`NOT_IMPLEMENTED`** | Thành phần được nhắc trong tài liệu/hạ tầng nhưng chưa nối dây hoặc chưa triển khai trong mã nguồn |
| **`ASSUMPTION`** | Giả định chưa thể kiểm chứng trực tiếp (VD: nội dung SP trong thư mục `SQL/` không có mặt trong repo) |
| **`PROPOSED`** | Đề xuất nâng cấp chờ Project Owner phê duyệt, chưa được phép triển khai |
| **O2C** | Order-to-Cash — Luồng từ giỏ hàng, đặt đơn, giữ kho, thanh toán đến hạch toán sổ cái & điểm thưởng |
| **BOLA / BFLA** | Broken Object-Level Authorization / Broken Function-Level Authorization (OWASP API Top 10) |
| **SCA** | Software Composition Analysis — Quét lỗ hổng CVE/GHSA trên gói phụ thuộc |
| **RLS** | Row-Level Security (SQL Server) |
| **MWAC** | Moving Weighted Average Cost — Giá vốn bình quân gia quyền tức thời |

---

## 08. Current State Analysis

### 8.1. Kiểm kê Công nghệ & Môi trường Xác minh

| Thành phần | Khai báo trong Mã nguồn (`IMPLEMENTED`) | Môi trường đo thực tế (`2026-12-02`) | Trạng thái |
| :--- | :--- | :--- | :--- |
| **Backend (`API/`)** | `.NET 8.0`, Dapper `2.1.66`, `Microsoft.Data.SqlClient 6.1.4`, xUnit `2.9.2` | `.NET SDK 10.0.300` | `IMPLEMENTED` / Build PASS |
| **QA Platform (`QA/`)** | `.NET 8.0` (8 projects) + React `QA/web` + Playwright + k6 | `.NET SDK 10.0.300`, `k6` có cài | `IMPLEMENTED` / 14/16 PlatformTests |
| **Frontend (`WEB/`)** | React `19.2.4`, React Router `7.14.0`, Vite `8.0.4`, ESLint `9.39.4` | Node `v26.13.1`, npm `11.20.0`, `node_modules`: `False` | `IMPLEMENTED` / Lint & Build `BLOCKED` |
| **Scraper (`scripts/scraper/`)** | Python `>=3.11`, `httpx`, `beautifulsoup4`, `lxml`, `pyodbc`, `pytest` | **Giải trình chênh lệch giữa 2 profile Windows:** Phiên QA-02 chạy dưới user `hieu` xác nhận `python`/`py` **không có trên `PATH`** (`CommandNotFoundException`) và không có quyền đọc thư mục cài per-user của `Administrator` (`Access is denied`). Ở phiên DEV-01 chạy dưới `Administrator`, per-user `python 3.12.10` / `py 3.13.3` có tồn tại nhưng vẫn thiếu `.venv` (`False`) và thiếu gói phụ thuộc (`ModuleNotFoundError: No module named 'httpx'`). | `IMPLEMENTED` / Tests `BLOCKED` (không có Python hệ thống + thiếu `.venv` & packages) |
| **Database Scripts (`SQL/`)** | Tham chiếu 32 tệp trong `deploy.manifest.json` | Thư mục `SQL/` **vắng mặt** do `.gitignore` L2 | `NOT_PRESENT` (bị gitignore) |
| **CI Workflows (`.github/workflows/`)** | Ghi chú loại trừ tại `.gitignore` L5 | Thư mục **vắng mặt** | `NOT_IMPLEMENTED` trong repo |
| **Redis / RabbitMQ / Meilisearch** | Khai báo container trong `docker-compose.yml` | `AddStackExchangeRedisCache`: `0` lần; `RabbitMq:Enabled` mặc định `false` (HTTP publish, 0 AMQP consumer); `Meilisearch:Enabled` mặc định `false` | `NOT_IMPLEMENTED` (chưa nối thực tế) |

### 8.2. Bản đồ Dịch vụ & Cổng (Đối chiếu Thực tế vs Tài liệu)

| Service | Cổng | Thực tế Mã nguồn (`IMPLEMENTED`) | Sai lệch với `README.md` / `docker-compose.yml` |
| :--- | :---: | :--- | :--- |
| `ApiGateway` | `5100` | Proxy `HttpClient` tự viết + Round-Robin + Passive Failover 20s + Rate Limit + OWASP Headers (`API/API_GATEWAY/ApiGateway/Program.cs`) | `README.md` ghi sai là **YARP** và thực thi JWT/RBAC tại Gateway (`BUG-DOC-01`) |
| `IdentityService` | `5101` | JWT HS256/RS256, JWKS, MFA TOTP, Sessions, IAM Admin, Outbox | `HybridCacheService` chỉ dùng `IMemoryCache` local (không có Redis) |
| `ProductService` | `5102` | Catalog, Category, Brand, Unit, Variant, Pricing, `MeilisearchSyncService` (mặc định `DRY_RUN`) | `docker-compose.yml` không cấu hình `Meilisearch__Enabled` / `Meilisearch__Url` |
| `OrderService` | `5103` | Orders, Payments, Webhook IPN, `OrderExpirationWorker`, `OutboxRelayWorker` | `docker-compose.yml` chỉ cấu hình `InventoryBaseUrl`, thiếu `Crm`, `Accounting`, `Platform` BaseUrls |
| `PurchaseService` | `5104` | Suppliers, Purchase Orders, GRN, Supplier AP | `PurchaseOrdersController.GetPaged` thiếu lọc tenant (`BUG-MT-02`) |
| `CrmService` | `5105` | Customers, Loyalty, Ecosystem Wallet, Debt AR, Internal Events | `CustomersController.GetDebts` thiếu lọc tenant; quyền `.view` bảo vệ ghi (`BUG-SEC-07`) |
| `SettingsService` | `5106` | Tenant Settings, Feature Flags | `HybridCacheService` chỉ dùng `IMemoryCache` local |
| `PlatformService` | `5107` | Notifications, Files Upload/Download, Subscriptions, Workflows | Stored XSS ở `FilesController` (`BUG-SEC-09`); SaaS quota chưa thực thi (`BUG-PLT-02`) |
| `AccountingService` | `5108` | GL Journal Entries (TT200), Trial Balance, Event Consumers | `ValidateDoubleEntryBalance` cho phép 1 dòng có cả Debit & Credit (`BUG-ACC-01`) |
| `InventoryService` | `5165` | Stock Balance, Reserve/Release/Issue/Restock, Transfers, Adjustments, Serials, FEFO | `docker-compose.yml` thiếu `Services__PurchaseBaseUrl`; không có Outbox Worker |
| `FrontendWeb` (`WEB/`) | `5173` | SPA React 19 + Vite 8 (Storefront + Admin + Handheld PWA) | `WEB/.env` bị gitignore làm fail Gate 3 của `verify-project.ps1` |
| `ERP.QA.Api` (`QA/`) | `5200` | Nền tảng QA Control Plane + Worker + Runner Adapters + React UI | 2/16 `PlatformTests` fail vì thiếu `SQL/` trong repo |

---

## 09. Requirements & Quality Gate Alignment

Đối chiếu trực tiếp với Quality Gate của dự án (`scripts/verify-project.ps1` & `QA/PRODUCTION_READINESS.md`):

| Quality Gate | Tiêu chí | Kết quả đo thực tế (`2026-12-02`) | Trạng thái |
| :--- | :--- | :--- | :---: |
| **QG-01: PS1 ASCII & Syntax** | 0 lỗi non-ASCII / syntax trên `scripts/*.ps1` | `0` lỗi (`verify-project.ps1 -Quick`) | **PASS** |
| **QG-02: Manifest Integrity** | 100% SQL scripts & service dirs tồn tại, không trùng cổng | **32 lỗi** thiếu `SQL/**` + trùng lặp `03_MultiStore_SingleIndustry_Ecosystem.sql` | **FAIL** |
| **QG-03: Gateway Port Sync** | Đồng bộ cổng `5100` trên 4 tệp cấu hình | **1 lỗi** thiếu `WEB/.env` (gitignored) | **FAIL** |
| **QG-04: Zero Inline T-SQL** | 0 truy vấn SQL nội tuyến trong `API/**/*.cs` | `0` vi phạm (`verify-project.ps1` & `CONTRACT02`) | **PASS** |
| **QG-05: Backend Build & Unit** | Build 0 lỗi + 100% unit tests pass | Debug/Release `0 warn, 0 err`; `ERP.UnitTests`: `91/91 PASS` | **PASS** *(có cảnh báo `BUG-QA-01`)* |
| **QG-06: Security & SCA Gate** | 0 Blocker/Critical, 0 High CVE | **7 Blocker + 15 Critical** mở (`BUG_REGISTER.md` + Addendum); **10 projects có High GHSA** | **FAIL** |
| **QG-07: Live E2E & Perf** | Playwright 16 ports + k6 baseline + SQL concurrency | Thiếu `node_modules`, thiếu DB QA cô lập + thiếu `SQL/` | **BLOCKED** |

---

## 10. Detailed Specification — Core Flow & Test Verification

### 10.1. Truy vết Luồng Nghiệp vụ Chính: Order-to-Cash (Storefront Checkout -> GL/CRM/Platform)

**Căn cứ lựa chọn:** Yêu cầu gốc *"Tiến hành phân tích dự án"* không chỉ định module cụ thể; Order-to-Cash là luồng tạo doanh thu xuyên suốt nhiều thành phần nhất (`WEB` -> `ApiGateway` -> `OrderService` -> `InventoryService` -> `SQL Server Outbox` -> `CrmService` / `AccountingService` / `PlatformService`).

1. **Khởi tạo đơn tại Storefront (`WEB/src/modules/shop/pages/CheckoutPage.jsx` L67–105)**:
   - Khách nhấn đặt hàng -> `orderService.createOrder(...)` (`WEB/src/services/orderService.js` L24–32) tự sinh `idempotencyKey` -> `apiRequest` (`WEB/src/services/apiClient.js` L67–129) gắn `Authorization: Bearer <token>` và `X-Organization-Id`.
2. **Định tuyến qua Gateway (`API/API_GATEWAY/ApiGateway/Program.cs` L98–221)**:
   - Chặn các route chứa `/events`, kiểm tra `ContentLength > 15MB` *(lỗ hổng bypass qua `Transfer-Encoding: chunked` — `BUG-GW-01`)*, chọn node `Order` (`http://localhost:5103`) theo Round-Robin và chuyển tiếp `Authorization`, `X-Organization-Id`, `X-Correlation-Id`.
3. **Xác thực & Cô lập Tenant (`OrderService/Program.cs` L78–80)**:
   - `UseAuthentication()` xác thực JWT -> `TenantContextMiddleware` (`TenantContext.cs` L26–57) gán `OrganizationId` *(lỗ hổng `BUG-SEC-01`: khách `ISOLATED` vẫn bị ghi đè bởi header `X-Organization-Id`)* -> `OrdersController.Create` (`OrdersController.cs` L86–111) nhận trực tiếp `UnitPrice`, `LineDiscount`, `OrderDiscountAmount`, `TaxRate` từ client mà không đối chiếu Catalog (`BUG-FIN-00`).
4. **Saga Giữ chỗ Tồn kho & Lưu Đơn (`OrderAppService.cs` L52–149)**:
   - Kiểm tra idempotency (`GetByIdempotencyKeyAsync`) -> sắp xếp dòng theo `(WarehouseRef, VariantRef)` chống deadlock -> gọi HTTP `POST /api/InventoryBalance/reserve` (`CorrelationIdDelegatingHandler` chuyển tiếp JWT của khách hàng -> `InventoryBalanceController.Reserve` chỉ yêu cầu `[Authorize]` nên chấp nhận, đồng thời tạo lỗ hổng `BUG-SEC-06`) -> gọi `_repo.CreateAsync` lưu đơn & dòng -> nếu lỗi thì gọi compensating `POST /api/InventoryBalance/release`.
5. **Điểm gãy Thanh toán Storefront (`CheckoutPage.jsx` L108–117 vs `PaymentsController.cs` L23–29 — `BUG-O2C-01`, mức bằng chứng: `[CODE-ANALYSIS + HANDLER-UNIT]`)**:
   - Kiểm tra mã nguồn JSX xác nhận với mọi phương thức khác `COD` (mặc định là `VIETQR`), Frontend gọi ngay `orderService.recordPayment(...)` (`POST /api/payments`) bằng JWT của `CUSTOMER` sau khi `createOrder` trả về `created?.orderId`.
   - Kiểm tra metadata controller xác nhận `PaymentsController.RecordPayment` gắn `[Authorize(Policy = "order.orders.update")]`, và thực thi in-process `PermissionAuthorizationHandler` cho principal `CUSTOMER` trả `HasSucceeded = false` (`CONTRACT07`, AuditSnapshot).
   - **Giới hạn bằng chứng:** Kịch bản gọi HTTP live `POST /api/orders` -> `POST /api/payments` qua ứng dụng đang chạy để xác nhận thực tế mã phản hồi `403 Forbidden`, bản ghi đơn hàng và trạng thái giữ kho sau yêu cầu **chưa được thực thi** (yêu cầu môi trường QA stack live). Khi gặp ngoại lệ, khối `catch` tại `CheckoutPage.jsx` L125–129 hiển thị thông báo *"Đã ghi nhận mô phỏng (API chưa bật hoặc kho hết tồn)"*.
6. **Outbox Relay & Đồng bộ liên dịch vụ (`OrderBackgroundWorkers.cs` L67–181)**:
   - Khi thanh toán hợp lệ (Staff POS hoặc Webhook), `PaymentAppService` ghi sự kiện `OrderPaid` vào `msg.OutboxMessages` *(lỗi `BUG-FIN-06` khi Split Payment gửi nhiều `OrderPaid` mang toàn bộ `GrandTotal`)*.
   - `OutboxRelayWorker` đọc batch 50 message mỗi 15 giây -> gọi `RabbitMqEventPublisher.PublishAsync` (mặc định `Enabled = false`, chỉ ghi log và trả `true`) -> gọi đồng bộ HTTP tới `CrmApi` (`/api/events/order-paid`), `AccountingApi` (`/api/accounting/events/order-paid`), `PlatformApi` (`/api/notifications/events`) bằng `SYSTEM` JWT do `CorrelationIdDelegatingHandler` tự sinh *(wildcard 12 quyền — `BUG-SEC-15`)*.
   - Lỗi HTTP từ CRM/Accounting/Platform chỉ bị `LogWarning`/`LogDebug` và message vẫn bị đánh dấu `Processed = true` (`BUG-DIST-01`).

### 10.2. Bằng chứng Kiểm thử Đã Thực thi (Verified Execution Evidence)

**Thư mục thực thi (Working Directory):** `E:\SRC_TOOL\AI-Agent-Studio-v0.3-src\AI-Agent-Studio-v03\data\runs\8ae240c5540443b5befd922b75b53e6c\workspace`  
**Base Commit SHA:** `031ad583dd4206f71e0ab70ff04e93703619f5bd` · **Nhánh:** `agentstudio/8ae240c5540443b5befd922b75b53e6c`  
**Log gốc đầy đủ:** Xem Mục [16.2. Phụ lục Log Thực thi Gốc (Raw Verification Logs — Tái xác minh độc lập QA-02)](#162-phụ-lục-log-thực-thi-gốc-raw-verification-logs--tái-xác-minh-độc-lập-qa-02).

| # | Lệnh thực thi thực tế | Exit Code | Kết quả đo được (Passed / Failed / Skipped) | Ghi chú xác minh |
| :-: | :--- | :---: | :--- | :--- |
| 1 | `dotnet build --nologo -v minimal` *(root `ERP_ELITE.sln`)* | `0` | **PASS** (`0 Warning(s), 0 Error(s)`, `14.46s`) | Xử lý triệt để lỗi `MSB1003` tại thư mục gốc; build đủ 12 projects của `API/` + `ERP.UnitTests` |
| 2 | `dotnet build API/ERP_ELITE.sln --nologo -v minimal` | `0` | **PASS** (`0 Warning(s), 0 Error(s)`, `7.74s`) | Build đủ 12 projects `Debug` |
| 3 | `dotnet build API/ERP_ELITE.sln -c Release --nologo -v minimal` | `0` | **PASS** (`0 Warning(s), 0 Error(s)`, `10.76s`) | Build đủ 12 projects `Release` |
| 4 | `dotnet build QA/src/ERP.QA.sln --nologo -v minimal` | `0` | **PASS** (`0 Warning(s), 0 Error(s)`, `12.10s`) | Build đủ 8 projects QA Platform |
| 5 | `dotnet test --no-build --nologo -v minimal` *(root `ERP_ELITE.sln`)* | `0` | **PASS** (`91 Passed, 0 Failed, 0 Skipped`, `995ms`) | Gate hồi quy mặc định tại root chỉ chạy `ERP.UnitTests` (tách biệt hoàn toàn khỏi `ERP.QaAuditTests` và `ERP.QA.PlatformTests`) |
| 6 | `dotnet test API/TESTS/ERP.UnitTests/ERP.UnitTests.csproj --no-build --nologo -v minimal` | `0` | **PASS** (`91 Passed, 0 Failed, 0 Skipped`, `473ms`) | Có 16/74+ test cũ bị cờ mirror/fake trong `BUG-QA-01` |
| 7 | `dotnet test QA/automation/dotnet/ERP.QaAuditTests/ERP.QaAuditTests.csproj --nologo -v minimal` | `0` | **PASS** (`28 Passed, 0 Failed, 0 Skipped`, `1s`) | Gồm 23 bài kiểm toán cũ + 5 bài `AuditSnapshot` (`CONTRACT07`–`CONTRACT11`) |
| 8 | `dotnet test QA/automation/dotnet/ERP.QaAuditTests/ERP.QaAuditTests.csproj --no-build --nologo -v minimal --filter "Category=AuditSnapshot"` | `0` | **PASS** (`5 Passed, 0 Failed, 0 Skipped`, `194ms`) | **Vai trò DefectDetector (AuditSnapshot)**: kiểm tra dấu hiệu lỗi ở thời điểm kiểm toán, tách khỏi gate hồi quy (`RegressionGate=Excluded`); `CONTRACT10` đã bỏ phụ thuộc tệp cục bộ |
| 9 | `dotnet test QA/automation/dotnet/ERP.QaAuditTests/ERP.QaAuditTests.csproj --no-build --nologo -v minimal --filter "RegressionGate!=Excluded"` | `0` | **PASS** (`23 Passed, 0 Failed, 0 Skipped`, `401ms`) | Tách riêng 23 bài kiểm toán hiện hữu khỏi 5 bài `AuditSnapshot` |
| 10 | `dotnet test QA/tests/ERP.QA.PlatformTests/ERP.QA.PlatformTests.csproj --no-build --nologo -v minimal` | `1` | **FAIL** (`14 Passed, 2 Failed, 0 Skipped`, `6s`) | 2 test fail (`ApiContractTestCaseGenerator` thiếu `>=50` SQL constraints -> tìm thấy `0`; `ACC15` thiếu `>=180` SPs -> tìm thấy `0`) 100% do `SQL/` bị `.gitignore` |
| 11 | `powershell -ExecutionPolicy Bypass -File scripts/verify-project.ps1 -Quick` | `1` | **FAIL (33 issue(s))** | Gate 1 (PS1 ASCII/Syntax) & Gate 4 (Zero Inline T-SQL) **PASS**; Gate 2 thiếu 32 tệp `SQL/`; Gate 3 thiếu `WEB/.env` |
| 12 | `dotnet list API/ERP_ELITE.sln package --vulnerable --include-transitive` | `0` | **FINDINGS** (12 projects bị ảnh hưởng) | 10 projects có `System.Security.Cryptography.Pkcs 8.0.1` (**High** `GHSA-846f-f764-76mx`, **Moderate** `GHSA-2fmv-rv2c-59x7`); 2 projects (`ERP.BuildingBlocks`, `ApiGateway`) có `Microsoft.IdentityModel.JsonWebTokens` & `System.IdentityModel.Tokens.Jwt 7.0.3` (**Moderate** `GHSA-59j7-ghrg-fj52`) |
| 13 | `dotnet list QA/src/ERP.QA.sln package --vulnerable --include-transitive` | `0` | **CLEAN** (`0` vulnerable packages) | Tất cả 8 projects QA sạch CVE đã biết |

> **Chính sách tách biệt `CONTRACT07`–`CONTRACT11` khỏi Gate Hồi quy Thường trực:**
> - `ProjectAnalysisAuditTests` (`CONTRACT07`–`CONTRACT11`) được gắn `[Trait("Category", "AuditSnapshot")]`, `[Trait("Role", "DefectDetector")]`, `[Trait("RegressionGate", "Excluded")]`.
> - Các bài này được thiết kế để **PASS khi dấu hiệu lỗi tại thời điểm kiểm toán còn tồn tại** và sẽ **FAIL khi lỗi được khắc phục**. Do đó chúng **không nằm trong `ERP_ELITE.sln` / `API/ERP_ELITE.sln`** (gate hồi quy thường trực chỉ chạy `ERP.UnitTests`). Khi từng lỗi được sửa trong các engineering task tiếp theo, bài kiểm toán tương ứng phải được thay bằng bài kiểm thử hồi quy dương (positive regression assertion) xác nhận hành vi mong muốn sau khi vá.

### 10.3. Danh mục Kiểm thử Bị chặn (`BLOCKED`) & Chưa thực thi (`NOT_EXECUTED`)

| Hạng mục Kiểm thử | Trạng thái | Lý do cụ thể | Điều kiện mở khóa |
| :--- | :---: | :--- | :--- |
| `WEB` (`npm run lint`, `npm run build`) & `QA/web` build | **`BLOCKED`** | `node_modules`, `WEB/node_modules`, `QA/web/node_modules` chưa được cài đặt (`Test-Path = False`) | Chạy `npm ci` trong `WEB/` & `QA/web/` trên môi trường có mạng/cache |
| Python Scraper tests (`scripts/scraper/tests/`) | **`BLOCKED`** | Dưới profile QA-02 (`USER=hieu`), `python`/`py` **không có trên `PATH`** (`CommandNotFoundException`) vì Python chỉ được cài per-user ở profile `Administrator` (`Access is denied`). Kể cả dưới profile `Administrator`, `scripts/scraper/.venv` vẫn là `False` và thiếu `httpx` (`ModuleNotFoundError: No module named 'httpx'`) | Cài Python system-wide (hoặc cấu hình `PATH` đúng profile), tạo `.venv` + cài phụ thuộc theo `scripts/scraper/pyproject.toml` rồi chạy `pytest` |
| Live Multi-Service Integration, Live HTTP Probe (`BUG-O2C-01`, `BUG-GW-02`) & SQL Concurrency | **`BLOCKED`** | Thư mục `SQL/` (32 script DDL/SP/Seed) bị loại trừ khỏi repo qua `.gitignore`; chưa có instance SQL Server QA cô lập chứa schema và stack dịch vụ đang chạy | Khôi phục gói migration `SQL/` vào artifact/repo an toàn và dựng Docker SQL QA riêng |
| Playwright E2E (`tests/e2e/multi-store.spec.mjs`, `QA/automation/e2e/`) | **`BLOCKED`** | Phụ thuộc stack live 10 services + `WEB` build + `playwright` dependencies | Dựng full QA stack + cài `QA/automation/playwright-runner` |
| k6 Load / Oversell / Chaos (`tests/load/k6-oversell-test.js`, `QA/automation/perf/k6-erp-enterprise-suite.js`) | **`NOT_EXECUTED`** | `k6` đã có trên máy (`C:\Program Files\k6\k6.exe`), nhưng không có target QA stack cô lập đang chạy (tuân thủ nguyên tắc an toàn môi trường QA-02) | Khởi chạy Docker QA Stack cô lập + phê duyệt SLA |

---

## 11. Diagrams & Data Models

### 11.1. Sơ đồ Kiến trúc Hệ thống Thực tế (AS-IS `IMPLEMENTED` vs `NOT_IMPLEMENTED`)

```mermaid
flowchart LR
    subgraph Client["Frontend Surfaces (IMPLEMENTED)"]
        SF["Storefront SPA (WEB :5173)"]
        ADM["Admin Backoffice & Handheld PWA"]
    end

    GW["ApiGateway (:5100)\nCustom HttpClient Proxy + RateLimit\n(NOT YARP, No JWT Validation)"]

    subgraph CoreAPI["9 Backend Microservices (.NET 8 + Dapper SP)"]
        ID["IdentityService :5101\n(Shop_IdentityDb)"]
        PRD["ProductService :5102\n(Shop_CatalogDb)"]
        ORD["OrderService :5103\n(Shop_OrderDb + Outbox)"]
        INV["InventoryService :5165\n(Shop_InventoryDb)"]
        PUR["PurchaseService :5104\n(Shop_PurchaseDb)"]
        CRM["CrmService :5105\n(Shop_CrmDb)"]
        SET["SettingsService :5106\n(Shop_SettingsDb)"]
        PLT["PlatformService :5107\n(Shop_PlatformDb)"]
        ACC["AccountingService :5108\n(Shop_AccountingDb)"]
    end

    subgraph Unwired["Infra in docker-compose.yml (NOT WIRED in Code)"]
        REDIS["Redis :6379\n(0 AddStackExchangeRedisCache)"]
        RMQ["RabbitMQ :5672/:15672\n(Enabled=false, 0 Consumers)"]
        MEILI["Meilisearch :7700\n(Enabled=false DRY_RUN)"]
    end

    SQL[("SQL Server 2022\n9 DBs - SQL/ gitignored")]

    SF --> GW
    ADM --> GW
    GW --> ID & PRD & ORD & INV & PUR & CRM & SET & PLT & ACC
    ORD -->|"HTTP Saga reserve/release/issue"| INV
    ORD -->|"Outbox HTTP Bridge"| CRM & ACC & PLT
    INV -->|"HTTP PO Sync"| PUR
    CoreAPI --> SQL
    ID -. "Local IMemoryCache only" .-> REDIS
    ORD -. "Disabled by default" .-> RMQ
    PRD -. "DRY_RUN by default" .-> MEILI
```

### 11.2. Sơ đồ Tuần tự Luồng Order-to-Cash & Các Điểm Lỗi Đã Tái hiện

```mermaid
sequenceDiagram
    actor Cust as Customer (Storefront)
    participant Web as CheckoutPage.jsx
    participant GW as ApiGateway (:5100)
    participant Ord as OrderService (:5103)
    participant Inv as InventoryService (:5165)
    participant Out as OutboxRelayWorker
    participant Down as CRM / Accounting / Platform

    Cust->>Web: Đặt hàng (Mặc định VIETQR)
    Web->>GW: POST /api/orders (Client UnitPrice/Discount)
    GW->>Ord: Forward (X-Organization-Id + Customer JWT)
    Note over Ord: BUG-FIN-00: Tin UnitPrice & OrderDiscount từ Client
    Ord->>Inv: POST /api/InventoryBalance/reserve (Customer JWT)
    Note over Inv: BUG-SEC-06: Chỉ [Authorize], khách gọi trực tiếp được
    Inv-->>Ord: 200 OK (Stock Reserved)
    Ord-->>Web: 200 OK (orderId, orderNo, RESERVED)

    Web->>GW: POST /api/payments (Customer JWT)
    GW->>Ord: Forward to PaymentsController.RecordPayment
    Note over Ord: BUG-O2C-01: [Authorize(Policy="order.orders.update")] (Verified by metadata + in-process handler)
    Ord-->>Web: Dự kiến 403 Forbidden (chưa xác minh HTTP live)
    Note over Web: Khối catch hiện cảnh báo "mô phỏng"; trạng thái đơn/giữ kho cần xác minh E2E live

    Note over Out,Down: Khi thanh toán từ Staff POS / Webhook:
    Out->>Down: HTTP POST /events (Wildcard SYSTEM JWT - BUG-SEC-15)
    Note over Out: BUG-DIST-01: Lỗi HTTP bị nuốt, vẫn MarkProcessed=true
```

---

## 12. Business Rules & Invariants Verified

| Rule ID | Quy tắc Nghiệp vụ / Bất biến | Trạng thái Xác minh | Ghi chú Bằng chứng |
| :--- | :--- | :---: | :--- |
| `BR-SQL-01` | 100% truy vấn DB chạy qua Stored Procedures, 0 Inline T-SQL | **PASS** | `verify-project.ps1` Gate 4 & `CONTRACT02` |
| `BR-PRC-01` | Giá bán, chiết khấu, VAT đơn hàng phải do Server quyết định (Server-Authoritative) | **FAIL** | `BUG-FIN-00` (`OrderAppService.cs` L79–126), `BUG-FIN-01`, `BUG-FIN-03` |
| `BR-O2C-01` | Khách hàng Storefront có thể hoàn tất thanh toán online sau khi tạo đơn | **FAIL** *(Code/Handler)* | `BUG-O2C-01` (`CONTRACT07` AuditSnapshot: JSX gọi `recordPayment`, controller yêu cầu `order.orders.update`, handler từ chối `CUSTOMER`; HTTP `403` live chưa chạy) |
| `BR-GL-01` | Kế toán kép TT200: `SUM(Debit) == SUM(Credit)`, không hạch toán trùng doanh thu/COGS | **FAIL** | `BUG-FIN-06`, `BUG-ACC-01`, `BUG-ACC-02` |
| `BR-TEN-01` | Cô lập Multi-Tenant nghiêm ngặt giữa 8 cửa hàng (kể cả `ISOLATED` & DB RLS) | **FAIL** | `BUG-SEC-01`, `BUG-MT-01..04`, `BUG-DB-01` (`0` lời gọi `sp_set_session_context`) |
| `BR-IAM-01` | Thu hồi phiên (`revoked_sid`) & thu hồi quyền có hiệu lực tức thời xuyên microservices | **FAIL** | `BUG-SEC-02`, `BUG-SEC-03`, `BUG-OPS-01` (không có Redis dùng chung) |
| `BR-SEC-01` | Không dùng secret mặc định ở Production; tuân thủ Least-Privilege cho Worker JWT | **FAIL** | `BUG-SEC-05`, `BUG-SEC-10`, `BUG-SEC-15` (`CONTRACT09`) |

---

## 13. Risks, Defects & Constraints

- **Tổng hợp lỗi toàn hệ thống**:
  - `39` lỗi trước đó trong `QA/BUG_REGISTER.md` (6 Blocker, 13 Critical, 12 Major, 7 Minor, 1 Trivial).
  - **`+6` lỗi mới xác nhận & tái hiện** trong đợt phân tích QA-02 (`2026-12-02`): `BUG-O2C-01` (Blocker), `BUG-OPS-01` (Critical), `BUG-SCA-01` (Critical), `BUG-SEC-15` (Major), `BUG-GW-02` (Minor), `BUG-DOC-01` (Minor).
  - **Tổng cộng hiện hành: `45` lỗi (`7` Blocker, `15` Critical, `13` Major, `9` Minor, `1` Trivial)**.
- **Ràng buộc môi trường (`ASSUMPTION` / `BLOCKED`)**:
  - Toàn bộ tệp DDL/SP dưới `SQL/` không hiện diện trong bản clone Git nên các phát hiện cấp SQL SP trong `QA/BUG_REGISTER.md` cũ chưa thể tái kiểm tra trực tiếp trên nguồn SQL trong phiên này (giữ nhãn `NOT_VERIFIED` lại ở cấp nội dung `.sql`, nhưng đã xác nhận 100% tác động gián tiếp qua `verify-project.ps1` và `ERP.QA.PlatformTests`).

---

## 14. Acceptance Criteria for Production Readiness

Hệ thống chỉ đạt trạng thái **`PASS` (GO)** khi thỏa đồng thời **100%** các tiêu chí sau với bằng chứng chạy thực tế:
1. **`0` Blocker và `0` Critical** mở trong `QA/BUG_REGISTER.md` (bao gồm `BUG-O2C-01`, `BUG-OPS-01`, `BUG-SCA-01`, `BUG-FIN-00/03/06`, `BUG-SEC-01..10`, `BUG-MT-01..04`).
2. `npm run verify` (`scripts/verify-project.ps1`) trả `exit 0` sạch trên một bản fresh clone (kèm gói migration SQL hợp lệ và cơ chế sinh `.env` mẫu).
3. `dotnet list API/ERP_ELITE.sln package --vulnerable --include-transitive` trả **`0` High/Critical** và không còn gói Moderate chưa có waiver phê duyệt.
4. `ERP.UnitTests`, `ERP.QaAuditTests` (chuyển từ bug-repro sang regression assertions sau khi vá), `ERP.QA.PlatformTests` (`16/16`), `WEB` lint/build, Playwright E2E 16 ports, và k6 Oversell/Load test đều **PASS** trên môi trường QA Docker cô lập.

---

## 15. Recommendations — Formal Improvement Proposals (`IMP-*`)

> **Phân loại Đề xuất sau Vòng Nghiệm thu (`2026-12-02`):**
> - **`ACCEPT` (Đưa vào kế hoạch — chờ tách engineering task, chưa sửa mã production trong phiên phân tích):** `IMP-PROD-001`, `IMP-SEC-001`, `IMP-SEC-002`, `IMP-OPS-001`, `IMP-DOC-001`.
> - **`DEFER` (Tạm hoãn để tách tiêu chí nghiệm thu riêng):** `IMP-ARCH-001` (tách riêng Redis, độ tin cậy Outbox và giới hạn Gateway thành các hạng mục có tiêu chí nghiệm thu độc lập).

### Lộ trình Nâng cấp Theo Giai đoạn (Phased Upgrade Roadmap)

| Phase | Mục tiêu | Danh sách Đề xuất | Quyết định Đưa vào Kế hoạch | Tiêu chí Hoàn tất (Exit Criteria) |
| :--- | :--- | :--- | :---: | :--- |
| **Phase 0 (Stop-Ship S0)** | Đóng lỗ hổng tài chính, bảo mật, thanh toán Storefront & SCA | `IMP-PROD-001`, `IMP-SEC-001`, `IMP-SEC-002` | **`ACCEPT`** | 0 Blocker tài chính/O2C, 0 Fail-Open secret, 0 High CVE; thay `CONTRACT07`/`CONTRACT09` bằng positive regression tests PASS |
| **Phase 1 (Stability & Ops)** | Mở khóa fresh-clone, Docker full-stack, gate & SQL migrations | `IMP-OPS-001` | **`ACCEPT`** *(SQL migrations cần quyết định riêng)* | `verify-project.ps1` & `docker compose up` chạy sạch 100%, `ERP.QA.PlatformTests` 16/16 PASS |
| **Phase 1B (Deferred Architecture)** | Nối dây Redis, độ tin cậy Outbox & giới hạn Gateway | `IMP-ARCH-001` | **`DEFER`** | Tách thành 3 hạng mục có AC riêng (Redis revocation sync, Outbox per-consumer retry, Gateway streaming limit) |
| **Phase 2 (Hardening & Gov)** | Chuẩn hóa Docs-as-Code & Chất lượng Test Suite | `IMP-DOC-001` | **`ACCEPT`** | Tài liệu khớp 100% mã nguồn, 0 broken link, 0 fake/mirror unit tests |

---

### `IMP-PROD-001` — Khắc phục luồng Thanh toán Storefront & Tính giá Server-Authoritative

| Trường | Chi tiết |
| :--- | :--- |
| **ID / Category / Priority** | `IMP-PROD-001` · `Product / Business Logic` · **Critical (P0)** |
| **Status** | **`ACCEPT` vào kế hoạch (chờ tách engineering task — chưa sửa mã production)** |
| **Current State & Verified Evidence** | (1) `CheckoutPage.jsx` L108–117 gọi `orderService.recordPayment` (`POST /api/payments`) cho đơn phi-COD sau `createOrder`; `PaymentsController.RecordPayment` gắn `[Authorize(Policy="order.orders.update")]` và `PermissionAuthorizationHandler` in-process trả `HasSucceeded = false` cho `CUSTOMER` (`CONTRACT07` AuditSnapshot, `BUG-O2C-01`; chưa chạy live HTTP để xác nhận mã `403`/trạng thái DB). (2) `OrdersController.Create` & `OrderAppService.CreateAsync` L79–126 tin trực tiếp `UnitPrice`, `LineDiscount`, `OrderDiscountAmount`, `TaxRate` từ client (`BUG-FIN-00`). |
| **Business & Technical Impact** | Khách hàng không thể thanh toán online (VietQR/MoMo/Card/Installment) trên Storefront; kẻ tấn công có thể mua mọi mặt hàng với giá `0 VND`. |
| **Proposed Solution** | (1) Tách luồng thanh toán Storefront sang **Payment Intent / Redirect Gateway + Webhook IPN** (`POST /api/payments/intents` cho `CUSTOMER` sở hữu đơn hàng, chỉ xác nhận đã thu tiền qua Webhook ký HMAC hợp lệ hoặc Staff POS có quyền `order.orders.update`). (2) Trong `OrderAppService.CreateAsync`, truy vấn đơn giá hiệu lực và thuế suất từ `ProductService`/Catalog snapshot, xác thực mã giảm giá ở server, và bỏ qua/chặn `UnitPrice`/`OrderDiscountAmount` client gửi với `CUSTOMER`. |
| **Risks & Mitigations** | *Rủi ro:* Tăng độ trễ tạo đơn thêm 1 lần gọi `ProductService`. *Giảm thiểu:* Cache bảng giá ngắn hạn (TTL 30–60s) qua Redis + fallback snapshot đồng bộ theo sự kiện. |
| **Estimated Effort** | `M` (`4–6` person-days: OrderService + ProductService price lookup + CheckoutPage UI + Integration Tests) |
| **Dependencies** | `IMP-OPS-001` (đồng bộ URL liên dịch vụ trong Docker), thiết kế sandbox cổng thanh toán (VNPay/VietQR) |
| **Expected Benefits** | Khôi phục 100% chuyển đổi thanh toán online Storefront; triệt tiêu rủi ro gian lận giá `0 VND`. |
| **Acceptance Criteria** | (1) `CUSTOMER` gửi `UnitPrice = 0` hoặc `OrderDiscountAmount = 999999999` bị server bác bỏ hoặc ghi đè đúng giá Catalog. (2) `CUSTOMER` hoàn tất checkout VietQR/COD từ đầu đến cuối không dính `403` và không treo giữ kho mồ côi. |

**So sánh Phương án (`IMP-PROD-001`):**

| Phương án | Đánh giá |
| :--- | :--- |
| **A. Status Quo (Giữ nguyên)** | Storefront phi-COD vỡ 100%, lộ gian lận giá `0 VND` — không thể Go-Live. |
| **B. Tối thiểu (Mở `POST /api/payments` cho `CUSTOMER`)** | **Cực kỳ nguy hiểm**: Khách hàng có thể tự gọi `POST /api/payments` báo đã thanh toán mà không chuyển tiền thật! |
| **C. Đề xuất (Payment Intent + Webhook IPN + Server Price Lookup)** | Đúng chuẩn bảo mật thương mại điện tử, tách rạch ròi thu tiền POS Staff vs thanh toán Online khách hàng, bảo vệ toàn vẹn doanh thu. |

---

### `IMP-SEC-001` — Fail-Closed Secrets, Revocation Middleware, Least-Privilege System JWT & Multi-Tenant BOLA

| Trường | Chi tiết |
| :--- | :--- |
| **ID / Category / Priority** | `IMP-SEC-001` · `Cybersecurity / IAM` · **Critical (P0)** |
| **Status** | **`ACCEPT` vào kế hoạch (chờ tách engineering task — chưa sửa mã production)** |
| **Current State & Verified Evidence** | (1) `PermissionAuthorization.cs` L345–357, `JwtTokenService.cs` L110–116, `PaymentAppService.cs` L180 dùng secret fallback cứng ở Production (`BUG-SEC-05`, `BUG-SEC-10`). (2) `CorrelationIdDelegatingHandler.cs` L82 gọi `GenerateSystemToken(_configuration)` không truyền `serviceName` -> cấp 12 quyền wildcard (`CONTRACT09`, `BUG-SEC-15`). (3) `PermissionAuthorizationHandler` bỏ qua `revoked_sid` trên `[Authorize]` trơn (`BUG-SEC-03`), dính Cache-Invalidation Inversion (`BUG-SEC-02`), `TenantContextMiddleware` cho khách `ISOLATED` spoof tenant (`BUG-SEC-01`), và `InventoryBalanceController.Reserve/Release` mở cho `CUSTOMER` (`BUG-SEC-06`). |
| **Business & Technical Impact** | Nguy cơ giả mạo JWT `SYS_ADMIN`, khóa sạch tồn kho toàn chuỗi (DoS), vượt rào đa thuê bao và chiếm quyền sau khi đã force-logout. |
| **Proposed Solution** | (1) Throw `InvalidOperationException` khi khởi động ngoài `Development` nếu thiếu `ERP_JWT_SECRET`/`Jwt:RsaPublicKeyPem` hoặc `ERP_WEBHOOK_HMAC_SECRET`. (2) Chuyển kiểm tra `iam:revoked_sid:{sid}` và `perm_ver` vào `JwtBearerEvents.OnTokenValidated` (kèm Redis dùng chung). (3) Truyền rõ `serviceName` theo từng `HttpClient`/Worker vào `CorrelationIdDelegatingHandler` để thực thi `GetLeastPrivilegeScopes`. (4) Nâng `/reserve`, `/release` lên `internal.system` + chặn tại Gateway; khóa cứng `TenantContext` cho khách `ISOLATED`; bổ sung `TenantContext` check cho `PaymentsController` và 6 services còn thiếu. |
| **Risks & Mitigations** | *Rủi ro:* Break môi trường local nếu lập trình viên chưa thiết lập secrets. *Giảm thiểu:* Giữ Dev fallback CHỈ khi `ASPNETCORE_ENVIRONMENT == "Development"` và cung cấp `.env.example` mẫu rõ ràng. |
| **Estimated Effort** | `L` (`6–8` person-days trên `ERP.BuildingBlocks` và 9 services) |
| **Dependencies** | `IMP-ARCH-001` (nối Redis dùng chung để `revoked_sid` và `perm_ver` đồng bộ đa service) |
| **Expected Benefits** | Đóng đồng loạt nhóm lỗ hổng bảo mật P0 (OWASP API1/API2/API5), đạt chuẩn cô lập Multi-Tenant Fail-Closed. |
| **Acceptance Criteria** | (1) Service từ chối khởi động ở `Production` khi thiếu JWT/Webhook secret. (2) Force-logout chặn được 100% endpoint `[Authorize]` trơn trong `< 1s` xuyên microservices. (3) Worker token chỉ mang đúng tập quyền `GetLeastPrivilegeScopes(serviceName)`. |

**So sánh Phương án (`IMP-SEC-001`):**

| Phương án | Đánh giá |
| :--- | :--- |
| **A. Status Quo** | Lộ khóa ký JWT/Webhook mặc định trong repo công khai; BOLA xuyên 8 tenant; khách khóa sạch kho. |
| **B. Chỉ vá cục bộ từng Controller** | Sót kiểm tra `revoked_sid` trên `[Authorize]` trơn và không ngăn được giả mạo JWT khi thiếu env secret. |
| **C. Đề xuất (Centralized BuildingBlocks Hardening + Controller Tenant Guards)** | Chuẩn hóa 1 lần tại `ERP.BuildingBlocks` (`OnTokenValidated`, Fail-Closed startup, scoped worker tokens) kết hợp đóng BOLA ở controller/SP. |

---

### `IMP-SEC-002` — Khắc phục Lỗ hổng Phụ thuộc NuGet (SCA Remediation) & Container Hardening

| Trường | Chi tiết |
| :--- | :--- |
| **ID / Category / Priority** | `IMP-SEC-002` · `DevSecOps / Supply Chain` · **Critical (P0)** |
| **Status** | **`ACCEPT` vào kế hoạch (vá phụ thuộc theo SCA; theo dõi CPM & container hardening bằng AC riêng)** |
| **Current State & Verified Evidence** | `dotnet list API/ERP_ELITE.sln package --vulnerable --include-transitive` báo 10 projects chứa `System.Security.Cryptography.Pkcs 8.0.1` (**High** `GHSA-846f-f764-76mx`, **Moderate** `GHSA-2fmv-rv2c-59x7`) và 2 projects chứa `Microsoft.IdentityModel.JsonWebTokens` / `System.IdentityModel.Tokens.Jwt 7.0.3` (**Moderate** `GHSA-59j7-ghrg-fj52`) (`BUG-SCA-01`). Đồng thời `API/Dockerfile.service` chạy runtime với quyền `root` và thiếu `HEALTHCHECK`. |
| **Business & Technical Impact** | Dễ bị khai thác DoS/lỗ hổng mật mã qua gói phụ thuộc đã có bản vá công khai; container chạy `root` mở rộng bán kính thiệt hại nếu bị RCE. |
| **Proposed Solution** | Nâng cấp bản vá `System.Security.Cryptography.Pkcs` (qua bản `Microsoft.Data.SqlClient` mới hơn hoặc pin bản vá an toàn), nâng cấp `Microsoft.AspNetCore.Authentication.JwtBearer` / `System.IdentityModel.Tokens.Jwt` lên nhánh đã vá `GHSA-59j7-ghrg-fj52`, thêm `Directory.Packages.props` (Central Package Management), và bổ sung `USER $APP_UID` + `HEALTHCHECK` trong `API/Dockerfile.service`. |
| **Risks & Mitigations** | *Rủi ro:* Thay đổi hành vi minor của `Microsoft.IdentityModel.*` 8.x khi parse JWT claims. *Giảm thiểu:* Chạy full `ERP.UnitTests` + `ERP.QaAuditTests` và kiểm tra claim mapping (`sub`, `role`, `org_id`). |
| **Estimated Effort** | `S` (`1–2` person-days) |
| **Dependencies** | Không có |
| **Expected Benefits** | `0` lỗ hổng High/Moderate trên toàn bộ giải pháp `.NET`; nâng chuẩn an toàn container chuẩn CIS Docker Benchmark. |
| **Acceptance Criteria** | `dotnet list API/ERP_ELITE.sln package --vulnerable --include-transitive` báo `0` gói vulnerable; `docker inspect` xác nhận container không chạy `UID 0`. |

**So sánh Phương án (`IMP-SEC-002`):**

| Phương án | Đánh giá |
| :--- | :--- |
| **A. Status Quo** | Duy trì lỗ hổng High CVE công khai trên 10 microservices và container chạy quyền `root`. |
| **B. Chỉ pin riêng từng `.csproj`** | Dễ lệch phiên bản giữa 12 projects (như hiện tại `API` dùng `SqlClient 6.1.4` còn `QA` dùng `5.2.2`). |
| **C. Đề xuất (Central Package Management + Bản vá SCA + Non-root Dockerfile)** | Đồng nhất phiên bản toàn repo, dễ tự động quét SCA trong CI, loại bỏ ngay 3 advisories GHSA. |

---

### `IMP-OPS-001` — Khôi phục Khả năng Reproducible Build, Fresh-Clone Onboarding & Docker Stack Hoàn chỉnh

| Trường | Chi tiết |
| :--- | :--- |
| **ID / Category / Priority** | `IMP-OPS-001` · `DevOps / SRE` · **Critical (P0)** |
| **Status** | **`ACCEPT` vào kế hoạch (cách cung cấp SQL migrations cần quyết định riêng của Project Owner)** |
| **Current State & Verified Evidence** | `scripts/verify-project.ps1 -Quick` fail **33 lỗi** (32 tệp `SQL/` + `WEB/.env` bị `.gitignore`); `deploy.manifest.json` lặp `03_MultiStore_SingleIndustry_Ecosystem.sql` (L28 & L30); `docker-compose.yml` thiếu `ERP_JWT_SECRET`, `ERP_WEBHOOK_HMAC_SECRET`, `Services__CrmBaseUrl`, `Services__AccountingBaseUrl`, `Services__PlatformBaseUrl`, `Services__PurchaseBaseUrl`, SQL bootstrap; `ERP.QA.PlatformTests` fail `2/16` vì thiếu `SQL/` và fail `ACC02` nếu chưa build `Release` (`BUG-OPS-01`, `CONTRACT08`). |
| **Business & Technical Impact** | Bất kỳ lập trình viên mới hoặc pipeline CI nào clone repo về đều **không thể dựng DB, không thể chạy `npm run verify`, và Docker Compose bị đứt toàn bộ luồng liên dịch vụ**. |
| **Proposed Solution** | (1) Quản lý DDL/SP bằng công cụ migration có kiểm soát phiên bản (VD: DbUp / Flyway / tách thư mục `migrations/` an toàn không chứa dữ liệu nhạy cảm) thay vì gitignore toàn bộ `SQL/`. (2) Xóa dòng trùng trong `deploy.manifest.json`, cho phép `verify-project.ps1` kiểm tra `WEB/.env.example` khi chưa có `WEB/.env`. (3) Bổ sung đầy đủ env vars liên dịch vụ, secrets bắt buộc (`${ERP_JWT_SECRET:?...}`), `sql-init` service, và `depends_on: condition: service_healthy` trong `docker-compose.yml`. (4) Bổ sung CI workflow (build, test, SCA, lint). |
| **Risks & Mitigations** | *Rủi ro:* Lộ dữ liệu thật nếu đưa file seed chứa PII vào Git. *Giảm thiểu:* Chỉ version hóa DDL/SP và synthetic seed ẩn danh 100%, giữ tuyệt đối các file `.env`/secret trong `.gitignore`. |
| **Estimated Effort** | `M` (`3–5` person-days) |
| **Dependencies** | Quyết định của Project Owner về chính sách lưu trữ DDL/SP trong Git |
| **Expected Benefits** | 1-command onboarding (`docker compose up` & `npm run verify` xanh 100%), mở khóa toàn bộ QA E2E/Concurrency/k6 tests. |
| **Acceptance Criteria** | Trên bản fresh clone: `npm run verify` trả `exit 0`; `docker compose up -d` dựng đủ 9 DBs + 10 services healthy; `ERP.QA.PlatformTests` đạt `16/16 PASS`. |

**So sánh Phương án (`IMP-OPS-001`):**

| Phương án | Đánh giá |
| :--- | :--- |
| **A. Status Quo** | Fresh clone luôn fail `verify-project.ps1` (33 lỗi), không chạy được Docker stack lẫn SQL QA tests. |
| **B. Chỉ phát hành file `.bak` thủ công ngoài Git** | Khó diff/review PR Stored Procedures, dễ lệch schema giữa dev và CI/Staging. |
| **C. Đề xuất (Versioned SQL Migrations + Complete Docker Compose + CI Gate)** | Đúng chuẩn GitOps/Docs-as-Code, tái lập 100% môi trường QA cô lập trong vài phút. |

---

### `IMP-ARCH-001` — Nối dây Hạ tầng Phân tán Thực tế (Redis Distributed Cache, Outbox Fail-Closed & Event Bus)

| Trường | Chi tiết |
| :--- | :--- |
| **ID / Category / Priority** | `IMP-ARCH-001` · `Solution Architecture` · **High (P1)** |
| **Status** | **`DEFER` (Tách Redis, độ tin cậy Outbox và giới hạn Gateway thành các hạng mục có AC riêng)** |
| **Current State & Verified Evidence** | `docker-compose.yml` khởi chạy Redis, RabbitMQ, Meilisearch nhưng: (1) `0` lời gọi `AddStackExchangeRedisCache` trong toàn bộ `API/` (`CONTRACT08`), khiến `HybridCacheService` chỉ chạy `IMemoryCache` local và thu hồi phiên/quyền không lan tỏa sang 8 service còn lại; (2) `OutboxRelayWorker.cs` L108–161 nuốt lỗi HTTP tới CRM/Accounting/Platform rồi vẫn gọi `MarkOutboxProcessedAsync(id, true, null)` (`BUG-DIST-01`); (3) `InventoryService` không có Outbox Worker; (4) `ApiGateway` chứa RateLimiter/unhealthyNodes trong bộ nhớ và lỗi chunked DoS (`BUG-GW-01`, `BUG-GW-02`). |
| **Business & Technical Impact** | Mất vĩnh viễn bút toán kế toán/điểm loyalty khi service đích tạm bận; không thể scale ngang > 1 instance; tốn tài nguyên container Redis/RabbitMQ/Meilisearch không sử dụng. |
| **Proposed Solution** | (1) Đăng ký `AddStackExchangeRedisCache` dùng chung trong `ERP.BuildingBlocks` cho các service dùng `IAppCacheService` và `PermissionAuthorizationHandler`. (2) Sửa `OutboxRelayWorker` theo nguyên tắc **Fail-Closed per consumer** (hoặc tách Outbox delivery state theo từng đích / chuyển sang AMQP consumer thật qua RabbitMQ + DLQ). (3) Chặn chunked body > 15MB bằng streaming counter trong `ApiGateway`, ẩn `X-Upstream-Node` & cấu hình CORS/health từ `appsettings`. (4) Bật hoặc loại bỏ Meilisearch/RabbitMQ rõ ràng để tránh hạ tầng "chết". |
| **Risks & Mitigations** | *Rủi ro:* Tăng phức tạp vận hành broker nếu chuyển sang AMQP sớm. *Giảm thiểu:* Bước 1 nối Redis + sửa Outbox per-target retry ngay (effort thấp); Bước 2 bật AMQP consumer khi lưu lượng yêu cầu. |
| **Estimated Effort** | `L` (`5–8` person-days) |
| **Dependencies** | `IMP-OPS-001` |
| **Expected Benefits** | Đảm bảo độ tin cậy tài chính `at-least-once` + idempotent inbox, mở khóa horizontal scaling và thu hồi phiên tức thời toàn cụm. |
| **Acceptance Criteria** | (1) Tắt tạm `AccountingService` -> `OutboxRelayWorker` giữ trạng thái `Pending`/retry và hạch toán đủ khi `AccountingService` bật lại (0 mất sự kiện). (2) Gửi chunked payload 16MB qua `ApiGateway` trả `413 Payload Too Large` không tăng RAM. |

**So sánh Phương án (`IMP-ARCH-001`):**

| Phương án | Đánh giá |
| :--- | :--- |
| **A. Status Quo** | Mất sự kiện GL/Loyalty khi service đích chập chờn; session revocation không hoạt động ngoài `IdentityService`. |
| **B. Bỏ hẳn Redis/RabbitMQ/Meilisearch khỏi Docker** | Giảm lãng phí tài nguyên nhưng vẫn không giải quyết đồng bộ revocation xuyên microservices và mất sự kiện Outbox. |
| **C. Đề xuất (Nối Redis thực + Outbox Fail-Closed + Gateway Streaming Guard)** | Khớp kiến trúc đã cam kết, xử lý triệt để mất dữ liệu và cho phép mở rộng đa node. |

---

### `IMP-DOC-001` — Đồng bộ Docs-as-Code & Khắc phục 16 Fake/Mirror Unit Tests

| Trường | Chi tiết |
| :--- | :--- |
| **ID / Category / Priority** | `IMP-DOC-001` · `Documentation & QA Governance` · **Medium (P2)** |
| **Status** | **`ACCEPT` vào kế hoạch (chờ tách engineering task — chưa sửa mã production)** |
| **Current State & Verified Evidence** | (1) `README.md` L10 & L21 mô tả sai `ApiGateway` dùng YARP + xác thực JWT/RBAC tại Gateway (`CONTRACT10`, `BUG-DOC-01`). (2) `docs/README.md` L13 & L25–28 chứa liên kết chết tới 5 tệp đã bị `.gitignore`. (3) `QA/BUG_REGISTER.md` (`BUG-QA-01`) ghi nhận 16 unit tests trong `ERP.UnitTests` không gọi production code (mirror/fake tests). |
| **Business & Technical Impact** | Gây hiểu nhầm kiến trúc khi audit/onboarding; báo cáo tỉ lệ pass unit test bị thổi phồng ảo. |
| **Proposed Solution** | Cập nhật `README.md` và `docs/README.md` khớp 100% mã nguồn thực tế, thêm kiểm tra broken-link markdown vào CI, và thay thế toàn bộ mirror tests trong `ERP.UnitTests` bằng test gọi trực tiếp production assemblies kèm đo code coverage (`coverlet`). |
| **Risks & Mitigations** | *Rủi ro:* Thấp. *Giảm thiểu:* Rà soát PR tài liệu song song với PR mã nguồn. |
| **Estimated Effort** | `S` (`2–3` person-days) |
| **Dependencies** | Không có |
| **Expected Benefits** | Tài liệu đáng tin cậy làm Single Source of Truth; bộ kiểm thử phản ánh đúng chất lượng mã nguồn thực. |
| **Acceptance Criteria** | `0` broken Markdown links trong `README.md` & `docs/README.md`; `0` mirror/fake tests trong `ERP.UnitTests`; có báo cáo Coverlet line/branch coverage. |

**So sánh Phương án (`IMP-DOC-001`):**

| Phương án | Đánh giá |
| :--- | :--- |
| **A. Status Quo** | Lệch tài liệu tiếp tục tích tụ, gây rủi ro khi bàn giao vận hành/kiểm toán. |
| **B. Chỉ sửa `README.md` thủ công** | Không ngăn được liên kết chết hoặc fake tests quay lại ở các sprint sau. |
| **C. Đề xuất (Docs-as-Code sync + CI Link Check + Real Tests + Coverlet)** | Duy trì tính trung thực bền vững của cả tài liệu lẫn hệ thống kiểm thử. |

---

## 16. References & Appendices

### 16.1. Danh sách Tệp Mã nguồn & Tài liệu Đã Xác minh Trực tiếp
- **Root & Operations**: `README.md`, `.gitignore`, `package.json`, `deploy.manifest.json`, `docker-compose.yml`, `scripts/verify-project.ps1`, `API/Dockerfile.service`.
- **Gateway & BuildingBlocks**: `API/API_GATEWAY/ApiGateway/ApiGateway.csproj`, `API/API_GATEWAY/ApiGateway/Program.cs`, `API/API_GATEWAY/ApiGateway/appsettings.json`, `API/INFRASTRUCTURE/ERP.BuildingBlocks/Security/Authorization/PermissionAuthorization.cs`, `API/INFRASTRUCTURE/ERP.BuildingBlocks/Tenancy/TenantContext.cs`, `API/INFRASTRUCTURE/ERP.BuildingBlocks/Middleware/CorrelationIdMiddleware.cs`, `API/INFRASTRUCTURE/ERP.BuildingBlocks/Security/InternalServiceTokenHelper.cs`, `API/INFRASTRUCTURE/ERP.BuildingBlocks/Messaging/RabbitMqEventPublisher.cs`, `API/INFRASTRUCTURE/ERP.BuildingBlocks/Caching/HybridCacheService.cs`.
- **Microservices**: `API/ORDER_SERVICE/OrderService/Program.cs`, `API/ORDER_SERVICE/OrderService/appsettings.json`, `API/ORDER_SERVICE/OrderService/Controllers/OrdersController.cs`, `API/ORDER_SERVICE/OrderService/Controllers/PaymentsController.cs`, `API/ORDER_SERVICE/OrderService/Services/OrderAppService.cs`, `API/ORDER_SERVICE/OrderService/Services/PaymentAppService.cs`, `API/ORDER_SERVICE/OrderService/Workers/OrderBackgroundWorkers.cs`, `API/INVENTORY_SERVICE/InventoryService/Controllers/InventoryBalanceController.cs`, `API/IDENTITY_SERVICE/IdentityService/IdentityService/Program.cs`, `API/PRODUCT_SERVICE/ProductService/Services/MeilisearchSyncService.cs`.
- **Frontend**: `WEB/package.json`, `WEB/src/modules/shop/pages/CheckoutPage.jsx`, `WEB/src/services/orderService.js`, `WEB/src/services/apiClient.js`.
- **QA & Docs**: `docs/README.md`, `QA/BUG_REGISTER.md`, `QA/PRODUCTION_READINESS.md`, `QA/automation/dotnet/ERP.QaAuditTests/ApiContractAndGatewayAuditTests.cs`, `QA/automation/dotnet/ERP.QaAuditTests/SecurityAndMultiTenantAuditTests.cs`, `QA/automation/dotnet/ERP.QaAuditTests/ProjectAnalysisAuditTests.cs`, `QA/tests/ERP.QA.PlatformTests/PlatformSelfTests.cs`, `QA/src/ERP.QA.RunnerAdapters/RunnerAdapters.cs`.
- **Root Solution (Mới bổ sung cho Gate)**: `ERP_ELITE.sln` (tại thư mục gốc workspace, tham chiếu đúng 12 projects của `API/ERP_ELITE.sln` gồm `ERP.UnitTests`).

---

### 16.2. Phụ lục Log Thực thi Gốc (Raw Verification Logs — Tái xác minh độc lập QA-02)

Toàn bộ các lệnh dưới đây được **QA-02** chạy trực tiếp tại thư mục gốc workspace:  
`E:\SRC_TOOL\AI-Agent-Studio-v0.3-src\AI-Agent-Studio-v03\data\runs\8ae240c5540443b5befd922b75b53e6c\workspace`  
trên nhánh `agentstudio/8ae240c5540443b5befd922b75b53e6c` (base commit `031ad583dd4206f71e0ab70ff04e93703619f5bd`, user `hieu`).

#### 0. Trạng thái Git & Working Tree trước/sau xác minh
```text
$ git rev-parse HEAD
031ad583dd4206f71e0ab70ff04e93703619f5bd
$ git branch --show-current
agentstudio/8ae240c5540443b5befd922b75b53e6c
$ git status --short
 M QA/BUG_REGISTER.md
?? ERP_ELITE.sln
?? QA/automation/dotnet/ERP.QaAuditTests/ProjectAnalysisAuditTests.cs
?? docs/QA02_PROJECT_ANALYSIS_REPORT.md
```

#### A. Build Gates (`dotnet build`)
```text
=== ROOT BUILD: dotnet build --nologo -v minimal ===
  ERP.BuildingBlocks -> ...\API\INFRASTRUCTURE\ERP.BuildingBlocks\bin\Debug\net8.0\ERP.BuildingBlocks.dll
  SettingsService -> ...\API\SETTINGS_SERVICE\SettingsService\bin\Debug\net8.0\SettingsService.dll
  CrmService -> ...\API\CRM_SERVICE\CrmService\bin\Debug\net8.0\CrmService.dll
  ApiGateway -> ...\API\API_GATEWAY\ApiGateway\bin\Debug\net8.0\ApiGateway.dll
  PurchaseService -> ...\API\PURCHASE_SERVICE\PurchaseService\bin\Debug\net8.0\PurchaseService.dll
  AccountingService -> ...\API\ACCOUNTING_SERVICE\AccountingService\bin\Debug\net8.0\AccountingService.dll
  PlatformService -> ...\API\PLATFORM_SERVICE\PlatformService\bin\Debug\net8.0\PlatformService.dll
  OrderService -> ...\API\ORDER_SERVICE\OrderService\bin\Debug\net8.0\OrderService.dll
  InventoryService -> ...\API\INVENTORY_SERVICE\InventoryService\bin\Debug\net8.0\InventoryService.dll
  ProductService -> ...\API\PRODUCT_SERVICE\ProductService\bin\Debug\net8.0\ProductService.dll
  IdentityService -> ...\API\IDENTITY_SERVICE\IdentityService\IdentityService\bin\Debug\net8.0\IdentityService.dll
  ERP.UnitTests -> ...\API\TESTS\ERP.UnitTests\bin\Debug\net8.0\ERP.UnitTests.dll
Build succeeded.
    0 Warning(s)
    0 Error(s)
Time Elapsed 00:00:14.46
ROOT_BUILD_EXIT=0

=== API DEBUG BUILD: dotnet build API/ERP_ELITE.sln --nologo -v minimal ===
Build succeeded.
    0 Warning(s)
    0 Error(s)
Time Elapsed 00:00:07.74
API_DEBUG_EXIT=0

=== API RELEASE BUILD: dotnet build API/ERP_ELITE.sln -c Release --nologo -v minimal ===
Build succeeded.
    0 Warning(s)
    0 Error(s)
Time Elapsed 00:00:10.76
API_RELEASE_EXIT=0

=== QA BUILD: dotnet build QA/src/ERP.QA.sln --nologo -v minimal ===
  ERP.QA.Domain / Contracts / RunnerAdapters / Application / Infrastructure / Worker / PlatformTests / Api -> 8/8 DLLs built
Build succeeded.
    0 Warning(s)
    0 Error(s)
Time Elapsed 00:00:12.10
QA_BUILD_EXIT=0
```

#### B. Test Suites (`dotnet test`)
```text
=== ROOT TEST: dotnet test --no-build --nologo -v minimal ===
Test run for ...\API\TESTS\ERP.UnitTests\bin\Debug\net8.0\ERP.UnitTests.dll (.NETCoreApp,Version=v8.0)
A total of 1 test files matched the specified pattern.
Passed!  - Failed:     0, Passed:    91, Skipped:     0, Total:    91, Duration: 995 ms - ERP.UnitTests.dll (net8.0)
ROOT_TEST_EXIT=0

=== UNIT TESTS: dotnet test API/TESTS/ERP.UnitTests/ERP.UnitTests.csproj --no-build --nologo -v minimal ===
Passed!  - Failed:     0, Passed:    91, Skipped:     0, Total:    91, Duration: 473 ms - ERP.UnitTests.dll (net8.0)
UNIT_TEST_EXIT=0

=== QA AUDIT ALL: dotnet test QA/automation/dotnet/ERP.QaAuditTests/ERP.QaAuditTests.csproj --nologo -v minimal ===
Passed!  - Failed:     0, Passed:    28, Skipped:     0, Total:    28, Duration: 1 s - ERP.QaAuditTests.dll (net8.0)
AUDIT_ALL_EXIT=0

=== QA AUDIT SNAPSHOT: dotnet test QA/automation/dotnet/ERP.QaAuditTests/ERP.QaAuditTests.csproj --no-build --nologo -v minimal --filter "Category=AuditSnapshot" ===
Passed!  - Failed:     0, Passed:     5, Skipped:     0, Total:     5, Duration: 194 ms - ERP.QaAuditTests.dll (net8.0)
AUDIT_SNAP_EXIT=0

=== QA AUDIT NON-EXCLUDED: dotnet test QA/automation/dotnet/ERP.QaAuditTests/ERP.QaAuditTests.csproj --no-build --nologo -v minimal --filter "RegressionGate!=Excluded" ===
Passed!  - Failed:     0, Passed:    23, Skipped:     0, Total:    23, Duration: 401 ms - ERP.QaAuditTests.dll (net8.0)
AUDIT_REG_EXIT=0

=== QA PLATFORM TESTS: dotnet test QA/tests/ERP.QA.PlatformTests/ERP.QA.PlatformTests.csproj --no-build --nologo -v minimal ===
[xUnit.net 00:00:02.01]     ERP.QA.PlatformTests.AdvancedEngineSelfTests.ApiContractTestCaseGenerator_ParsesRealErpCodebase_And_DetectsZeroDataAnnotations [FAIL]
  Error Message: Expected >=50 SQL constraints, found 0
[xUnit.net 00:00:07.39]     ERP.QA.PlatformTests.PlatformSelfTests.ACC15_SystemDiscovery_ScansRealErpWorkspaceAndProducesCatalogCounts [FAIL]
  Error Message: Expected >=180 SPs, found 0
Failed!  - Failed:     2, Passed:    14, Skipped:     0, Total:    16, Duration: 6 s - ERP.QA.PlatformTests.dll (net8.0)
PLATFORM_TEST_EXIT=1
```

#### C. Project Quality Gate (`scripts/verify-project.ps1 -Quick`)
```text
=== ERP ELITE - Project & Deploy Verification ===
[1/6] Checking scripts/*.ps1 (Pure ASCII + Parser)...
[2/6] Checking deploy.manifest.json integrity...
  [FAIL] [MANIFEST] Missing SQL bootstrap file: SQL/Table/IdentityDb_01_Tables.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Table/CatalogDb_01_Tables.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Table/InventoryDb_01_Tables.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Table/OrderDb_01_Tables.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Table/Purchase_Crm_01_Tables.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Table/SettingsDb_01_Tables.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Indexing/index.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Table/Dữ liệu mẫu/00_MultiIndustry_Seed_AllDb.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Table/01_MultiOrg_Tenant_Upgrade.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Table/02_Iam_Authorization_Upgrade.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Table/03_MultiStore_SingleIndustry_Ecosystem.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Table/Dữ liệu mẫu/02_Scraped_Catalog_Seed.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Table/03_MultiStore_SingleIndustry_Ecosystem.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Table/04_V4_Workflows_Serial_Fefo_Reports.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Table/05_V5_Events_Cogs_SupplierAp_Rls.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Table/06_V6_PlatformDb_Level4.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Table/07_V6_AccountingDb_Level4.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Table/08_V6_Iam_Security_Hardening.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Table/09_V6_Catalog_Industry_Cleanup.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Table/10_V6_Catalog_Category_Consolidation.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Table/11_V6_Category_And_Formula_Pricing.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Table/12_V6_Strict_Tenant_Industry_Isolation.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Table/13_V6_MasterData_Business_Enrichment.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Func/02_Auth.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Func/02_Iam_Admin.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Func/03_Master.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Func/04_CRM.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Func/05_Inventory_Api_Queries.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Func/06_InventoryReceipt_Procedures.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Func/06_Purchase.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Func/07_Sales.sql
  [FAIL] [MANIFEST] Missing SQL script: SQL/Func/08_Settings.sql
[3/6] Checking Gateway port consistency...
  [FAIL] [PORT-SYNC] Missing file: WEB/.env
[4/6] Checking Zero Inline T-SQL rule across API/**/*.cs...
[5/6] Skipped dotnet build/test (-Quick)
[6/6] Skipped WEB lint/build (-Quick)

=== VERIFICATION FAILED (33 issue(s)) ===
VERIFY_QUICK_EXIT=1
```

#### D. NuGet SCA Scans (`dotnet list ... package --vulnerable --include-transitive`)
```text
=== dotnet list API/ERP_ELITE.sln package --vulnerable --include-transitive (SCA_API_EXIT=0) ===
Project `ERP.BuildingBlocks` [net8.0]:
  > Microsoft.IdentityModel.JsonWebTokens      7.0.3   Moderate  https://github.com/advisories/GHSA-59j7-ghrg-fj52
  > System.IdentityModel.Tokens.Jwt            7.0.3   Moderate  https://github.com/advisories/GHSA-59j7-ghrg-fj52
Project `ApiGateway` [net8.0]:
  > Microsoft.IdentityModel.JsonWebTokens      7.0.3   Moderate  https://github.com/advisories/GHSA-59j7-ghrg-fj52
  > System.IdentityModel.Tokens.Jwt            7.0.3   Moderate  https://github.com/advisories/GHSA-59j7-ghrg-fj52
Projects `IdentityService`, `ProductService`, `InventoryService`, `OrderService`, `PurchaseService`,
`CrmService`, `ERP.UnitTests`, `SettingsService`, `PlatformService`, `AccountingService` (10 projects) [net8.0]:
  > System.Security.Cryptography.Pkcs          8.0.1   High      https://github.com/advisories/GHSA-846f-f764-76mx
                                                       Moderate  https://github.com/advisories/GHSA-2fmv-rv2c-59x7

=== dotnet list QA/src/ERP.QA.sln package --vulnerable --include-transitive (SCA_QA_EXIT=0) ===
The given project `ERP.QA.Domain` has no vulnerable packages given the current sources.
The given project `ERP.QA.Contracts` has no vulnerable packages given the current sources.
The given project `ERP.QA.RunnerAdapters` has no vulnerable packages given the current sources.
The given project `ERP.QA.Application` has no vulnerable packages given the current sources.
The given project `ERP.QA.Infrastructure` has no vulnerable packages given the current sources.
The given project `ERP.QA.Api` has no vulnerable packages given the current sources.
The given project `ERP.QA.Worker` has no vulnerable packages given the current sources.
The given project `ERP.QA.PlatformTests` has no vulnerable packages given the current sources.
```

#### E. Toolchain & Blocked Dependency Verification (QA-02 Shell: `USER=hieu`)
```text
USER    : hieu
dotnet  : 10.0.300
node    : v26.13.1 | npm : 11.20.0
python  : NOT ON PATH (CommandNotFoundException; per-user install under C:\Users\Administrator\AppData\Local\Programs\Python\Python312\python.exe -> Access is denied for user hieu)
py      : NOT ON PATH (CommandNotFoundException)
k6      : C:\Program Files\k6\k6.exe
Paths   : root/node_modules=False, WEB/node_modules=False, QA/web/node_modules=False, scripts/scraper/.venv=False, SQL/=False, WEB/.env=False
```
