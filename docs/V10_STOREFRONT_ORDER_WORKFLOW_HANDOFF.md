# ERP ELITE V10.0 — QA HANDOFF: STOREFRONT ORDER REQUEST WORKFLOW & ADMIN FULFILLMENT WORKBENCH

| Trường thông tin | Giá trị |
| --- | --- |
| **Document ID** | `ERP-HND-010` |
| **Document Title** | QA Handoff — ERP ELITE V10.0 (`ERP-SPEC-004` / `IMP-BIZ-001` + QA Round 1 Defect Fixes) |
| **Version** | `1.1.0` |
| **Status** | `Review` (Vòng 2 — Sẵn sàng tái kiểm độc lập bởi `QA-02`) |
| **Author** | `DEV-01` |
| **Reviewer** | `QA-02` / `Project Owner` |
| **Branch** | `feat/v10-storefront-order-request-admin-fulfillment` |
| **Baseline Reference** | `ERP-SPEC-004` (`IMP-BIZ-001 v1.0.0`), `QA-REVIEW-V10-001` |

---

## 01. Mục tiêu nhiệm vụ (Task Objective)

Chuyển đổi toàn diện quy trình đặt hàng Storefront theo đặc tả `ERP-SPEC-004` từ mô hình **"Khách tự đặt — tự chuyển khoản ngay"** sang mô hình **"Khách gửi Yêu cầu Đặt hàng (Deferred Reserve) -> Đổ về Admin -> Nhân viên gọi xác nhận & vận hành trọn vòng đời"**:

1. **Khách hàng Storefront**: Tự đăng ký tài khoản mới (`POST /api/auth/register-customer`) hoặc đăng nhập -> Giỏ hàng -> Gửi yêu cầu đặt hàng (`POST /api/orders`, `Channel = WEB`, trạng thái `PENDING_CONFIRMATION`, chưa giữ tồn kho, không hiện QR đòi chuyển khoản ngay) -> Theo dõi đơn thật tại `/account` (`GET /api/orders/my-orders`, Zero-IDOR) và tự hủy khi chưa xác nhận.
2. **Quản trị / Nhân viên Admin (`/admin/orders/list`)**: Hàng đợi **"Đơn Web chờ xác nhận"** có badge đếm số đơn mới -> Gọi điện xác nhận khách -> **Xác nhận đơn & Giữ tồn kho** (`POST /api/orders/{id}/confirm`) -> **Thu tiền đa phương thức** (Tiền mặt / VietQR có mã QR gửi khách / Thẻ / COD) -> **Xuất kho & Giao hàng** (Serial/IMEI, mã vận đơn) -> **Hoàn tất đơn** (`POST /api/orders/{id}/complete`) -> **Xuất Hóa đơn GTGT** & **In Phiếu đúng ngành** (`ReceiptPrintModal`).

---

## 02. Yêu cầu & Tiêu chí nghiệm thu (Requirements & Acceptance Criteria)

| Mã AC | Mô tả yêu cầu | Trạng thái |
| --- | --- | --- |
| `AC-W01` | Khách hàng tự đăng ký tài khoản mới trên `/account/login` (`POST /api/auth/register-customer`), tự động đăng nhập với `AccountType = 'CUSTOMER'` & 0 quyền Staff; trùng SĐT/username trả `409 Conflict`. | `IMPLEMENTED` |
| `AC-W02` | Storefront `/checkout` gửi yêu cầu đặt hàng không gọi `POST /api/payments`, không hiện `VietQrPaymentBox`; đơn tạo ở `OrderStatus = 'PENDING_CONFIRMATION'`, `PaymentStatus = 'UNPAID'`, `ExpiresAtUtc = NULL`, chưa giữ tồn kho, chưa cộng doanh thu BI. | `IMPLEMENTED` |
| `AC-W03` | `/account` gọi `GET /api/orders/my-orders` (bỏ `SEED_ORDERS` giả), hiện Empty State sạch khi chưa có đơn; xem chi tiết & hủy yêu cầu khi còn `PENDING_CONFIRMATION`; chống IDOR fail-closed theo `OrganizationId` + `CustomerRef`. | `IMPLEMENTED` |
| `AC-W04` | `/admin/orders/list` hiển thị tab **"Đơn Web chờ xác nhận"** kèm bộ đếm từ DB (`PendingWebCount`); Admin chọn kho xuất, chỉnh phí ship/chiết khấu/ghi chú và bấm **Xác nhận đơn** (`POST /api/orders/{id}/confirm`) -> Saga giữ chỗ tồn kho & chuyển `CONFIRMED`. | `IMPLEMENTED` |
| `AC-W05` | Modal Thu tiền đa phương thức trên Admin (Tiền mặt / VietQR có `VietQrPaymentBox` / Thẻ / COD) gọi `POST /api/payments` (giữ nguyên quyền Staff `order.orders.update`). | `IMPLEMENTED` |
| `AC-W06` | Modal Xuất kho & Giao hàng (`POST /api/orders/{id}/ship`, hỗ trợ Serial/IMEI, ĐVVC, mã vận đơn) + nút Chốt hoàn tất (`POST /api/orders/{id}/complete`). | `IMPLEMENTED` |
| `AC-W07` | Tích hợp `ReceiptPrintModal` đúng ngành (V9) + `Xuất Hóa đơn GTGT` ngay trên Order Fulfillment Workbench; đóng lỗi 404 `DEF-CHECKOUT-002` (đổi `<Link to="/shop">` thành `<Link to="/products">`). | `IMPLEMENTED` |
| `AC-W08` | Kênh `POS` & `POS_FORMULA` giữ nguyên 100% tương thích ngược; `verify-project.ps1 -Quick` (`5/5 PASS`), Release build `0W/0E`, xUnit `216/216 PASS`, `QA.PlatformTests` `16/16 PASS`, SQL `18_V10` rerunnable 2x + 8 smoke tests PASS. | `IMPLEMENTED` |

---

## 03. Tóm tắt triển khai (Implementation Summary)

1. **Database (`SQL/Table/18_V10_StorefrontOrderWorkflow_And_AdminFulfillment.sql` — local ignored by Git, registered in `deploy.manifest.json`)**:
   - `Shop_IdentityDb`: Tạo idempotent role `CUSTOMER` (0 quyền Staff) và SP `iam.usp_Customer_Register` kiểm tra trùng `NormalizedUsername` toàn cục & trùng `PhoneNumber` theo chế độ `ISOLATED` / `ECOSYSTEM_SSO` (`THROW 50003`).
   - `Shop_OrderDb`: Bổ sung 4 cột additive trên `ord.SalesOrders` (`PreferredPaymentMethod`, `ConfirmedBy`, `ConfirmedAtUtc`, `AdminNote`) + 2 non-clustered indexes; tạo TVP `ord.tt_OrderConfirmLineReserve`; nâng cấp `ord.usp_Order_Create` (kênh `WEB` -> `PENDING_CONFIRMATION`, `ExpiresAtUtc = NULL`); tạo mới `ord.usp_Order_Confirm`, `ord.usp_Order_Complete`, `ord.usp_Order_GetByCustomer`; nâng cấp `ord.usp_Order_GetPaged` bổ sung RS3 bộ đếm hàng đợi; cập nhật `ord.usp_Report_SalesAndCogs` & `ord.usp_Dashboard_SalesOverview` loại trừ `PENDING_CONFIRMATION` khỏi doanh thu BI.
2. **Backend (`.NET 8.0`, 100% Stored Procedures)**:
   - `ERP.BuildingBlocks`: Bổ sung `ConflictException` (`HTTP 409`, `ErrorCodes.Conflict`).
   - `IdentityService`: Bổ sung `RegisterCustomerRequest`, `AuthRepository.RegisterCustomerAsync`, `AuthService.ValidateCustomerRegistrationInput` & `RegisterCustomerAsync` (PBKDF2-HMAC-SHA256, map `50003 -> 409`, best-effort đồng bộ CRM qua `CrmInternalApi`, cấp ngay JWT `AccountType = CUSTOMER`), endpoint `POST /api/auth/register-customer`.
   - `OrderService`: Cập nhật `OrderDomainRules` (`PENDING_CONFIRMATION` state machine + `IsDeferredReserveChannel` + `CanCustomerCancelOrder` + `RequiresInventoryReleaseOnCancel`); nâng cấp `OrderAppService.CreateAsync` (Deferred Reserve cho kênh `WEB`), `CancelAsync` (không gọi Release khi chưa giữ kho), bổ sung `ConfirmAsync` (Saga Reserve tại kho Admin chọn + bù trừ nếu lỗi), `CompleteAsync`, và 3 Customer Self-Service methods (`GetMyOrdersPagedAsync`, `GetMyOrderByIdAsync`, `CancelMyOrderAsync` — Zero-IDOR); ép `request.Channel = "WEB"` cho caller `CUSTOMER` trong `OrdersController.Create`.
3. **Frontend (`WEB/` — React 19 + Custom CSS Tokens)**:
   - `TenantAuthContext.jsx` + `CustomerLoginPage.jsx`: Tab **Đăng nhập** | **Đăng ký tài khoản mới** kết nối `POST /api/auth/register-customer`.
   - `CheckoutPage.jsx`: Chuyển hoàn toàn sang luồng **"Gửi yêu cầu đặt hàng"** (bỏ `VietQrPaymentBox`, đổi 4 tùy chọn thanh toán dự kiến, sửa link `<Link to="/products">` đóng `DEF-CHECKOUT-002`).
   - `CustomerPortalPage.jsx`: Kết nối `GET /api/orders/my-orders`, gỡ bỏ `SEED_ORDERS` fallback, hiển thị Empty State sạch, chi tiết đơn + lịch sử xử lý + nút **Hủy yêu cầu** khi `PENDING_CONFIRMATION`.
   - `OrderList.jsx`: Nâng cấp toàn diện thành **Order Fulfillment Workbench** (tab hàng đợi có bộ đếm `Đơn Web chờ xác nhận`, lọc Kênh/Trạng thái, modal Xác nhận đơn & Chọn kho xuất, modal Thu tiền đa phương thức kèm `VietQrPaymentBox`, modal Xuất kho Giao hàng kèm Serial/IMEI, nút Hoàn tất đơn, Xuất Hóa đơn GTGT và `ReceiptPrintModal` đúng ngành).

---

## 04. Danh sách tệp & phân hệ ảnh hưởng (Affected Files & Modules)

- **SQL (local ignored by Git)**: `SQL/Table/18_V10_StorefrontOrderWorkflow_And_AdminFulfillment.sql` (đăng ký trong `deploy.manifest.json`).
- **Backend (`API/`)**:
  - `API/INFRASTRUCTURE/ERP.BuildingBlocks/Exceptions/AppExceptions.cs`
  - `API/IDENTITY_SERVICE/IdentityService/IdentityService/Models/AuthModels.cs`
  - `API/IDENTITY_SERVICE/IdentityService/IdentityService/Repositories/AuthRepository.cs`
  - `API/IDENTITY_SERVICE/IdentityService/IdentityService/Services/AuthService.cs`
  - `API/IDENTITY_SERVICE/IdentityService/IdentityService/Controllers/AuthController.cs`
  - `API/IDENTITY_SERVICE/IdentityService/IdentityService/Program.cs`
  - `API/ORDER_SERVICE/OrderService/Models/OrderModels.cs`
  - `API/ORDER_SERVICE/OrderService/Services/OrderDomainRules.cs`
  - `API/ORDER_SERVICE/OrderService/Repositories/OrderRepository.cs`
  - `API/ORDER_SERVICE/OrderService/Services/OrderAppService.cs`
  - `API/ORDER_SERVICE/OrderService/Controllers/OrdersController.cs`
  - `API/TESTS/ERP.UnitTests/V10StorefrontOrderWorkflowTests.cs`
- **Frontend (`WEB/`)**:
  - `WEB/src/services/orderService.js`
  - `WEB/src/context/TenantAuthContext.jsx`
  - `WEB/src/modules/shop/pages/CustomerLoginPage.jsx`
  - `WEB/src/modules/shop/pages/CheckoutPage.jsx`
  - `WEB/src/modules/shop/pages/CustomerPortalPage.jsx`
  - `WEB/src/modules/sales/pages/OrderList.jsx`
- **Manifest & Docs**: `deploy.manifest.json`, `docs/V10_STOREFRONT_ORDER_WORKFLOW_HANDOFF.md`.

---

## 05. Quyết định kiến trúc (Architecture Decisions)

1. **Deferred Reserve riêng cho kênh `WEB`**: Tránh 100% rủi ro đơn ảo/spam từ Internet khóa tồn kho đang bán tại quầy POS; đồng thời ép cứng `request.Channel = "WEB"` ở `OrdersController.Create` cho caller `CUSTOMER` để chặn giả mạo kênh `POS`.
2. **Bảo toàn nguyên vẹn RBAC `POST /api/payments`**: Khách hàng tuyệt đối không có quyền tự gọi `POST /api/payments`; mọi ghi nhận thu tiền hoặc tạo mã VietQR đối soát được thực hiện tập trung trên Admin Workbench (hoặc Payment Webhook có xác thực HMAC).
3. **Customer Self-Service Fail-Closed (Zero-IDOR)**: Tất cả endpoint `/api/orders/my-orders*` khóa chặt theo `(_tenant.OrganizationId, _current.Username)` ở cả tầng C# lẫn Stored Procedure `ord.usp_Order_GetByCustomer`, trả `404` khi truy cập đơn không thuộc sở hữu.

---

## 06. Thay đổi cơ sở dữ liệu (Database Changes)

- `Shop_IdentityDb`: Role `CUSTOMER` + `iam.usp_Customer_Register`.
- `Shop_OrderDb`: 4 cột additive trên `ord.SalesOrders`, 2 indexes, TVP `ord.tt_OrderConfirmLineReserve`, SP `ord.usp_Order_Create`, `ord.usp_Order_Confirm`, `ord.usp_Order_Complete`, `ord.usp_Order_GetByCustomer`, `ord.usp_Order_GetPaged` (thêm RS3), `ord.usp_Report_SalesAndCogs`, `ord.usp_Dashboard_SalesOverview`.

---

## 07. Thay đổi API (API Changes)

- `POST /api/auth/register-customer` (`[AllowAnonymous]`): Đăng ký tài khoản khách hàng + trả ngay JWT & RefreshToken (`409` khi trùng).
- `POST /api/orders` (`[Authorize]`): Với `Channel = WEB` (hoặc caller `CUSTOMER`) khởi tạo `PENDING_CONFIRMATION`, chưa giữ tồn kho.
- `POST /api/orders/{orderId}/confirm` (`order.orders.update`): Saga giữ chỗ tồn kho tại kho chọn + chuyển `CONFIRMED`.
- `POST /api/orders/{orderId}/complete` (`order.orders.update`): Chốt `COMPLETED`.
- `GET /api/orders/my-orders`, `GET /api/orders/my-orders/{orderId}`, `POST /api/orders/my-orders/{orderId}/cancel` (`[Authorize]`, fail-closed theo `OrganizationId` + `Username`).
- `GET /api/orders/paged` (`order.orders.view`): Bổ sung trường `summary` (`pendingWebCount`, `confirmedCount`, `shippedCount`, `completedCount`, `cancelledCount`, `allCount`).

---

## 08. Lệnh kiểm thử & Kết quả thực tế (Test Commands & Actual Results)

| Hạng mục kiểm thử | Lệnh thực thi | Kết quả thực tế | Trạng thái |
| --- | --- | --- | --- |
| Static & Anti-Leakage `[1/7..5/7]` | `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify-project.ps1 -Quick` | `5/5 PASS` — `check-industry-isolation.mjs`: `0 violations` | **COMPLETED** |
| Backend Release Build (12 projects) | `dotnet build API/ERP_ELITE.sln -c Release --nologo` | `Build succeeded. 0 Warning(s), 0 Error(s)` | **COMPLETED** |
| Backend xUnit Suite (incl. `V10_01..V10_08`) | `dotnet test API/TESTS/ERP.UnitTests -c Release --no-build --nologo --verbosity minimal` | `Passed: 216, Failed: 0, Skipped: 0, Total: 216` (+33 V10 cases) | **COMPLETED** |
| QA Platform Tests | `dotnet test QA/tests/ERP.QA.PlatformTests -c Release --nologo --verbosity minimal` | `Passed: 16, Failed: 0, Skipped: 0, Total: 16` | **COMPLETED** |
| Frontend ESLint + Production Build | `Push-Location WEB; npm run lint; npm run build; Pop-Location` | `eslint .`: `0 errors, 0 warnings`; `vite build`: `✓ built in 11.70s` | **COMPLETED** |
| Isolated LocalDB SQL 2x + 8 V10 Smoke Tests | `sqllocaldb create ERP_V10_VERIFY` -> Manifest + `18_V10` Pass 1 & Pass 2 (`-I -b`) + 8 SQL smoke checks -> Cleanup | `PASS2_OK`, `ALL_V10_SQL_SMOKE_TESTS_PASSED` | **COMPLETED** |
| Live Browser E2E (trên stack đã restart V10) | Chưa chạy trên môi trường live (cần deploy `18_V10` + restart `IdentityService`, `OrderService`, `WEB`) | Bàn giao `QA-02` kiểm chứng độc lập | **NOT_VERIFIED** |

---

## 09. Hạn chế đã biết (Known Limitations)

- Để trải nghiệm các endpoint V10 trên môi trường cục bộ, cần chạy `SQL/Table/18_V10_StorefrontOrderWorkflow_And_AdminFulfillment.sql` lên SQL Server mục tiêu và khởi động lại `IdentityService (:5101)`, `OrderService (:5103)` và `WEB`.
- Đồng bộ hồ sơ khách mới đăng ký sang `CrmService` chạy theo cơ chế best-effort (timeout 3s) để không chặn trải nghiệm đăng ký nếu `CrmService` đang bảo trì.

---

## 10. Rủi ro (Risks)

- **Thiếu tồn kho tại thời điểm Admin xác nhận**: Do Deferred Reserve không khóa kho khi khách vừa đặt, tại bước `Confirm` nếu kho mặc định hết hàng, Saga tự rollback các dòng đã giữ và báo rõ SKU thiếu để Admin chuyển sang kho chi nhánh khác.
- **Tương thích ngược POS**: Đã bảo vệ bằng unit test `V10_01` & `V10_04` đảm bảo `POS`/`POS_FORMULA` vẫn giữ chỗ ngay như cũ.

---

## 11. Cập nhật tài liệu (Documentation Updates)

- Tạo tài liệu bàn giao 12 phần `docs/V10_STOREFRONT_ORDER_WORKFLOW_HANDOFF.md`.
- Cập nhật `deploy.manifest.json` đăng ký `SQL/Table/18_V10_StorefrontOrderWorkflow_And_AdminFulfillment.sql`.

---

## 12. Kịch bản QA đề xuất (Recommended QA Scenarios for `QA-02`)

1. **`AC-W01` Đăng ký & Chống trùng (409)**: Vào `/account/login` -> tab `Đăng ký tài khoản mới` -> đăng ký SĐT mới -> xác nhận tự đăng nhập với `AccountType = CUSTOMER` (0 quyền Staff); thử đăng ký lại cùng SĐT -> xác nhận nhận `409 Conflict`.
2. **`AC-W02` Gửi yêu cầu đặt hàng Storefront**: Thêm sản phẩm vào giỏ -> `/checkout` -> xác nhận KHÔNG có khung VietQR, KHÔNG phát sinh `POST /api/payments`, đơn tạo ở `PENDING_CONFIRMATION`, tồn kho `ReservedQty` & doanh thu BI Dashboard chưa tăng; bấm `"Tiếp tục mua sắm"` điều hướng đúng `/products` (không 404).
3. **`AC-W03` Self-Service & Zero-IDOR**: Vào `/account` thấy đúng đơn vừa đặt (không có `SEED_ORDERS` giả); mở chi tiết; thử gọi `GET /api/orders/my-orders/{orderIdNguoiKhac}` bị chặn `404`; thử hủy 1 đơn đang `PENDING_CONFIRMATION` thành công (`CANCELLED`, không lỗi Release kho).
4. **`AC-W04..W07` Admin Order Fulfillment Workbench**: Mở `/admin/orders/list` -> thấy đơn Web mới ở tab **"Đơn Web chờ xác nhận"** (badge đếm đúng) -> **Xác nhận đơn & Chọn kho** (`CONFIRMED` + giữ tồn kho) -> **Thu tiền** (kiểm tra cả Tiền mặt & VietQR hiện QR) -> **Xuất kho & Giao hàng** (nhập Serial/IMEI & mã vận đơn) -> **Hoàn tất đơn (`COMPLETED`)** -> **Xuất Hóa đơn GTGT** & **In Phiếu** (xác nhận `ReceiptPrintModal` lọc đúng mẫu theo ngành).
5. **`AC-W08` POS Regression**: Tạo & thanh toán 1 đơn tại POS (`CreateOrder` / `FormulaPosPage`) -> xác nhận hành vi giữ kho & xuất kho ngay không thay đổi.

---

## 13. Phụ lục Vòng 2 — Khắc phục lỗi `QA-REVIEW-V10-001` (`v1.1.0`)

| Mã phát hiện | Mức độ | Giải pháp đã triển khai | Tệp thay đổi |
| --- | --- | --- | --- |
| **`DEF-V10-001`** | **High** | Chặn tuyệt đối ghi nhận thanh toán đối với đơn `PENDING_CONFIRMATION` / `PENDING_RESERVE` ở cả 3 tầng: (1) Nâng cấp `ord.usp_Payment_Record` (`18_V10`) ném `THROW 50009` bên trong `BEGIN TRAN` có khóa `UPDLOCK, HOLDLOCK` (giữ nguyên nhánh late webhook cho đơn `CANCELLED`); (2) Nâng cấp `ord.usp_Payment_Webhook_Process` (`18_V10`) trả `REJECTED_PENDING_CONFIRMATION`, ghi audit `PaymentWebhookLogs` và KHÔNG cập nhật `PAID`/`CONFIRMED`; (3) Defense-in-Depth tại `OrderDomainRules.CanRecordPaymentForOrderStatus` & `PaymentAppService` (map `50009`/`50003` -> `ConflictException` HTTP `409`, chặn gọi SP và không enqueue `OrderPaid`). Bổ sung 11 test cases `V10_09`. | `18_V10_StorefrontOrderWorkflow_And_AdminFulfillment.sql` (local), `OrderDomainRules.cs`, `PaymentAppService.cs`, `OrderAppService.cs`, `V10StorefrontOrderWorkflowTests.cs` |
| **`DEF-V10-002`** | **Medium** | Đưa `BEGIN TRAN;` lên **TRƯỚC** mọi câu lệnh `SELECT ... WITH (UPDLOCK, HOLDLOCK)` kèm `ROLLBACK TRAN;` trước mọi nhánh `THROW` tại `iam.usp_Customer_Register`, `ord.usp_Order_Confirm`, `ord.usp_Order_Complete`. Bổ sung điều kiện bảo vệ trạng thái + check `@@ROWCOUNT = 0 -> THROW 50009` ngay trong `UPDATE` của `ord.usp_Order_Confirm` (`WHERE OrderId = @OrderId AND OrderStatus = 'PENDING_CONFIRMATION'`) và `ord.usp_Order_Complete`. | `18_V10_StorefrontOrderWorkflow_And_AdminFulfillment.sql` (local) |
| **`OBS-V10-001`** | **Low** | Khi Admin điều chỉnh `OrderDiscountAmount` trong `ord.usp_Order_Confirm`, tự động tính lại `TaxAmount` (VAT sau chiết khấu trước thuế) theo tỷ lệ thuế ban đầu và cập nhật đồng bộ `TaxAmount` + `GrandTotal`. | `18_V10_StorefrontOrderWorkflow_And_AdminFulfillment.sql` (local) |
| **`OBS-V10-002`** | **Low** | Đồng bộ `ConfirmedCount` trong `ord.usp_Order_GetPaged` RS3 chỉ đếm `OrderStatus = 'CONFIRMED'` (tách riêng `ReservedCount` trên `OrderQueueSummaryDto`), khớp 100% với bộ lọc tab `"Đã xác nhận"` trên `OrderList.jsx`. | `18_V10_StorefrontOrderWorkflow_And_AdminFulfillment.sql` (local), `OrderModels.cs` |

### Kết quả kiểm chứng Vòng 2 (Actual Evidence)

| Hạng mục kiểm thử | Lệnh thực thi | Kết quả thực tế | Trạng thái |
| --- | --- | --- | --- |
| Static & Anti-Leakage `[1/7..5/7]` | `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify-project.ps1 -Quick` | `5/5 PASS` — `check-industry-isolation.mjs`: `0 violations` | **COMPLETED** |
| Backend Release Build (12 projects) | `dotnet build API/ERP_ELITE.sln -c Release --nologo` | `Build succeeded. 0 Warning(s), 0 Error(s)` | **COMPLETED** |
| Backend xUnit Suite (incl. `V10_01..V10_09`) | `dotnet test API/TESTS/ERP.UnitTests -c Release --no-build --nologo --verbosity minimal` | `Passed: 227, Failed: 0, Skipped: 0, Total: 227` (+11 cases mới cho `DEF-V10-001`) | **COMPLETED** |
| QA Platform Tests | `dotnet test QA/tests/ERP.QA.PlatformTests -c Release --nologo --verbosity minimal` | `Passed: 16, Failed: 0, Skipped: 0, Total: 16` | **COMPLETED** |
| Frontend ESLint + Production Build | `Push-Location WEB; npm run lint; npm run build; Pop-Location` | `eslint .`: `0 errors, 0 warnings`; `vite build`: `✓ built in 9.71s` | **COMPLETED** |
| Isolated LocalDB SQL 2x + 10 Round 2 Smoke Tests | `sqllocaldb create ERP_V10_R2_VERIFY` -> Manifest + `18_V10` Pass 1 & 2 (`-I -b`) + 10 SQL smoke checks (gồm chặn Payment `50009`, chặn Webhook `REJECTED_PENDING_CONFIRMATION`, Confirm `UPDLOCK/HOLDLOCK` + VAT `950k/10.45M`, Re-confirm `50009`, Payment sau Confirm `PAID`, Complete `COMPLETED`) -> Cleanup | `PASS2_OK`, `ALL_V10_ROUND2_SQL_SMOKE_TESTS_PASSED` | **COMPLETED** |
| Live SQL `localhost` + Browser E2E | Chờ áp dụng `18_V10` lên SQL mục tiêu & restart services V10 | Bàn giao `QA-02` kiểm chứng độc lập | **NOT_VERIFIED** |
