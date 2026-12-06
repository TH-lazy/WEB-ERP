# ERP ELITE V10.1 — QA HANDOFF: LIVE UAT HARDENING & ENTERPRISE UX POLISH

| Trường thông tin | Giá trị |
| --- | --- |
| **Document ID** | `ERP-HND-011` |
| **Document Title** | QA Handoff — ERP ELITE V10.1 (`ERP-SPEC-005` + QA Round 1 Defect Fixes `QA-REVIEW-V10_1-001`) |
| **Version** | `1.1.0` |
| **Status** | `Review` (Vòng 2 — Sẵn sàng tái kiểm độc lập bởi `QA-02`) |
| **Author** | `DEV-01` |
| **Reviewer** | `QA-02` / `Project Owner` |
| **Branch** | `fix/v10-1-live-uat-hardening-and-ux-polish` |
| **Baseline Reference** | `ERP-SPEC-005` (`IMP-QA-001`, `IMP-UX-004`), `QA-LIVE-E2E-V10-001`, `QA-REVIEW-V10_1-001` |

---

## 01. Mục tiêu nhiệm vụ (Task Objective)

Triển khai trọn gói đặc tả kỹ thuật đã được duyệt **`ERP-SPEC-005` (`V10.1`)** gồm 2 đợt kết hợp:

1. **Wave 1 — Live UAT Hardening (`IMP-QA-001`, lỗi `H1..H7`)**:
   - Khắc phục triệt để 7 lỗi phát hiện khi kiểm thử trình duyệt sống `QA-LIVE-E2E-V10-001`: thiếu 5 Stored Procedure quản lý vị trí kho (`HTTP 500`), lỗi mã hóa UTF-8 (`sqlcmd -f 65001`) & mojibake lịch sử đơn hàng, đồng bộ khách hàng Storefront → CRM thất bại im lặng (bổ sung S2S endpoint fail-closed), nút chọn nhanh `"()"` rỗng trên POS Công thức, sai biến thể mặc định & thông số phần cứng PC giả trên trang chi tiết sản phẩm, lệch múi giờ UTC 7 tiếng khi hiển thị thời gian đơn hàng, và dữ liệu mô phỏng / mã nội bộ rò rỉ trên Storefront.
2. **Wave 2 — Enterprise UX, Performance & Security Polish (`IMP-UX-004`, mục `U1..U5`)**:
   - Thay `window.prompt()` xuất hóa đơn GTGT bằng Modal chuẩn Thông tư 78 & lọc đơn đủ điều kiện xuất hóa đơn.
   - Chuẩn hóa ngôn ngữ Việt hóa (`UNPAID`/`PAID`, bỏ `(/account)`, CTA giỏ hàng, redirect sau đăng nhập rỗng giỏ, tiêu đề cột gồm VAT trên phiếu in).
   - Gom gọn menu giá phiên/công thức vào nhóm phụ cho ngành giá cố định (`IND-PC`, `IND-MOBILE`...), điều chỉnh placeholder tìm kiếm POS theo ngành hàng, chống xuống dòng header màn hình phụ `/customer-display` trên màn hình Desktop/TV.
   - Khử gọi trùng API khi mount ở `Sidebar` (cache 30 giây + in-flight deduplication) và `InvoicePage`.
   - Bảo mật giao diện đăng nhập: chỉ nạp tài khoản mẫu khi `import.meta.env.DEV` và gắn đầy đủ thuộc tính `autoComplete`.

---

## 02. Yêu cầu & Tiêu chí nghiệm thu (Requirements & Acceptance Criteria)

| Mã AC | Nhóm | Yêu cầu nghiệm thu | Trạng thái (`DEV-01`) |
| --- | --- | --- | --- |
| `AC-H01` | `H1` | 5 SP vị trí kho (`inv.usp_StorageLocation_*`, `inv.usp_ProductLocation_GetByRef`, `inv.usp_Warehouse_GetCodeById`, `inv.usp_InventoryBalance_AssignLocation`) tạo thành công, rerunnable 2x, `GET /api/InventoryBalance/locations` hết `HTTP 500` | `IMPLEMENTED` (LocalDB verified; Live runtime `NOT_VERIFIED` cho tới khi chạy deploy SQL + restart) |
| `AC-H02` | `H2` | `scripts/deploy-sql-and-seed.ps1` áp dụng `sqlcmd -f 65001` cho cả `Invoke-SqlCmdFile` & `Invoke-SqlCmdQuery`, script sửa mojibake `ord.OrderStatusHistories` idempotent | `IMPLEMENTED` (Verified) |
| `AC-H03` | `H3` | Endpoint `POST /api/customers/internal/sync-storefront` bảo vệ fail-closed bằng `X-Internal-Service-Key` (constant-time compare, trả `401` khi thiếu/sai key), `crm.usp_Customer_UpsertFromStorefront` idempotent, `AuthService` ghi log warning khi lỗi | `IMPLEMENTED` (UnitTest + LocalDB verified) |
| `AC-H04` | `H4` | Nút chọn nhanh trên `FormulaPosPage.jsx` không bao giờ hiển thị nhãn rỗng `"()"` | `IMPLEMENTED` (Lint/Build verified) |
| `AC-H05` | `H5` | `ProductDetailPage.jsx` sắp xếp biến thể sao cho `variants[0]` khớp `minPrice`, bỏ toàn bộ cấu hình PC cứng (`i3-12100F + RTX 3050`) khi sản phẩm không có `richProfile` riêng | `IMPLEMENTED` (Lint/Build verified) |
| `AC-H06` | `H6` | `OrderService` serialize `DateTime`/`DateTime?` luôn kèm hậu tố UTC `'Z'`; `WEB/src/utils/dateFormat.js` định dạng nhất quán theo `Asia/Ho_Chi_Minh` (+07:00) | `IMPLEMENTED` (UnitTest + Node parity verified) |
| `AC-H07` | `H7` | Bỏ fallback điểm thưởng giả `7.250`; khử trùng thương hiệu & lọc mã nội bộ (`02a1.*`, `M04*`) trên trang danh sách & thẻ sản phẩm | `IMPLEMENTED` (Lint/Build verified) |
| `AC-H08` | `U1` | Thay `window.prompt()` bằng Modal xuất Hóa đơn GTGT TT78 tại `OrderList.jsx`; lọc bỏ đơn chưa xác nhận / đã hủy / đã xuất hóa đơn tại `InvoicePage.jsx` | `IMPLEMENTED` (Lint/Build verified) |
| `AC-H09` | `U2`–`U4` | Việt hóa đầy đủ trạng thái thanh toán & nhãn nút; gom menu nâng cao cho ngành giá cố định; khử gọi lặp API ở `Sidebar` & `InvoicePage`; header `/customer-display` 1 dòng trên Desktop/TV | `IMPLEMENTED` (Lint/Build verified) |
| `AC-H10` | `U5` | Không lộ/auto-fill mật khẩu demo trong production build (`import.meta.env.DEV`), bổ sung `autoComplete` chuẩn trên `LoginPage` & `CustomerLoginPage` | `IMPLEMENTED` (Lint/Build verified) |

---

## 03. Tóm tắt triển khai (Implementation Summary)

### Wave 1 — Live UAT Hardening (`H1..H7`)
- **`H1` (`BUG-LIVE-001`)**: Bổ sung 5 Stored Procedures chuẩn `SET NOCOUNT ON; SET XACT_ABORT ON;` (đặt `BEGIN TRAN` trước `WITH (UPDLOCK, HOLDLOCK)`) cho bảng `inv.StorageLocations`, `inv.ProductLocations`, `inv.Warehouses`, `inv.InventoryBalances` trong script rerunnable `19_V10_1_LiveHardening_StorageLocations_And_Utf8Fix.sql` (đăng ký trong `deploy.manifest.json`).
- **`H2` (`BUG-LIVE-002`)**: Bổ sung cờ `-f 65001` cho hàm `Invoke-SqlCmdQuery` trong `scripts/deploy-sql-and-seed.ps1` (song song với `Invoke-SqlCmdFile`), giữ 100% Pure ASCII; bổ sung bước idempotent sửa chuỗi mojibake tiếng Việt trong `Shop_OrderDb.ord.OrderStatusHistories`.
- **`H3` (`BUG-LIVE-003`)**:
  - Tạo `ERP.BuildingBlocks/Security/InternalServiceKeyGuard.cs` xác thực khóa dịch vụ nội bộ bằng `CryptographicOperations.FixedTimeEquals` (fail-closed nếu cấu hình trống hoặc header sai/thiếu).
  - Thêm SP `crm.usp_Customer_UpsertFromStorefront` (upsert idempotent theo `OrganizationId` + `Phone`/`Email`) và endpoint `POST /api/customers/internal/sync-storefront` trên `CrmService` (trả `401 Unauthorized` khi fail-closed).
  - Cập nhật `IdentityService/Services/AuthService.cs` gửi `X-Internal-Service-Key` tới endpoint nội bộ và ghi `ILogger.LogWarning` khi đồng bộ thất bại thay vì nuốt ngoại lệ.
- **`H4` (`BUG-LIVE-004`)**: Chuẩn hóa xây dựng nhãn nút chọn nhanh trên `FormulaPosPage.jsx`, loại bỏ giá trị trống và chuỗi `"()"`.
- **`H5` (`BUG-LIVE-005`)**: Sắp xếp mảng biến thể theo giá bán tăng dần (`minPrice` đứng đầu) trên `ProductDetailPage.jsx` và gỡ bỏ hoàn toàn fallback thông số kỹ thuật PC cứng khi sản phẩm chưa có hồ sơ chi tiết.
- **`H6` (`BUG-LIVE-006`)**:
  - Tạo `ERP.BuildingBlocks/Common/UtcDateTimeJsonConverter.cs` (`UtcDateTimeJsonConverter` & `NullableUtcDateTimeJsonConverter`) ép chuẩn `DateTimeKind.Utc` và xuất định dạng ISO-8601 có hậu tố `'Z'`, đăng ký vào `OrderService/Program.cs`.
  - Tạo tiện ích `WEB/src/utils/dateFormat.js` (`parseUtcDate`, `formatDateTimeVN`, `formatDateVN`) áp dụng trên `CustomerPortalPage.jsx`, `OrderList.jsx`, `InvoicePage.jsx`.
- **`H7` (`BUG-LIVE-007`)**: Xóa fallback `7.250` điểm thưởng mô phỏng trên `CustomerPortalPage.jsx`; chuẩn hóa khử trùng brand & ẩn mã danh mục/nội bộ (`02a1.*`, `M04*`) trên `ProductListingPage.jsx` và `IndustryProductCard.jsx`.

### Wave 2 — Enterprise UX, Performance & Security Polish (`U1..U5`)
- **`U1`**: Xây dựng Modal nhập thông tin người mua/MST/địa chỉ/email chuẩn TT78 thay thế `window.prompt()` trong `OrderList.jsx`; lọc bỏ các đơn trạng thái `PENDING_CONFIRMATION`, `CANCELLED`, `EXPIRED` hoặc đã xuất hóa đơn trong `InvoicePage.jsx`.
- **`U2`**: Việt hóa trạng thái thanh toán (`UNPAID`, `PAID`, `PARTIALLY_PAID`, `REFUNDED`) trong `OrderList.jsx`; gỡ `(/account)` khỏi nhãn nút trong `CheckoutPage.jsx`; đổi CTA `CartPage.jsx` thành `Tiến hành đặt hàng`; điều hướng về `/products` khi khách đăng nhập/đăng ký với giỏ hàng trống trong `CustomerLoginPage.jsx`; làm rõ cột `(gồm VAT)` trong `ReceiptPrintModal.jsx`.
- **`U3`**: Đánh dấu `requiresDailyPriceBoard: true` trong `adminNavigation.js`, tự động gom 3 mục giá nâng cao vào nhóm thu gọn `"Cấu hình Giá nâng cao"` tại `Sidebar.jsx` với các ngành giá cố định (`!getIndustryCapabilities(code).hasDailyPriceBoard`); điều chỉnh placeholder ô tìm kiếm POS trong `CreateOrder.jsx` theo `hasScaleBarcode`; cố định layout header 1 dòng trên màn hình `>= 1024px` trong `PublicPriceBoard.css`.
- **`U4`**: Áp dụng bộ đệm module-level TTL 30 giây + chống gọi trùng đang chạy (`badgeInFlightMap`) cho `dashboard-summary` và `pricing/matrix?marginStatus=LOSS` trong `Sidebar.jsx`; gỡ `selectedOrderId` khỏi dependency array của `loadData` trong `InvoicePage.jsx`.
- **`U5`**: Khóa mọi tài khoản/mật khẩu demo chỉ hiển thị khi `import.meta.env.DEV` và bổ sung `autoComplete` chuẩn (`username`, `current-password`, `new-password`, `tel`, `email`) cho `LoginPage.jsx` và `CustomerLoginPage.jsx`.

### Round 2 Defect Fixes (`QA-REVIEW-V10_1-001`)
- **`DEF-V10_1-001` (`MEDIUM` — Cross-Tenant / Cross-Warehouse IDOR Read trong `inv.usp_StorageLocation_Upsert`)**:
  - Tra cứu `@ExistingWhId = WarehouseId` với `WITH (UPDLOCK, HOLDLOCK)` trước khi nhánh `UPDATE`/`INSERT`; nếu `@ExistingWhId IS NOT NULL AND @ExistingWhId <> @WarehouseId` → `ROLLBACK TRAN; THROW 50001, N'Vị trí lưu kho không tồn tại hoặc không thuộc kho hàng hiện tại.', 1;`.
  - Siết chặt `SELECT` trả về cuối SP bằng điều kiện `AND sl.WarehouseId = @WarehouseId AND w.OrganizationId = @OrganizationId`.
- **`DEF-V10_1-002` (`MEDIUM` — Âm `QtyAvailable` khi tách/gộp hàng đang giữ chỗ trong `inv.usp_InventoryBalance_AssignLocation`)**:
  - Bổ sung chốt chặn ở đầu nhánh `ELSE` (`SPLIT_MOVED` / `MERGED`): `IF @ActualMove > ISNULL(@SrcQtyAvail, 0)` → `ROLLBACK TRAN; THROW 50002, N'Số lượng tách chuyển vượt quá tồn kho khả dụng (QtyAvailable) chưa giữ chỗ tại vị trí nguồn.', 1;`.
  - Giữ nguyên hành vi hợp lệ cho `REASSIGNED` (dời toàn bộ dòng tồn kho kèm `QtyReserved` sang vị trí đích trống) và `SPLIT_MOVED` khi `@MoveQty <= QtyAvailable`.
- **`OBS-V10_1-002` (`LOW` — Production Fail-Closed S2S Key)**:
  - Cập nhật `ERP.BuildingBlocks/Security/InternalServiceKeyGuard.cs`: trả về chuỗi rỗng (tự động từ chối `401` mọi request) khi `ASPNETCORE_ENVIRONMENT`/`DOTNET_ENVIRONMENT` là `Production` mà chưa cấu hình `InternalServices:SharedKey` hoặc `ERP_INTERNAL_SERVICE_KEY`. Bổ sung unit test `V10_1_04_InternalServiceKeyGuard_FailsClosedInProductionWithoutConfiguredKey`.

---

## 04. Tệp & Mô-đun bị ảnh hưởng (Affected Files & Modules)

### Backend (`API/`)
- `API/INFRASTRUCTURE/ERP.BuildingBlocks/Security/InternalServiceKeyGuard.cs` *(Mới)*
- `API/INFRASTRUCTURE/ERP.BuildingBlocks/Common/UtcDateTimeJsonConverter.cs` *(Mới)*
- `API/CRM_SERVICE/CrmService/Models/CrmModels.cs`
- `API/CRM_SERVICE/CrmService/Repositories/CrmRepository.cs`
- `API/CRM_SERVICE/CrmService/Services/CrmAppService.cs`
- `API/CRM_SERVICE/CrmService/Controllers/CustomersController.cs`
- `API/IDENTITY_SERVICE/IdentityService/IdentityService/Services/AuthService.cs`
- `API/ORDER_SERVICE/OrderService/Program.cs`
- `API/TESTS/ERP.UnitTests/V10_1LiveUatHardeningTests.cs` *(Mới)*

### Frontend (`WEB/`)
- `WEB/src/utils/dateFormat.js` *(Mới)*
- `WEB/src/config/adminNavigation.js`
- `WEB/src/components/Sidebar.jsx`
- `WEB/src/components/pos/ReceiptPrintModal.jsx`
- `WEB/src/modules/pricing/pages/PublicPriceBoard.css`
- `WEB/src/modules/sales/pages/CreateOrder.jsx`
- `WEB/src/modules/sales/pages/FormulaPosPage.jsx`
- `WEB/src/modules/sales/pages/InvoicePage.jsx`
- `WEB/src/modules/sales/pages/OrderList.jsx`
- `WEB/src/modules/shop/components/IndustryProductCard.jsx`
- `WEB/src/modules/shop/pages/CartPage.jsx`
- `WEB/src/modules/shop/pages/CheckoutPage.jsx`
- `WEB/src/modules/shop/pages/CustomerLoginPage.jsx`
- `WEB/src/modules/shop/pages/CustomerPortalPage.jsx`
- `WEB/src/modules/shop/pages/ProductDetailPage.jsx`
- `WEB/src/modules/shop/pages/ProductListingPage.jsx`
- `WEB/src/modules/system/pages/LoginPage.jsx`

### Deploy & Database Metadata
- `deploy.manifest.json` (đăng ký script `19_V10_1`)
- `scripts/deploy-sql-and-seed.ps1` (thêm `-f 65001` vào `Invoke-SqlCmdQuery`, giữ Pure ASCII)
- `SQL/Table/19_V10_1_LiveHardening_StorageLocations_And_Utf8Fix.sql` *(Local SQL script theo quy ước ngoại lệ Git)*
- `docs/V10_1_LIVE_UAT_HARDENING_HANDOFF.md` *(Mới — tài liệu bàn giao này)*

---

## 05. Quyết định kiến trúc (Architecture Decisions)

1. **Fail-Closed S2S Sync (`InternalServiceKeyGuard`)**: Thay vì mở rộng quyền ghi CRM cho JWT `CUSTOMER` (vi phạm nguyên tắc đặc quyền tối thiểu), đồng bộ khách hàng mới từ Storefront đi qua endpoint nội bộ `/api/customers/internal/sync-storefront` xác thực khóa chia sẻ bằng `CryptographicOperations.FixedTimeEquals`. Nếu chưa cấu hình `InternalService:ApiKey` (hoặc biến môi trường tương ứng), hệ thống chủ động từ chối (`401`).
2. **UTC-First DateTime Contract**: Tầng API (`OrderService`) đảm bảo mọi `DateTime` từ SQL Server (`DateTimeKind.Unspecified`) được chuẩn hóa thành UTC có hậu tố `'Z'`; tầng Frontend (`dateFormat.js`) xử lý an toàn cả hai dạng có `'Z'` và chưa có `'Z'` để đảm bảo tương thích ngược với các service khác trong quá trình chuyển đổi dần.
3. **Zero-Dependency Client Badge Dedupe**: Dùng `Map` module-level kèm TTL 30 giây và in-flight promise map trong `Sidebar.jsx` để tránh thêm thư viện trạng thái bên ngoài mà vẫn khử hoàn toàn hiện tượng nhân đôi request ở React 19 StrictMode và khi đổi route nhanh.

---

## 06. Thay đổi Cơ sở dữ liệu (Database Changes)

- **Script triển khai**: `SQL/Table/19_V10_1_LiveHardening_StorageLocations_And_Utf8Fix.sql` (đăng ký trong `deploy.manifest.json`, chạy rerunnable 2 lần an toàn với `sqlcmd -I -f 65001`).
- **Đối tượng bổ sung (`Shop_InventoryDb`)**:
  - `inv.usp_StorageLocation_GetAll`
  - `inv.usp_StorageLocation_Upsert`
  - `inv.usp_ProductLocation_GetByRef`
  - `inv.usp_Warehouse_GetCodeById`
  - `inv.usp_InventoryBalance_AssignLocation`
- **Đối tượng bổ sung (`Shop_CrmDb`)**:
  - `crm.usp_Customer_UpsertFromStorefront` (idempotent upsert)
- **Sửa dữ liệu (`Shop_OrderDb`)**:
  - Sửa chuỗi mojibake UTF-8 trong `ord.OrderStatusHistories` theo điều kiện idempotent (không tác động các dòng đã chuẩn UTF-8).
- **Tuân thủ 100% Stored Procedures**: Zero Inline T-SQL trong toàn bộ `API/**/*.cs`.

---

## 07. Thay đổi API (API Changes)

| Service | Endpoint | Phương thức | Bảo mật | Mô tả |
| --- | --- | --- | --- | --- |
| `CrmService` | `/api/customers/internal/sync-storefront` | `POST` | Header `X-Internal-Service-Key` (Fail-Closed `401`) | Đồng bộ idempotent khách hàng Storefront vừa đăng ký vào CRM |
| `OrderService` | Toàn bộ JSON responses chứa `DateTime` | `GET`/`POST`/`PUT` | Không đổi | Serialize `DateTime` theo chuẩn UTC ISO-8601 có hậu tố `'Z'` |
| `InventoryService` | `/api/InventoryBalance/locations` | `GET`/`POST` | Không đổi | Khôi phục hoạt động bình thường sau khi bổ sung 5 SP `inv.usp_StorageLocation_*` |

Không có thay đổi phá vỡ tương thích ngược (breaking changes) đối với các API công khai hiện hữu.

---

## 08. Lệnh kiểm thử & Kết quả thực tế (Test Commands & Actual Results)

| Hạng mục kiểm thử | Lệnh thực thi | Kết quả thực tế | Trạng thái |
| --- | --- | --- | --- |
| Static Governance Gate | `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify-project.ps1 -Quick` | `5/5 PASS` (`Pure ASCII`, `deploy.manifest.json`, `Gateway port 5100`, `Zero Inline T-SQL`, `Industry Anti-Leakage & CSS Token Guard: 0 violations`) | `COMPLETED` |
| .NET Release Build | `dotnet build API/ERP_ELITE.sln -c Release` | `Build succeeded. 0 Warning(s), 0 Error(s)` | `COMPLETED` |
| .NET Unit Tests (gồm `V10_1LiveUatHardeningTests` `01..04`) | `dotnet test API/TESTS/ERP.UnitTests/ERP.UnitTests.csproj -c Release --no-build` | `Passed! - Failed: 0, Passed: 239, Skipped: 0, Total: 239` (+1 test Production fail-closed `OBS-V10_1-002`) | `COMPLETED` |
| QA Platform Tests | `dotnet test QA/tests/ERP.QA.PlatformTests/ERP.QA.PlatformTests.csproj -c Release` | `Passed! - Failed: 0, Passed: 16, Skipped: 0, Total: 16` | `COMPLETED` |
| Frontend Lint & Production Build | `Push-Location WEB; npm run lint; npm run build; Pop-Location` | `eslint .`: `0 errors, 0 warnings`; `vite build`: `2469 modules transformed`, `built in 7.37s` | `COMPLETED` |
| UTC → VN Timezone Parity Check | `node --input-type=module -e "import { formatDateTimeVN } from './WEB/src/utils/dateFormat.js'; ..."` | `VN_NO_Z: 22:30:33 05/12/2026`, `VN_Z: 22:30:33 05/12/2026` → `JS_UTC_VN_PARITY_OK` | `COMPLETED` |
| SQL Rerunnability (2x `-f 65001`) & 8 Kịch bản hồi quy Round 2 | Chạy `19_V10_1` 2 lần trên LocalDB cô lập (`ERP_V10_1_R2_VERIFY`) + kiểm thử âm/dương cho `DEF-V10_1-001` (chặn IDOR `THROW 50001`), `DEF-V10_1-002` (chặn `SPLIT`/`MERGE` vượt `QtyAvailable` bằng `THROW 50002`, cho phép `SPLIT <= QtyAvailable` & `REASSIGNED` nguyên dòng), và `crm.usp_Customer_UpsertFromStorefront` idempotency, rồi xóa sạch instance tạm | `19_V10_1_PASS1_OK`, `19_V10_1_PASS2_OK`, `ALL_V10_1_R2_SQL_REGRESSION_TESTS_PASSED` | `COMPLETED` |
| Live Browser UAT trên môi trường chạy thật | Chưa thực hiện bởi `DEV-01` (cần deploy SQL lên DB môi trường UAT + restart các service `.NET` & `WEB`) | Bàn giao `QA-02` kiểm chứng độc lập | `NOT_VERIFIED` |

---

## 09. Hạn chế đã biết (Known Limitations)

1. **Môi trường sống cần Deploy & Restart trước khi QA Live E2E**: Do các tiến trình `.NET` đang chạy trước khi sửa code, cần chạy `scripts/deploy-sql-and-seed.ps1` (hoặc áp dụng script `19_V10_1`) lên DB UAT và khởi động lại các service (`IdentityService`, `CrmService`, `OrderService`, `InventoryService`, `WEB`) trước khi `QA-02` chạy lại bộ kiểm thử trình duyệt sống.
2. **Cấu hình `InternalService:ApiKey`**: Để luồng `H3` (`IdentityService` → `CrmService`) đồng bộ thành công trên môi trường thật, cả `IdentityService` và `CrmService` phải được cấp cùng một giá trị khóa bí mật `InternalService:ApiKey` qua biến môi trường hoặc User Secrets (cố ý không hardcode khóa trong repo theo nguyên tắc Zero Secrets).
3. **Chunk Size Warning của Vite**: 2 bundle `GeneralDashboard` (~503 kB) và `TenantAuthContext` (~519 kB) vẫn vượt ngưỡng cảnh báo mặc định 500 kB của Vite (tồn tại từ phiên bản trước, nằm ngoài phạm vi `V10.1`).

---

## 10. Rủi ro (Risks)

| Rủi ro | Mức độ | Biện pháp giảm thiểu |
| --- | --- | --- |
| Quên cấu hình biến môi trường `InternalService:ApiKey` khi khởi chạy lại dịch vụ | Trung bình | `CrmService` fail-closed (`401`), `AuthService` ghi log warning rõ ràng mà không làm hỏng luồng đăng ký khách hàng |
| Dữ liệu cũ ở các service khác ngoài `OrderService` chưa gắn hậu tố `'Z'` | Thấp | `WEB/src/utils/dateFormat.js` xử lý chuẩn UTC cho cả chuỗi không có `'Z'` lẫn có `'Z'` |
| Trình duyệt giữ cache bundle JS cũ sau khi build lại | Thấp | Vite sinh hash tên file mới; khuyến nghị mở tab ẩn danh hoặc Hard Reload khi `QA-02` tái kiểm |

---

## 11. Cập nhật tài liệu (Documentation Updates)

- Bổ sung tài liệu QA Handoff `docs/V10_1_LIVE_UAT_HARDENING_HANDOFF.md` (`ERP-HND-011 v1.0.0`).
- Cập nhật `deploy.manifest.json` đồng bộ script `19_V10_1`.

---

## 12. Kịch bản kiểm thử đề xuất cho QA-02 (Recommended QA Scenarios)

1. **H1 — Storage Locations**: Mở màn hình quản lý vị trí kho & gọi `GET /api/InventoryBalance/locations` — xác nhận trả `HTTP 200`, thêm/cập nhật vị trí và gán vị trí tồn kho thành công.
2. **H2 — UTF-8 Lịch sử đơn hàng**: Kiểm tra lịch sử trạng thái đơn tại `OrderList` và `CustomerPortalPage` — không còn ký tự tiếng Việt lỗi font/mojibake.
3. **H3 — Fail-Closed S2S & Đồng bộ khách hàng**:
   - Gọi `POST /api/customers/internal/sync-storefront` không có header hoặc sai `X-Internal-Service-Key` → bắt buộc nhận `HTTP 401`.
   - Đăng ký khách mới trên Storefront khi đã cấu hình chung `InternalService:ApiKey` → khách xuất hiện ngay tại danh sách CRM Admin và không tạo bản ghi trùng nếu gọi lặp.
4. **H4 & H5 — Formula POS & Product Detail**:
   - Kiểm tra các nút chọn nhanh tại `/admin/sales/formula-pos` không còn chuỗi `"()"`.
   - Mở sản phẩm nhiều biến thể (ví dụ MacBook 512GB / 1TB) → mặc định chọn đúng biến thể khớp `minPrice`; sản phẩm chưa có `richProfile` không hiển thị cấu hình PC giả (`i3-12100F + RTX 3050`).
5. **H6 — Múi giờ Việt Nam (+07:00)**: Tạo đơn mới → kiểm tra JSON từ `OrderService` có hậu tố `'Z'` và giờ hiển thị trên Admin/Storefront khớp chính xác giờ hiện tại Việt Nam.
6. **H7 — Chống rò rỉ dữ liệu mô phỏng / mã nội bộ**: Tài khoản khách mới có `0` điểm (không hiện `7.250`); danh sách bộ lọc thương hiệu và thẻ sản phẩm không hiển thị mã kỹ thuật (`02a1.*`, `M04*`).
7. **U1–U5 — Enterprise UX, Perf & Security**:
   - Xuất hóa đơn GTGT từ `OrderList` qua Modal TT78 (không còn `window.prompt()`); `InvoicePage` ẩn các đơn `PENDING_CONFIRMATION`/`CANCELLED`/đã xuất.
   - Kiểm tra nhãn Việt hóa (`Chưa thanh toán`/`Đã thanh toán`, bỏ `(/account)`, `Tiến hành đặt hàng`, `(gồm VAT)`).
   - Xác nhận nhóm `"Cấu hình Giá nâng cao"` thu gọn với tổ chức `IND-PC`, placeholder tìm kiếm POS không hiện tem cân EAN-13, header `/customer-display` giữ 1 dòng trên viewport `>= 1024px`.
   - Theo dõi tab Network: chuyển trang nhanh trong Admin không lặp request `dashboard-summary` và `pricing/matrix?marginStatus=LOSS` trong vòng 30 giây.
   - Kiểm tra bản production build (`vite preview` hoặc dist) trên `/login` và `/customer/login`: không lộ hoặc điền sẵn tài khoản demo.
