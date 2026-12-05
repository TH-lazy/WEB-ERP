# ERP ELITE V9.0 — QA HANDOFF: UAT HOTFIXES, 3-LAYER INDUSTRY GOVERNANCE, PRODUCT LIFECYCLE & ATOMIC AUTO-CODE

| Trường thông tin | Giá trị |
| --- | --- |
| **Document ID** | `ERP-HND-009` |
| **Document Title** | QA Handoff — ERP ELITE V9.0 (`ERP-SPEC-003 v1.1.0` Full 3 Waves + `OBS-V8-001` + QA Round 1 Defect Fixes) |
| **Version** | `1.2.0` |
| **Status** | `Review` (Bổ sung UAT Hotfix `DEF-CHECKOUT-001` — Sẵn sàng `QA-02` kiểm chứng) |
| **Author** | `DEV-01` |
| **Reviewer** | `QA-02` / `Project Owner` |
| **Branch** | `feat/v9-uat-industry-governance-lifecycle-autocode` |
| **Baseline Reference** | `ERP-SPEC-003 v1.1.0`, `QA-UAT-FEEDBACK-V8-001`, `QA-REVIEW-V8-002`, `QA-REVIEW-V9-001` |

---

## 01. Mục tiêu nhiệm vụ (Task Objective)

Triển khai trọn vẹn 3 Waves được Project Owner phê duyệt theo đặc tả `ERP-SPEC-003 v1.1.0` nhằm xử lý dứt điểm toàn bộ 8 phản hồi UAT (`DEF-UAT-001..004`, `IMP-ARCH-003`, `IMP-UX-005`, `IMP-ARCH-004`, `IMP-ARCH-005`) và quan sát `OBS-V8-001`:

- **Wave 1 (Hotfixes P0)**: Khắc phục lỗi tương phản chữ trên `/customer-display` & `/price-board` + Storefront Showcase Idle View; sửa lỗi 403 RBAC & token CSS sai tên trên `/admin/pricing/daily-schedules` & `/admin/orders/formula-pos`; sửa vòng lặp re-fetch nhấp nháy & rò rỉ cấu hình ngành trên `/admin/pricing/formulas`; cô lập mẫu in hóa đơn theo ngành trên `ReceiptPrintModal`.
- **Wave 2 (Anti-Leakage & POS UX)**: Kiến trúc 3 tầng từ điển thuật ngữ (`ORG > INDUSTRY > NEUTRAL`) kèm trang quản trị `/admin/settings/terminology`, `industryCapabilities.js`, cổng CI tự động `[5/7]` (`scripts/check-industry-isolation.mjs`) và `CustomerCombobox` hợp nhất cho cả hai màn hình POS.
- **Wave 3 (Lifecycle & Atomic Auto-Code)**: Vòng đời sản phẩm 2 chiều (`LifecycleStatus` × `StorefrontVisibility`) có kiểm soát đồng bộ POS/Storefront và bộ sinh mã ngắn nguyên tử (`SP-000001`, `DM-00001`, `CT-0001`, `BG-0001`, `KH-000001`, `NCC-00001`, `KHO-001`) khóa `UPDLOCK, HOLDLOCK` trên từng service DB.

---

## 02. Yêu cầu & Tiêu chí nghiệm thu (Requirements & Acceptance Criteria)

| Mã hạng mục | Mô tả | Trạng thái |
| --- | --- | --- |
| `DEF-UAT-001` | Cô lập CSS cho `/customer-display` & `/price-board` (chống `base.css` đè màu `h1..h6`), bỏ fallback `'STORE-JEWELRY'`, thêm Storefront Showcase Idle View cho ngành không dùng bảng giá ngày (0 giá vốn). | `IMPLEMENTED` |
| `DEF-UAT-002` | Sửa thứ tự check role trên `TenantAuthContext.hasPermission`, đồng bộ quyền từ `/api/auth/me` khi boot, seed idempotent `pricing.prices.*` + `settings.terminology.manage`, thay thế 100% ghost CSS token (`--surface`/`--surface-2`/`--border`). | `IMPLEMENTED` |
| `DEF-UAT-003` | Loại `selectedId` khỏi deps `loadAll` trên `FormulaManagementPage.jsx`, lọc `CALC_MODES` / `VisibleFields` / `UnitCodes` theo `industryCapabilities`. | `IMPLEMENTED` |
| `DEF-UAT-004` | Tạo `receiptTemplateRegistry.js` (5 mẫu in theo ngành), lọc tuyệt đối nút mẫu in trên `ReceiptPrintModal.jsx`, đồng bộ `useEffect`, seed `Print.DefaultReceiptTemplate`. | `IMPLEMENTED` |
| `IMP-ARCH-003` | Hệ thống Terminology CMS 3 tầng (`Shop_SettingsDb` schema `[set]`, `TerminologyController`, `TerminologyContext`, `/admin/settings/terminology`) + CI Gate `scripts/check-industry-isolation.mjs`. | `IMPLEMENTED` |
| `IMP-UX-005` | Hợp nhất `CustomerCombobox.jsx` (focus mở Top 8 + Khách lẻ, debounce 250ms, filter chips, 2-row info, keyboard `↑/↓/Enter/Esc`, ARIA, 2D USB CCCD + Tạo nhanh KH tự sinh mã) cho cả `CreateOrder` & `FormulaPosPage`. | `IMPLEMENTED` |
| `IMP-ARCH-004` | 4 cột Lifecycle trên `cat.Products`, đồng bộ ngược `IsActive/IsSellable/IsPurchasable`, `PATCH /api/products/{id}/lifecycle`, `ForStorefront=1` fail-closed, UI quản trị & Storefront `COMING_SOON` guard. | `IMPLEMENTED` |
| `IMP-ARCH-005` | Bảng `CodeSequences` + `usp_CodeSequence_Next` (`UPDLOCK, HOLDLOCK` + skip-existing) trên Catalog/CRM/Purchase/Inventory DB theo chuẩn mã ngắn (`ResetPolicy='NONE'`), API & 6 biểu mẫu UI hỗ trợ Auto-Code mặc định. | `IMPLEMENTED` |
| `OBS-V8-001` | Đồng bộ ngưỡng nhận diện VAT thập phân `<= 0.30` xuyên suốt C# (`FormulaPricingEngine.cs`), SQL (`17_V9`), JS (`formulaCalcEngine.js`) để VAT `1%` không bị nhân 100 thành `100%`. | `IMPLEMENTED` |

---

## 03. Tóm tắt triển khai (Implementation Summary)

1. **Database (`SQL/Table/17_V9_UatGovernance_Terminology_Lifecycle_AutoCode.sql`)**: Migration rerunnable 6 phần trên 6 DB (`Shop_IdentityDb`, `Shop_SettingsDb`, `Shop_CatalogDb`, `Shop_CrmDb`, `Shop_PurchaseDb`, `Shop_InventoryDb`), 100% Stored Procedures & TVP, đăng ký trong `deploy.manifest.json`.
2. **Backend (`.NET 8.0`)**:
   - `ERP.BuildingBlocks`: Bổ sung `MasterDataValidator.ValidateOptionalCode`, chỉnh `FormulaPricingEngine.NormalizeTaxRateToDecimal` hỗ trợ `rawTaxRate >= 1m`.
   - `IdentityService`: Nâng cấp `GET /api/auth/me` trả tập quyền thực tế từ DB hợp nhất với JWT claims.
   - `SettingsService`: Thêm `TerminologyController` (`/api/settings/terminology/*`), DTO, Repository (`[set].usp_Terminology_*` + TVP `[set].tt_TerminologyValueItem`), Service.
   - `ProductService`, `CrmService`, `PurchaseService`, `InventoryService`: Hỗ trợ bỏ trống mã khi tạo mới để SQL tự sinh và trả mã sinh ra (`productCode`, `categoryCode`, `formulaCode`, `itemCode`, `customerCode`, `supplierCode`, `warehouseCode`); thêm `PATCH /api/products/{productId}/lifecycle`, lọc `@ForStorefront`, trả `LifecycleStatus` trên `LookupByCode`.
3. **Frontend (`React 19 + Vite 8`)**:
   - Lõi năng lực & thuật ngữ: `industryCapabilities.js`, `receiptTemplateRegistry.js`, `i18n/common.js`, `i18n/industries/index.js`, `terminologyService.js`, `TerminologyContext.jsx`, `TerminologyManagementPage.jsx`.
   - Hotfixes & UX: `CustomerDisplay.css`, `PublicPriceBoard.css`, `CustomerDisplayPage.jsx`, `PublicPriceBoardPage.jsx`, `ReceiptPrintModal.jsx`, `FormulaManagementPage.jsx`, `DailyPriceSchedulePage.jsx`, `FormulaPosPage.jsx`, `CreateOrder.jsx`, `CustomerCombobox.jsx`, `HoldOrderTabs.jsx`, `VietQrPaymentBox.jsx`, `TenantAuthContext.jsx`.
   - Wave 3 UI: `ProductManagement.jsx`, `ProductListingPage.jsx`, `ProductDetailPage.jsx`, `IndustryProductCard.jsx`, `CategoryManagement.jsx`, `SupplierMgmt.jsx`, `CustomerList.jsx`, `WarehouseMgmt.jsx`.
4. **CI Anti-Leakage Gate**: `scripts/check-industry-isolation.mjs` tích hợp vào `scripts/verify-project.ps1` (7/7 gates, Pure ASCII).

---

## 04. Danh sách tệp & phân hệ ảnh hưởng (Affected Files & Modules)

- **SQL (local ignored by Git per repo policy)**: `SQL/Table/17_V9_UatGovernance_Terminology_Lifecycle_AutoCode.sql` (registered in `deploy.manifest.json`).
- **Backend (`API/`)**:
  - `API/INFRASTRUCTURE/ERP.BuildingBlocks/Validation/MasterDataValidator.cs`
  - `API/INFRASTRUCTURE/ERP.BuildingBlocks/Pricing/FormulaPricingEngine.cs`
  - `API/IDENTITY_SERVICE/IdentityService/IdentityService/Controllers/AuthController.cs`
  - `API/SETTINGS_SERVICE/SettingsService/Models/SettingsModels.cs`
  - `API/SETTINGS_SERVICE/SettingsService/Repositories/SettingsRepository.cs`
  - `API/SETTINGS_SERVICE/SettingsService/Services/SettingsAppService.cs`
  - `API/SETTINGS_SERVICE/SettingsService/Controllers/TerminologyController.cs`
  - `API/PRODUCT_SERVICE/ProductService/Models/CatalogModels.cs`
  - `API/PRODUCT_SERVICE/ProductService/Repositories/ProductRepository.cs`
  - `API/PRODUCT_SERVICE/ProductService/Repositories/MasterDataRepository.cs`
  - `API/PRODUCT_SERVICE/ProductService/Services/ProductCatalogService.cs`
  - `API/PRODUCT_SERVICE/ProductService/Services/MasterDataService.cs`
  - `API/PRODUCT_SERVICE/ProductService/Controllers/ProductsController.cs`
  - `API/PRODUCT_SERVICE/ProductService/Controllers/CategoriesController.cs`
  - `API/PRODUCT_SERVICE/ProductService/Controllers/PricingController.cs`
  - `API/CRM_SERVICE/CrmService/{Repositories/CrmRepository.cs,Services/CrmAppService.cs,Controllers/CustomersController.cs}`
  - `API/PURCHASE_SERVICE/PurchaseService/{Repositories/PurchaseRepository.cs,Services/PurchaseAppService.cs,Controllers/PurchaseControllers.cs}`
  - `API/INVENTORY_SERVICE/InventoryService/{Repositories/InventoryBalanceRepository.cs,Services/InventoryBalanceService.cs}`
  - `API/TESTS/ERP.UnitTests/V9IndustryGovernanceLifecycleAutoCodeTests.cs`
- **Frontend (`WEB/`)**:
  - `WEB/src/config/{industryCapabilities.js,receiptTemplateRegistry.js,adminNavigation.js}`
  - `WEB/src/i18n/{common.js,industries/index.js}`
  - `WEB/src/services/{terminologyService.js,catalogService.js}`
  - `WEB/src/context/{TerminologyContext.jsx,TenantAuthContext.jsx}`
  - `WEB/src/components/pos/{CustomerCombobox.jsx,CustomerQuickPicker.jsx,ReceiptPrintModal.jsx,HoldOrderTabs.jsx,VietQrPaymentBox.jsx}`
  - `WEB/src/modules/sales/pages/{CustomerDisplay.css,CustomerDisplayPage.jsx,FormulaPosPage.jsx,CreateOrder.jsx}`
  - `WEB/src/modules/pricing/pages/{PublicPriceBoard.css,PublicPriceBoardPage.jsx,DailyPriceSchedulePage.jsx,FormulaManagementPage.jsx}`
  - `WEB/src/modules/system/pages/TerminologyManagementPage.jsx`
  - `WEB/src/modules/masterdata/pages/{ProductManagement.jsx,CategoryManagement.jsx,SupplierMgmt.jsx,WarehouseMgmt.jsx}`
  - `WEB/src/modules/crm/pages/CustomerList.jsx`
  - `WEB/src/modules/shop/{pages/ProductListingPage.jsx,pages/ProductDetailPage.jsx,components/IndustryProductCard.jsx}`
  - `WEB/src/utils/formulaCalcEngine.js`, `WEB/src/App.jsx`
- **Scripts & Config**: `deploy.manifest.json`, `scripts/check-industry-isolation.mjs`, `scripts/verify-project.ps1`.

---

## 05. Quyết định kiến trúc (Architecture Decisions)

1. **Zero Industry-Biased Fallback**: Khi không có `industryCode`, mọi helper đều fallback về cấu hình trung tính `GENERIC` / `COMMON_TERMINOLOGY` — ngăn rò rỉ ngữ cảnh chéo ngành ngay từ tầng kiến trúc và được khóa cứng bằng CI Gate `check-industry-isolation.mjs`.
2. **Database-per-Service Auto-Code**: Mỗi service DB (`Shop_CatalogDb`, `Shop_CrmDb`, `Shop_PurchaseDb`, `Shop_InventoryDb`) sở hữu bảng `CodeSequences` và SP `usp_CodeSequence_Next` riêng, dùng khóa `UPDLOCK, HOLDLOCK` + vòng lặp `WHILE EXISTS` bỏ qua mã cũ đã tồn tại, bảo toàn ranh giới microservice và chống trùng mã dưới tải đồng thời.
3. **Backward-Compatible Lifecycle Sync**: `LifecycleStatus` tự động đồng bộ ngược sang `IsActive`, `IsSellable`, `IsPurchasable` và biến thể/chi nhánh để không phá vỡ bất kỳ luồng cũ nào (GRN/Inventory/Order).

---

## 06. Thay đổi cơ sở dữ liệu (Database Changes)

- **`Shop_IdentityDb`**: Idempotent `MERGE` 4 quyền (`pricing.prices.view/manage/override`, `settings.terminology.manage`) & gán role.
- **`Shop_SettingsDb`**: Tạo schema `[set]`, bảng `[set].TerminologyKeys`, `[set].TerminologyValues`, TVP `[set].tt_TerminologyValueItem`, 4 SP `[set].usp_Terminology_*`, seed 41 khóa chuẩn + 8 gói ngành + thiết lập `Print.DefaultReceiptTemplate`.
- **`Shop_CatalogDb`**: Thêm 4 cột Lifecycle + Check constraints + Index + backfill trên `cat.Products`; bảng `cat.CodeSequences` + `cat.usp_CodeSequence_Next`; nâng cấp `usp_Product_GetAll`, `usp_Product_Create`, `usp_Product_Update`, `usp_Product_Deactivate`, `usp_Product_LookupByCode`, `usp_Category_Create`, `usp_PricingFormula_Upsert`, `usp_PriceSchedule_Upsert`; thêm `cat.usp_Product_UpdateLifecycleStatus`.
- **`Shop_CrmDb` / `Shop_PurchaseDb` / `Shop_InventoryDb`**: Tạo `*.CodeSequences` + `*.usp_CodeSequence_Next` và nâng cấp `crm.usp_Customer_Create`, `pur.usp_Supplier_Create`, `inv.usp_Warehouse_Upsert` để tự sinh mã khi bỏ trống và trả về mã mới sinh.

---

## 07. Thay đổi API (API Changes)

- **SettingsService (`/api/settings/terminology`)**:
  - `GET /api/settings/terminology/effective?industryCode=&organizationId=` (`[AllowAnonymous]`)
  - `GET /api/settings/terminology/manage?industryCode=&moduleCode=` (`settings.system.view`)
  - `PUT /api/settings/terminology/tenant` (`settings.tenant.update`)
  - `POST /api/settings/terminology/reset` (`settings.tenant.update`)
- **ProductService (`/api/products`)**:
  - `PATCH /api/products/{productId}/lifecycle` (`product.products.update`)
  - `GET /api/products/paged` bổ sung query `lifecycleStatus`, `storefrontVisibility`, `forStorefront`
  - `POST /api/products`, `POST /api/categories`, `POST /api/pricing/formulas`, `POST /api/pricing/schedules` cho phép bỏ trống mã để tự sinh và trả mã sinh ra trong `data`.
- **CrmService / PurchaseService / InventoryService**: `POST /api/customers`, `POST /api/suppliers`, `POST /api/inventory/warehouses` cho phép bỏ trống mã để tự sinh và trả `customerCode` / `supplierCode` / `warehouseCode`.
- **IdentityService**: `GET /api/auth/me` trả tập quyền mới nhất từ DB hợp nhất với JWT claims.

---

## 08. Lệnh kiểm thử & Kết quả thực tế (Test Commands & Actual Results)

| Hạng mục kiểm thử | Lệnh thực thi | Kết quả thực tế | Trạng thái |
| --- | --- | --- | --- |
| Isolated LocalDB SQL 2x + 10 Smoke Tests | `sqllocaldb create ERP_V9_VERIFY` -> Full manifest + `17_V9` Pass 1 (`-b`) + `17_V9` Pass 2 (`-b`) + 10 SQL smoke checks | `ALL_V9_SQL_SMOKE_TESTS_PASSED` (Identity 4 perms, Terminology 3-layer + Reset, 20x unique `SP-*`, `DM-*`, `CT-*` + 1% VAT, `KH-*`, `NCC-*`, `KHO-*`, Lifecycle sync) | **COMPLETED** |
| Static & Anti-Leakage Gates `[1/7..5/7]` | `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify-project.ps1 -Quick` | `5/5 PASS` — `check-industry-isolation.mjs`: `0 violations` | **COMPLETED** |
| Backend Release Build (12 projects) | `dotnet build API/ERP_ELITE.sln -c Release --nologo` | `Build succeeded. 0 Warning(s), 0 Error(s)` | **COMPLETED** |
| Backend xUnit Suite | `dotnet test API/TESTS/ERP.UnitTests -c Release --no-build --nologo --verbosity minimal` | `Passed: 162, Failed: 0, Skipped: 0, Total: 162` | **COMPLETED** |
| QA Platform Tests | `dotnet test QA/tests/ERP.QA.PlatformTests -c Release --nologo --verbosity minimal` | `Passed: 16, Failed: 0, Skipped: 0, Total: 16` | **COMPLETED** |
| Frontend ESLint + Production Build | `Push-Location WEB; npm run lint; npm run build; Pop-Location` | `eslint .`: `0 errors, 0 warnings`; `vite build`: `✓ built in 7.62s` | **COMPLETED** |
| JS Runtime Parity (VAT 1%, Capabilities, Receipt) | `node -e "...formulaCalcEngine + industryCapabilities + receiptTemplateRegistry..."` | `JS_V9_PARITY_OK` (`pcTpls: ['K80_RETAIL', 'A5_TECH_WARRANTY']`) | **COMPLETED** |
| Full Debug `verify-project.ps1` (no `-Quick`) | `scripts/verify-project.ps1` | Gates `[1..5]` PASS; Debug `dotnet build` bị khóa file `MSB3021` do các tiến trình Debug cục bộ (`ApiGateway`, `OrderService`, ...) đang chạy trên máy trạm (Release build `0W/0E`). | **BLOCKED (Debug file lock by live local processes)** |

---

## 09. Hạn chế đã biết (Known Limitations)

- Để trải nghiệm đầy đủ các endpoint V9 mới trên môi trường runtime cục bộ (`:5100` / `:5173`), cần chạy `17_V9_UatGovernance_Terminology_Lifecycle_AutoCode.sql` lên SQL Server mục tiêu và khởi động lại các microservice `.NET` đang chạy (vốn đang giữ bản build V8 cũ).
- Nếu phiên đăng nhập cũ có JWT chưa chứa claim `pricing.prices.view/manage` trước khi chạy `17_V9`, `TenantAuthContext` đã tự đồng bộ quyền UI từ `/api/auth/me`; sau khi chạy migration SQL và đăng nhập lại (hoặc refresh token), JWT mới sẽ có đầy đủ claim từ DB cho mọi endpoint Backend.
- Kiểm thử E2E trình duyệt trực tiếp trên môi trường live chưa thực hiện trong lượt bàn giao này (`NOT_VERIFIED` — đề nghị `QA-02` chạy kịch bản Playwright/UAT sau khi restart service + migrate DB).

---

## 10. Rủi ro (Risks)

- **Rủi ro tương thích ngược Auto-Code**: Các tích hợp ngoài gửi chuỗi rỗng cho `ProductCode`/`CustomerCode` nay sẽ được sinh mã tự động thay vì bị từ chối `400`; các mã nhập tay sai định dạng vẫn bị chặn bởi `ValidateOptionalCode`.
- **Rủi ro đồng bộ `StorefrontVisibility`**: Sản phẩm chuyển sang `DRAFT`/`SUSPENDED`/`DISCONTINUED` tự động ép `StorefrontVisibility = 'HIDDEN'` để đảm bảo fail-closed trên Storefront.

---

## 11. Cập nhật tài liệu (Documentation Updates)

- Tạo tài liệu bàn giao 12 phần `docs/V9_UAT_INDUSTRY_GOVERNANCE_LIFECYCLE_AUTOCODE_HANDOFF.md`.
- Cập nhật `deploy.manifest.json` đăng ký `SQL/Table/17_V9_UatGovernance_Terminology_Lifecycle_AutoCode.sql`.

---

## 12. Kịch bản QA đề xuất (Recommended QA Scenarios for `QA-02`)

1. **Contrast & Storefront Showcase (`DEF-UAT-001`)**: Mở `/customer-display?org=STORE-PC` và `/price-board?org=STORE-PC` ở trạng thái IDLE (hiển thị Storefront Showcase, 0 giá vốn, WCAG AAA) và trạng thái CART + VietQR (mọi chữ sáng rõ, không bị đen trên nền tối).
2. **RBAC & Formula Flicker (`DEF-UAT-002`, `DEF-UAT-003`)**: Đăng nhập `admin_pc`, mở `/admin/pricing/daily-schedules` và `/admin/pricing/formulas` (không 403, không nhấp nháy, không hiện TLT/TLH/TLV/CHI/Vàng).
3. **Receipt Isolation (`DEF-UAT-004`)**: Thanh toán 1 đơn trên `STORE-PC` → `ReceiptPrintModal` chỉ hiện `Khổ K80` và `Khổ A5 (Phiếu Giao Hàng & Bảo Hành)`, tuyệt đối không có `"Giấy Đảm Bảo Vàng"`. Kiểm tra trên `STORE-JEWELRY` → hiện `Giấy Đảm Bảo Vàng`.
4. **Terminology CMS & CI Gate (`IMP-ARCH-003`)**: Sửa `product.singular` trên `/admin/settings/terminology` cho `STORE-PC` → xác nhận nhãn đổi tức thì, `STORE-JEWELRY` không bị ảnh hưởng; bấm Khôi phục mặc định. Chạy `node scripts/check-industry-isolation.mjs` xác nhận exit 0.
5. **CustomerCombobox (`IMP-UX-005`)**: Trên cả `CreateOrder` và `FormulaPosPage`, bấm focus ô khách hàng (mở ngay Khách lẻ + Top 8), duyệt phím `↓/↑/Enter`, lọc chip `Doanh nghiệp/VIP`, tạo nhanh KH bỏ trống mã → sinh `KH-000001`.
6. **Product Lifecycle (`IMP-ARCH-004` + `DEF-V9-001` + `OBS-V9-001`)**:
   - Tạo SP ở `DRAFT/HIDDEN`, `ACTIVE/POS_ONLY`, `SUSPENDED/HIDDEN`, `DISCONTINUED/HIDDEN`, `INCOMING_HOLD/COMING_SOON`.
   - Gọi ẩn danh `GET /api/products?forStorefront=false`, `GET /api/products/paged?forStorefront=false`, và `GET /api/products/{id}` với các SP không được mở bán công khai → xác nhận API ép `ForStorefront=true` (fail-closed) và trả `404 NotFound` trên `GetById`.
   - Kiểm tra `HomePage` & `ProductListingPage` chỉ hiện `PUBLISHED`/`COMING_SOON`; `ProductDetailPage` khóa mua cho mọi trạng thái `lifecycleStatus !== 'ACTIVE' || storefrontVisibility !== 'PUBLISHED'`.
   - Kiểm tra cả `CreateOrder.jsx` và `FormulaPosPage.jsx` chặn quét/thêm SP không `ACTIVE` kèm thông điệp chi tiết từng trạng thái (`INCOMING_HOLD`, `DRAFT`, `SUSPENDED`, `DISCONTINUED` + `statusReason`).
7. **Cross-Org Display Isolation (`DEF-V9-002`)**: Đăng nhập / chọn `STORE-JEWELRY` trong `localStorage`, sau đó mở trực tiếp `/price-board?org=STORE-PC` và `/customer-display?org=STORE-PC` → xác nhận zero thuật ngữ vàng bạc rò rỉ sang màn hình PC và `BroadcastChannel` mang đầy đủ `organizationId` & `industryCode`.
8. **Atomic Auto-Code (`IMP-ARCH-005`)**: Tạo mới bỏ trống mã trên Sản phẩm (`SP-000001`), Danh mục (`DM-00001`), Công thức (`CT-0001`), Bảng giá (`BG-0001`), Khách hàng (`KH-000001`), NCC (`NCC-00001`), Kho (`KHO-001`) và kiểm tra tạo song song không trùng mã.

---

## 13. Phụ lục Vòng 2 — Xử lý lỗi `QA-REVIEW-V9-001` (`v1.1.0`)

| Mã phát hiện | Mức độ | Giải pháp đã triển khai | Tệp thay đổi |
| --- | --- | --- | --- |
| `DEF-V9-001` | **High** | Tạo `StorefrontVisibilityGuard` fail-closed: mọi caller ẩn danh hoặc không có `product.products.view` bị ép `ForStorefront = true` trên `GetAll`/`GetPaged` và nhận `404 NotFound` trên `GetById` nếu sản phẩm không thuộc `{ACTIVE, INCOMING_HOLD} × {PUBLISHED, COMING_SOON}` hoặc `IsActive = false`. Cập nhật `HomePage.jsx` gửi `forStorefront: true` + giữ `lifecycleStatus`/`storefrontVisibility`; siết chặt `ProductDetailPage.jsx` khóa mua cho mọi trạng thái khác `ACTIVE + PUBLISHED` với banner phân biệt từng trạng thái. Bổ sung 21 test cases xUnit (`V9_07`, `V9_08`, `V9_09`). | `StorefrontVisibilityGuard.cs`, `ProductsController.cs`, `HomePage.jsx`, `ProductDetailPage.jsx`, `V9IndustryGovernanceLifecycleAutoCodeTests.cs` |
| `DEF-V9-002` | **Medium** | Nâng cấp `TerminologyContext.jsx` thêm `resolveStaticTerminologyDictionary(industryCode)` và `useIndustryTerminology(overrideIndustryCode, overrideOrgId)` cô lập hoàn toàn khỏi `activeOrg` trong `localStorage` khi có phạm vi chỉ định (`?org=X`). Cập nhật `PublicPriceBoardPage.jsx` và `CustomerDisplayPage.jsx` tải thuật ngữ theo `resolvedIndustry`/`resolvedOrgId` của tổ chức đích (trung tính khi đang tải org khác). Cập nhật `CreateOrder.jsx` và `FormulaPosPage.jsx` gửi kèm `organizationId` & `industryCode` qua `BroadcastChannel`. | `TerminologyContext.jsx`, `PublicPriceBoardPage.jsx`, `CustomerDisplayPage.jsx`, `CreateOrder.jsx`, `FormulaPosPage.jsx` |
| `OBS-V9-001` | **Low** | Nâng cấp `addProductToCart` trên `CreateOrder.jsx` kiểm tra `lifecycleStatus !== 'ACTIVE' || isSellable === false` và hiển thị lý do chi tiết từng trạng thái (`INCOMING_HOLD`, `DRAFT`, `SUSPENDED`, `DISCONTINUED` + `statusReason`) đồng nhất với `FormulaPosPage.jsx`. | `CreateOrder.jsx` |

### Kết quả kiểm chứng Vòng 2 (Actual Evidence)

| Hạng mục kiểm thử | Lệnh thực thi | Kết quả thực tế | Trạng thái |
| --- | --- | --- | --- |
| Static & Anti-Leakage Gates `[1/7..5/7]` | `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify-project.ps1 -Quick` | `5/5 PASS` — `check-industry-isolation.mjs`: `0 violations` | **COMPLETED** |
| Backend Release Build (12 projects) | `dotnet build API/ERP_ELITE.sln -c Release --nologo` | `Build succeeded. 0 Warning(s), 0 Error(s)` | **COMPLETED** |
| Backend xUnit Suite (incl. `V9_07..V9_09`) | `dotnet test API/TESTS/ERP.UnitTests -c Release --no-build --nologo --verbosity minimal` | `Passed: 183, Failed: 0, Skipped: 0, Total: 183` (+21 new fail-closed cases) | **COMPLETED** |
| QA Platform Tests | `dotnet test QA/tests/ERP.QA.PlatformTests -c Release --nologo --verbosity minimal` | `Passed: 16, Failed: 0, Skipped: 0, Total: 16` | **COMPLETED** |
| Frontend ESLint + Production Build | `Push-Location WEB; npm run lint; npm run build; Pop-Location` | `eslint .`: `0 errors, 0 warnings`; `vite build`: `✓ built in 9.59s` | **COMPLETED** |
| Isolated LocalDB SQL 2x + 10 Smoke Tests | Kế thừa từ Vòng 1 (không sửa đổi file SQL trong Vòng 2) | `ALL_V9_SQL_SMOKE_TESTS_PASSED` | **COMPLETED (Unchanged from Round 1)** |

---

## 14. Phụ lục UAT Hotfix — `DEF-CHECKOUT-001` (`v1.2.0`)

- **Vấn đề (HTTP 403 trên `/checkout`)**: `WEB/src/modules/shop/pages/CheckoutPage.jsx` trước đây gọi trực tiếp `orderService.recordPayment` (`POST /api/payments`, vốn bảo vệ bởi `[Authorize(Policy = "order.orders.update")]` dành riêng cho Staff) bằng JWT khách hàng Storefront khi `paymentMethod !== 'COD'`, gây lỗi `403 Forbidden` và rơi vào `catch` hiển thị thông báo sai lệch `"Đã ghi nhận mô phỏng (API chưa bật hoặc kho hết tồn)"`.
- **Giải pháp chuẩn bảo mật (KHÔNG hạ quyền `POST /api/payments`)**:
  1. Gỡ bỏ hoàn toàn lệnh gọi `orderService.recordPayment` khỏi `WEB/src/modules/shop/pages/CheckoutPage.jsx`; giữ nguyên 100% chính sách phân quyền Backend `order.orders.update` trên `POST /api/payments`.
  2. Tải cấu hình ngân hàng hiệu lực của tổ chức hiện hành qua `settingsService.getEffective()` (`GET /api/settings/effective`, `[AllowAnonymous]`) đọc `Payment.BankBin`, `Payment.BankAccountNo`, `Payment.BankAccountName`.
  3. Sau khi `POST /api/orders` thành công, với các phương thức online (`VIETQR`, `MOMO`, `CARD`, `INSTALLMENT`), hiển thị ngay panel xác nhận đơn hàng kèm mã đơn (có nút sao chép), trạng thái **Chờ xác nhận thanh toán**, component `VietQrPaymentBox` (`amount = created.grandTotal`, `addInfo = created.orderNo`), và hướng dẫn chờ đối soát qua **Webhook HMAC** hoặc **Thu ngân Admin**.
  4. Bổ sung prop tùy chọn `emptyHint` trên `WEB/src/components/pos/VietQrPaymentBox.jsx` (tương thích ngược 100% với POS) để Storefront hiển thị thông điệp thân thiện với khách hàng khi cửa hàng chưa cấu hình tài khoản ngân hàng.
  5. Thay thông báo `catch` mô phỏng bằng thông báo lỗi thực (`type: 'error'`) kèm `err.message`.
- **Bằng chứng kiểm chứng (`DEF-CHECKOUT-001`)**:
  - `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify-project.ps1 -Quick`: **`5/5 PASS`** (`check-industry-isolation.mjs`: `0 violations`).
  - `Push-Location WEB; npm run lint; npm run build; Pop-Location`: **`eslint .`: 0 errors, 0 warnings**; **`vite build`: `✓ built in 12.16s`**.
  - `API/` và `SQL/`: Không thay đổi (`POST /api/payments` giữ nguyên phân quyền `order.orders.update`).
- **Kịch bản đề nghị `QA-02` tái kiểm**:
  1. Đăng nhập tài khoản `CUSTOMER` trên Storefront, thêm sản phẩm vào giỏ, vào `/checkout` với phương thức `VIETQR` → bấm Đặt hàng → xác nhận chỉ phát sinh `POST /api/orders` (200/201), **KHÔNG** phát sinh request `POST /api/payments` (không còn 403), hiển thị panel xác nhận đơn + `VietQrPaymentBox` đúng `orderNo` & `grandTotal` + hướng dẫn chờ xác nhận qua Webhook HMAC / Thu ngân Admin.
  2. Thử trường hợp lỗi (ví dụ vượt tồn kho hoặc sản phẩm ngừng bán) → xác nhận hiển thị `alert-banner error` với thông báo lỗi thực từ API, tuyệt đối không còn chữ `"Đã ghi nhận mô phỏng"`.
  3. Thử đặt hàng phương thức `COD` → hiển thị panel xác nhận đơn COD thành công, không hiện khung chuyển khoản VietQR.
