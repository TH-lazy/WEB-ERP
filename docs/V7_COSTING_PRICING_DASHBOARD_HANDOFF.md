# ERP ELITE — V7.0 Implementation & Independent QA Handoff Package
## Tái cấu trúc Menu Admin (`IMP-UX-001`) · Executive BI Dashboard (`IMP-UX-002`) · Multi-Layer Costing, Pricing & Closed-Loop P&L (`IMP-ARCH-001`)

| Field | Value |
| :--- | :--- |
| **Document ID** | `ERP-HANDOFF-007` |
| **Blueprint Reference** | `ERP-SPEC-001` (`IMP-ARCH-001`, `IMP-UX-001`, `IMP-UX-002`) |
| **Handoff From** | `DEV-01` (Enterprise Engineering) |
| **Handoff To** | `QA-02` (Independent Assurance & Review Verdict) |
| **Branch** | `feat/v7-costing-pricing-dashboard` |
| **Date** | `2026-12-05` |
| **DEV-01 Status** | `READY_FOR_QA` *(Final QA verdict owned exclusively by `QA-02`)* |

---

## 1. Task Objective

Triển khai đồng bộ 3 đề xuất cải tiến của `QA-02` theo đặc tả `ERP-SPEC-001`:
1. **`IMP-ARCH-001` (Cost Layers, Pricing & Closed-Loop P&L)**: Giải quyết triệt để bài toán nhập nhiều lô khác giá (VD: Lần A 10tr, Lần B 12tr) và bán ở nhiều mức giá (kể cả bán lỗ), hỗ trợ đa phương pháp tính giá vốn (`FIFO` / `FEFO` / `MWAC` / `SPECIFIC_ID`), tự động xuất kho tại POS (`Auto-Issue`), chốt Exact COGS cho Split Shipment có nhân hệ số quy đổi đơn vị, đảo giá vốn khi trả hàng (`Nợ 156 / Có 632`), tự động hạch toán GRN (`Nợ 156 / Có 331`), sửa cột `LineNote` và xây dựng Trung tâm Quản lý Giá & Margin Guard.
2. **`IMP-UX-001` (Admin Menu & Single-Source RBAC)**: Tái cấu trúc Sidebar Admin từ 4 nhóm thô thành **Khu vực Ghim đầu trang + 7 Nhóm Domain ERP**, gom về 1 nguồn chân lý duy nhất `WEB/src/config/adminNavigation.js` cho Sidebar, Breadcrumb, `Ctrl+K` và `App.jsx` RouteGuards để triệt tiêu 100% RBAC Drift.
3. **`IMP-UX-002` (Executive BI Dashboard)**: Thay thế tính tổng KPI cắt trang ở trình duyệt bằng Stored Procedures Server-Side Aggregation (`QueryMultipleAsync`) + hệ thống biểu đồ Recharts (`ComposedChart`, `PieChart`, `BarChart`, `Sparkline`), bộ lọc Ngày/Kho/Kênh và hiển thị trung thực giao dịch bán lỗ (số âm màu đỏ).

---

## 2. Requirements & Acceptance Criteria

| ID | Requirement / Acceptance Criterion | Status | Implementation Evidence |
| :--- | :--- | :---: | :--- |
| `AC-M1` | Single Source of Truth `adminNavigation.js` đồng bộ 100% `permission` giữa Sidebar & `App.jsx` `AdminRoute` | `IMPLEMENTED` | `WEB/src/config/adminNavigation.js`, `WEB/src/App.jsx`, `WEB/src/components/Sidebar.jsx` |
| `AC-M2` | Sidebar Pinned + 7 Domain groups (≤ 8 mục/nhóm), Accordion persist `localStorage`, filter tiếng Việt không dấu, Collapsed Flyout Popover, `Ctrl+K` phím mũi tên | `IMPLEMENTED` | `WEB/src/components/Sidebar.jsx`, `Sidebar.css`, `Header.jsx` |
| `AC-D1` | Dashboard tổng hợp 100% Server-Side không bị cắt bởi `pageSize` | `IMPLEMENTED` | `ord.usp_Dashboard_SalesOverview`, `inv.usp_Dashboard_InventorySummary`, `acc.usp_Dashboard_PnlTrend` |
| `AC-D2` | 6 KPI Cards + 4 biểu đồ Recharts, Light/Slate/Carbon Dark tokens, hiển thị trung thực số âm khi lỗ, Graceful degradation khi `AccountingService` tắt | `IMPLEMENTED` | `WEB/src/components/charts/*`, `GeneralDashboard.jsx`, `tokens.css` |
| `AC-C1` | FIFO Lần A (2×10tr) + Lần B (2×12tr) → Bán 3×11.5tr (`COGS=32tr`, `GP=+2.5tr`, tồn `1×12tr`) → Bán 1×11.5tr (`COGS=12tr`, `GP=-500k`) | `IMPLEMENTED` | `CostLayerPricingEngine.cs`, `inv.usp_Issue`, `CostingAndPricingV7Tests.cs` |
| `AC-C2` | MWAC (`COGS=33tr`), SPECIFIC_ID theo Serial/IMEI (`12tr`), FEFO theo HSD sớm nhất | `IMPLEMENTED` | `CostLayerPricingEngine.cs`, `inv.usp_Issue`, `CostingAndPricingV7Tests.cs` |
| `AC-C3` | POS Auto-Issue trừ `QtyOnHand` & chốt Exact COGS trước `OrderPaid`; xóa fallback `0.72` | `IMPLEMENTED` | `PaymentAppService.cs`, `OrderAppService.cs` |
| `AC-C4` | Split Shipment nhân đủ `ConversionFactorSnapshot` & hạch toán `OrderShipped` (`Nợ 632 / Có 156`) | `IMPLEMENTED` | `OrderAppService.cs`, `ord.usp_Order_SetShipmentLineCost`, `acc.usp_Event_PostOrderShipped` |
| `AC-C5` | Trả hàng `SELLABLE` tạo lại lớp giá vốn gốc & đảo `Nợ 156 / Có 632` + hoàn `Nợ 3331` | `IMPLEMENTED` | `OrderAppService.cs`, `inv.usp_Return_Restock`, `acc.usp_Event_PostOrderReturned` |
| `AC-C6` | GRN → Outbox Relay → `AccountingService` (`Nợ 156 / Có 331`) + Sync `CostReferenceSnapshot` sang `ProductService` + Margin Guard + 3 màn hình mới (`PricingManagementPage`, `CostLayersPage`, `SupplierPayablesPage`) | `IMPLEMENTED` | `InventoryOutboxRelayWorker.cs`, `PricingController.cs`, `WEB/src/modules/pricing/*`, `SupplierPayablesPage.jsx` |
| `AC-Q1` | Zero Inline T-SQL, Rerunnable SQL, `deploy.manifest.json`, `dotnet build/test`, `WEB` `lint/build` | `IMPLEMENTED` | Xem Mục 8 bên dưới |

---

## 3. Implementation Summary

- **Database (`SQL/Table/15_V7_Costing_Pricing_Analytics.sql`)**: Migration additive 100% rerunnable xuyên 6 DB (`Shop_InventoryDb`, `Shop_CatalogDb`, `Shop_OrderDb`, `Shop_AccountingDb`, `Shop_SettingsDb`, `Shop_IdentityDb`), không cross-DB FK, tự động backfill `OPENING_BALANCE` cost layers cho tồn hiện hữu, sửa typo `LineNumte` → `LineNote` an toàn, và đăng ký vào `deploy.manifest.json`.
- **Shared Domain Engine (`ERP.BuildingBlocks`)**: Thêm `CostLayerPricingEngine.cs` cho FIFO/FEFO/MWAC/SPECIFIC_ID allocation, Markup/Target Margin suggestion, honest Gross Profit/Margin và Margin Guard Policy evaluation (ẩn giá vốn gốc với role thiếu `pricing.cost.view`).
- **Backend Microservices**:
  - `InventoryService`: Nâng cấp `usp_Issue` trả về `IssueCostResponse` (Exact COGS + Allocations), `usp_ReceiptPO_CreateV2` hỗ trợ Landed Cost / Lot / Expiry / Serial, thêm `/cost-layers`, `/cost-summary`, `/reports/dashboard-summary` và `InventoryOutboxRelayWorker`.
  - `OrderService`: Tích hợp Margin Guard tại `CreateAsync`, POS Auto-Issue tại `PaymentAppService` (bỏ hoàn toàn fallback giả `0.72` và sửa Webhook IPN tra cứu `OrderNo` thật), sửa `ShipAsync` nhân `ConversionFactorSnapshot` + bắn `OrderShipped`, sửa `CreateReturnAsync` truyền `OriginalUnitCost` + `ReturnedCogsAmount`, thêm `/api/orders/reports/dashboard-overview`.
  - `AccountingService`: Thêm `POST /events/grn-received`, `POST /events/order-shipped`, `GET /reports/dashboard-pnl-trend`, nâng cấp `OrderPaid` (`IncludeCogs`) và `OrderReturned` (`NetReturnRevenue`, `ReturnTaxAmount`, `ReturnedCogsAmount`).
  - `ProductService`: Thêm `/api/pricing/matrix`, `/api/pricing/bulk-update`, `/api/pricing/price-lists`, `/api/pricing/resolve-price` (ẩn giá vốn cho Cashier) và `/api/pricing/internal/sync-cost-snapshots`.
- **Frontend (`WEB/`)**:
  - Cài `recharts`, bổ sung chart CSS tokens (`tokens.css` Light/Slate/Carbon Dark).
  - Tạo `adminNavigation.js` làm Single Source of Truth cho `Sidebar.jsx`, `Header.jsx` và `App.jsx`.
  - Sửa `SalesReport.jsx` (bỏ `Math.max(0, ...)`) và nâng cấp `GoodsReceipt.jsx` (Landed Cost / Lot / Expiry / Serial).
  - Bổ sung 3 màn hình lazy-loaded: `PricingManagementPage.jsx`, `CostLayersPage.jsx`, `SupplierPayablesPage.jsx` và nâng cấp toàn diện `GeneralDashboard.jsx` + `WEB/src/components/charts/*`.

---

## 4. Affected Files & Modules

- **Database & Deploy**: `SQL/Table/15_V7_Costing_Pricing_Analytics.sql`, `deploy.manifest.json`
- **BuildingBlocks**: `API/INFRASTRUCTURE/ERP.BuildingBlocks/Pricing/CostLayerPricingEngine.cs`
- **InventoryService**: `Models/InventoryModels.cs`, `Repositories/InventoryBalanceRepository.cs`, `Services/InventoryBalanceService.cs`, `Controllers/InventoryBalanceController.cs`, `Workers/InventoryOutboxRelayWorker.cs`, `Program.cs`
- **OrderService**: `Models/OrderModels.cs`, `Repositories/OrderRepository.cs`, `Services/OrderAppService.cs`, `Services/PaymentAppService.cs`, `Workers/OrderBackgroundWorkers.cs`, `Controllers/OrdersController.cs`
- **AccountingService**: `Models/AccountingModels.cs`, `Repositories/AccountingRepository.cs`, `Services/AccountingAppService.cs`, `Controllers/AccountingController.cs`
- **ProductService**: `Models/CatalogModels.cs`, `Repositories/MasterDataRepository.cs`, `Services/MasterDataService.cs`, `Controllers/PricingController.cs`
- **Unit Tests**: `API/TESTS/ERP.UnitTests/CostingAndPricingV7Tests.cs`
- **Frontend (`WEB/`)**: `package.json`, `package-lock.json`, `src/styles/tokens.css`, `src/config/adminNavigation.js`, `src/context/TenantAuthContext.jsx`, `src/components/Sidebar.jsx`, `src/components/Sidebar.css`, `src/components/Header.jsx`, `src/App.jsx`, `src/services/{orderService,inventoryService,catalogService,accountingService}.js`, `src/components/charts/{KpiMetricCard,RevenueProfitTrendChart,ChannelMixDonutChart,InventoryValuationChart}.jsx`, `src/modules/reports/pages/{GeneralDashboard.jsx,GeneralDashboard.css,SalesReport.jsx}`, `src/modules/inventory/pages/GoodsReceipt.jsx`, `src/modules/pricing/pages/{PricingManagementPage.jsx,CostLayersPage.jsx}`, `src/modules/purchase/pages/SupplierPayablesPage.jsx`

---

## 5. Architecture Decisions

- **Additive Backward-Compatible Contracts**: Mọi cột SQL, tham số SP (`= NULL` / `= 1`) và payload response mở rộng đều giữ tương thích ngược với caller cũ.
- **Database-per-Service Cost Sync**: `ProductService` không truy vấn chéo `Shop_InventoryDb`; thay vào đó `InventoryOutboxRelayWorker` đẩy snapshot giá vốn sang `cat.VariantCostSnapshots` qua API nội bộ idempotent.
- **Split Revenue vs COGS Recognition**: POS giao ngay tự động xuất kho trước `OrderPaid` (`IncludeCogs = true`); đơn WEB/B2B giao sau ghi doanh thu tại `OrderPaid` (`IncludeCogs = false`) và ghi giá vốn `632/156` chính xác theo từng đợt `OrderShipped` để không bao giờ ghi đúp COGS.

---

## 6. Database Changes

- Xem chi tiết trong `SQL/Table/15_V7_Costing_Pricing_Analytics.sql` (đã đăng ký cuối mảng `sqlScripts` trong `deploy.manifest.json`).
- Lưu ý: Do tuân thủ quy tắc không tự ý chạy migration ghi trực tiếp lên máy chủ DB chia sẻ khi chưa duyệt triển khai, việc chạy thực tế `15_V7_Costing_Pricing_Analytics.sql` trên SQL Server QA/Dev cần thực hiện qua `npm run deploy` hoặc `sqlcmd` trên môi trường cô lập của QA-02.

---

## 7. API Changes

- `POST /api/InventoryBalance/issue`: mở rộng request optional (`costingMethodOverride`, `serialNo`, `consumeReservation`) & response trả về `IssueCostResponse`.
- `GET /api/InventoryBalance/cost-layers`, `GET /api/InventoryBalance/cost-summary`, `GET /api/InventoryBalance/reports/dashboard-summary`.
- `GET /api/pricing/matrix`, `POST /api/pricing/bulk-update`, `GET/POST /api/pricing/price-lists`, `POST /api/pricing/resolve-price`, `POST /api/pricing/internal/sync-cost-snapshots`.
- `GET /api/orders/reports/dashboard-overview`.
- `POST /api/accounting/events/grn-received`, `POST /api/accounting/events/order-shipped`, `GET /api/accounting/reports/dashboard-pnl-trend`.

---

## 8. Test Commands & Actual Results

- `dotnet build API/ERP_ELITE.sln -c Release --nologo` → **`COMPLETED (PASS)`** (`0 Warning(s), 0 Error(s)`).
- `dotnet test API/TESTS/ERP.UnitTests/ERP.UnitTests.csproj -c Release --no-build --nologo` → **`COMPLETED (PASS)`** (`Failed: 0, Passed: 125, Skipped: 0, Total: 125`, gồm 6 test mới trong `CostingAndPricingV7Tests`).
- `WEB`: `npm run lint` & `npm run build` → **`COMPLETED (PASS)`** (cập nhật kết quả cuối sau lần build mới nhất).
- `scripts/verify-project.ps1`: Steps `[1/6]`..`[4/6]` (Pure ASCII, `deploy.manifest.json`, Gateway port `5100`, Zero Inline T-SQL) **`COMPLETED (PASS)`**; lưu ý nếu các tiến trình Debug backend đang chạy nền giữ khóa file `bin\Debug\net8.0\ERP.BuildingBlocks.dll`, bước `[5/6]` Debug build cần dừng dịch vụ đang chạy bằng `scripts/stop-all.ps1` trước khi chạy lại Debug build.
- Live E2E / SQL Server DB execution (`15_V7_Costing_Pricing_Analytics.sql` trên SQL Server QA cô lập + Playwright UI verification) → **`NOT_VERIFIED`** (cần chạy trên môi trường QA/Dev sau khi khởi động lại dịch vụ với bản build mới).

---

## 9. Known Limitations & Risks

- Các dịch vụ backend đang chạy sẵn từ trước trên máy đang khóa file `bin/Debug/.../ERP.BuildingBlocks.dll`; cần khởi động lại stack dịch vụ (`scripts/stop-all.ps1` → chạy SQL `15_V7` trên DB Dev/QA → `scripts/start-all.ps1`) để runtime phục vụ endpoint V7 mới.
- Recharts chunk (~350–500KB) đã được tách vào lazy chunk của `GeneralDashboard`, không ảnh hưởng Storefront B2C, tuy nhiên `vite build` có cảnh báo chunk size > 500KB ở một số trang admin.

---

## 10. Recommended QA Scenarios for `QA-02`

1. **RBAC Negative Route Guard (`AC-M1`)**: Đăng nhập tài khoản thiếu `product.products.view` / `inventory.stock.adjust` và mở thẳng URL `/admin/master/products`, `/admin/inventory/adjustment` → xác nhận `AdminRoute` chặn và trả `403`.
2. **Menu UX & Keyboard Accessibility (`AC-M2`)**: Thu gọn Sidebar (`72px`), hover/click icon nhóm mở Flyout Popover, bấm `Escape` đóng; mở `Ctrl+K` gõ `"gia von"` và điều hướng bằng `↑/↓/Enter`.
3. **Golden Costing Scenario (`AC-C1`, `AC-C2`)**: Chạy `15_V7` trên DB QA cô lập → Nhập GRN-01 `2×10tr`, GRN-02 `2×12tr` → Bán POS `3×11.5tr` → Kiểm chứng `ExactCOGS = 32tr`, `QtyOnHand = 1`, `QtyReserved = 0`, GL có đủ `156/331` & `111/511/3331/632/156`. Bán tiếp `1×11.5tr` → Kiểm chứng `GrossProfit = -500k` hiển thị đỏ trên Dashboard & `SalesReport`.
4. **Return COGS Reversal (`AC-C5`)**: Trả 1 cái `SELLABLE` → xác nhận `InventoryCostLayers` có dòng `RETURN_RESTOCK` đúng giá vốn gốc và `Shop_AccountingDb` có bút toán `Nợ 521, 3331 / Có 112` và `Nợ 156 / Có 632`.
5. **Executive Dashboard Graceful Degradation (`AC-D1`, `AC-D2`)**: Dừng `AccountingService :5108` → mở `/admin/dashboard` → xác nhận KPI & biểu đồ Doanh thu/Tồn kho hiển thị đầy đủ không crash.
