# ERP ELITE — V7.0 Implementation & Independent QA Handoff Package
## Tái cấu trúc Menu Admin (`IMP-UX-001`) · Executive BI Dashboard (`IMP-UX-002`) · Multi-Layer Costing, Pricing & Closed-Loop P&L (`IMP-ARCH-001`)

| Field | Value |
| :--- | :--- |
| **Document ID** | `ERP-HANDOFF-007` *(Rev 1.2 — Đã khắc phục 100% defect Vòng 1 & Vòng 2 + Live LocalDB SQL/API/UI E2E Verified)* |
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
- **BuildingBlocks**: `API/INFRASTRUCTURE/ERP.BuildingBlocks/Pricing/CostLayerPricingEngine.cs`, `API/INFRASTRUCTURE/ERP.BuildingBlocks/Middleware/CorrelationIdMiddleware.cs`, `API/INFRASTRUCTURE/ERP.BuildingBlocks/Security/InternalServiceTokenHelper.cs`
- **InventoryService**: `Models/InventoryModels.cs`, `Repositories/InventoryBalanceRepository.cs`, `Services/InventoryBalanceService.cs`, `Controllers/InventoryBalanceController.cs`, `Workers/InventoryOutboxRelayWorker.cs`, `Program.cs`
- **OrderService**: `Models/OrderModels.cs`, `Repositories/OrderRepository.cs`, `Services/OrderAppService.cs`, `Services/PaymentAppService.cs`, `Workers/OrderBackgroundWorkers.cs`, `Controllers/OrdersController.cs`, `Program.cs`
- **PurchaseService**: `Controllers/PurchaseControllers.cs`
- **AccountingService**: `Models/AccountingModels.cs`, `Repositories/AccountingRepository.cs`, `Services/AccountingAppService.cs`, `Controllers/AccountingController.cs`
- **ProductService**: `Models/CatalogModels.cs`, `Repositories/MasterDataRepository.cs`, `Services/MasterDataService.cs`, `Controllers/PricingController.cs`
- **QA Platform**: `QA/src/ERP.QA.Application/QaApplicationServices.cs`
- **Unit Tests**: `API/TESTS/ERP.UnitTests/CostingAndPricingV7Tests.cs`
- **Frontend (`WEB/`)**: `package.json`, `package-lock.json`, `src/styles/tokens.css`, `src/config/adminNavigation.js`, `src/context/TenantAuthContext.jsx`, `src/components/Sidebar.jsx`, `src/components/Sidebar.css`, `src/components/Header.jsx`, `src/App.jsx`, `src/services/{orderService,inventoryService,catalogService,accountingService}.js`, `src/components/charts/{KpiMetricCard,RevenueProfitTrendChart,ChannelMixDonutChart,InventoryValuationChart}.jsx`, `src/modules/reports/pages/{GeneralDashboard.jsx,GeneralDashboard.css,SalesReport.jsx}`, `src/modules/sales/pages/CreateOrder.jsx`, `src/modules/inventory/pages/GoodsReceipt.jsx`, `src/modules/pricing/pages/{PricingManagementPage.jsx,CostLayersPage.jsx}`, `src/modules/purchase/pages/SupplierPayablesPage.jsx`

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

## 8. Test Commands & Actual Results (Re-test Round 3 — Post `QA-REVIEW-V7-002` Fixes & Live E2E)

- `dotnet build API/ERP_ELITE.sln -c Release --nologo` → **`COMPLETED (PASS)`** (`0 Warning(s), 0 Error(s)`).
- `dotnet test API/TESTS/ERP.UnitTests/ERP.UnitTests.csproj -c Release --no-build --nologo` → **`COMPLETED (PASS)`** (`Failed: 0, Passed: 129, Skipped: 0, Total: 129`, gồm 10 test V7 trong `CostingAndPricingV7Tests` bao phủ `DEF-V7-002..005` & `OBS-V7-003`).
- `dotnet test QA/tests/ERP.QA.PlatformTests/ERP.QA.PlatformTests.csproj -c Release --nologo` → **`COMPLETED (PASS)`** (`Failed: 0, Passed: 16, Skipped: 0, Total: 16` — `ACC15_SystemDiscovery` PASS).
- `scripts/verify-project.ps1` → **`COMPLETED (PASS 6/6)`** (`=== ALL VERIFICATION GATES PASSED ===`: Pure ASCII, `deploy.manifest.json`, Port `5100`, Zero Inline T-SQL, Debug build `0W/0E` + `129/129` xUnit, WEB lint `0` & Vite build).
- **Live SQL Execution & Rerunnability (Isolated LocalDB 17.0.1000.7 — không đụng `ADMIN`)** → **`COMPLETED (PASS)`**:
  - Pass 1 `SQL/Table/15_V7_Costing_Pricing_Analytics.sql` (`sqlcmd -I -b`): **0 SQL errors, 0 missing-object warnings** across all 6 DBs (`Shop_InventoryDb`, `Shop_CatalogDb`, `Shop_OrderDb`, `Shop_AccountingDb`, `Shop_SettingsDb`, `Shop_IdentityDb`).
  - Pass 2 `SQL/Table/15_V7_Costing_Pricing_Analytics.sql` (`sqlcmd -I -b`): **0 SQL errors** (100% Rerunnable / Idempotent).
  - Functional SQL Tests trên LocalDB cô lập: **3/3 PASS** (`AC-C1` FIFO `COGS=32M` + `AvgCost=12M` + `Dashboard=12M`; `SPECIFIC_ID` đổi `SerialItemId` sang `SOLD` & chặn bán trùng `50002`; `acc.usp_Event_PostOrderReturned` Mixed Return cân bằng `Debit=Credit=30M` & giữ nguyên đảo `156/632=10M`).
- **Live API E2E qua `ApiGateway :5100` (10 microservices thật trên LocalDB cô lập)** → **`COMPLETED (PASS 6/6)`**:
  - `E2E-1`: Login `ADMIN`, `SALE_STAFF`, `ACCOUNTANT` via `:5100`; `ACCOUNTANT` → `/api/Suppliers/debts` (`200`), `SALE_STAFF` → `/api/Orders/reports/daily-closing` (`200`), `SALE_STAFF` → `/api/InventoryBalance/cost-layers` (`403` `BR-06`), `POST /api/pricing/resolve-price` ẩn giá vốn thô với `SALE_STAFF`.
  - `E2E-2`: GRN-1 (`2×10M`) + GRN-2 (`2×12M`) → `InventoryOutboxRelayWorker` tự ghi GL `GRN_RECEIPT` (`156/331`) & đồng bộ `ProductService` Pricing Matrix (`Avg=11M, Latest=12M, NextFifo=10M`) → `SALE_STAFF` POS Auto-Issue (`3×11.5M`) trả `autoIssuedPos=true`, `autoIssuedCogs=32M`, tồn kho còn lại `AvgCost=12M`, `ValuationFifo=12M`, `dashboard-summary` `200`.
  - `E2E-3`: Bán cái thứ 4 (`1×11.5M` vs Lô B `12M`) → `COGS=12M` (lỗ `-500k`), `dashboard-overview` trả số liệu trung thực.
  - `E2E-4`: Bật `Pricing.BelowCostPolicy=BLOCK` qua `SettingsService :5106` → `SALE_STAFF` cố tình gửi `belowCostPolicy=ALLOW_WITH_WARNING` từ client bị chặn cứng `HTTP 400 ERR_BELOW_COST_BLOCKED` không lộ giá vốn `12,000,000`.
  - `E2E-5`: `SALE_STAFF` tạo phiếu trả hàng hỗn hợp (`1 SELLABLE + 1 DAMAGED`) → `200 OK`, `inventoryRestockedLines=2`, `returnedCogsAmount=10,666,666.67`.
  - `E2E-6`: `POST/GET /api/pricing/price-lists` tạo & đọc lại `VIP-E2E-2026` thành công.
- **Live Browser UI Verification (Playwright Headless Chrome trên `http://127.0.0.1:5173`)** → **`COMPLETED (PASS 13/13 UI Assertions)`**:
  - `UI-1..UI-5` (`AC-M2`): Login Admin, đủ 7 nhóm Domain ERP + Pinned, lọc tiếng Việt không dấu `"gia von"` → `"Lịch sử Giá vốn & Lô nhập"`, `Ctrl+K` + `Escape`, Collapsed Rail & Flyout Popover.
  - `UI-6` (`AC-D1/AC-D2`): `/admin/dashboard` hiển thị 6 KPI cards & 9 Recharts SVG charts.
  - `UI-7` (`DEF-V7-008`): `/admin/pricing/management` hiển thị SKU `E2E-GOLD-*` đã đồng bộ giá vốn + Tab `Bảng giá đa cấp` hiển thị `VIP-E2E-2026`.
  - `UI-8`: `/admin/pricing/cost-layers`, `/admin/purchase/payables`, `/admin/reports/sales`, `/admin/orders/create` render sạch.
  - `UI-9..UI-10` (`DEF-V7-008` & `AC-M1`): `SALE_STAFF` trên `/admin/orders/create` phát sinh **0 lỗi HTTP 403** từ Sidebar badges; mở thẳng `/admin/pricing/cost-layers` bị `AdminRoute` chặn.
- **Môi trường Shared `ADMIN` & `ERP.QA.Api :5200`** → **`NOT_VERIFIED`** *(tuân thủ nghiêm ngặt quy tắc không ghi DB dùng chung `ADMIN`; toàn bộ kiểm thử live đã chạy trên LocalDB cô lập và dọn sạch sau khi hoàn tất)*.

### Bảng đối chiếu khắc phục Defect Vòng 2 (`QA-REVIEW-V7-002`) & Phát hiện thêm trong Live E2E

| Mã | Mức độ | Khắc phục thực tế của `DEV-01` |
| :--- | :---: | :--- |
| `DEF-V7-009` | Critical | `inv.usp_Issue` đổi `s.SerialId` → `s.SerialItemId` (dòng 709, 734) khớp `inv.SerialItems` và thêm `ROLLBACK TRAN` trước `THROW 50002`. |
| `DEF-V7-010` | Critical | `inv.usp_Issue` đổi `UpdatedAtUtc = SYSUTCDATETIME()` → `UpdatedAt = GETDATE()` trên `inv.InventoryBalances`. |
| `DEF-V7-011` | Critical | `inv.usp_Dashboard_InventorySummary` `LEFT JOIN inv.Organizations o ON o.OrganizationId = w.OrganizationId` và đổi `w.DefaultCostingMethod` → `o.DefaultCostingMethod`. |
| `OBS-V7-001` | Low | `OrderAppService.ResolveTenantPricingPolicyAsync` chỉ cache 30s khi `SettingsService` trả `IsSuccessStatusCode`, loại bỏ cửa sổ fail-open 30s khi service timeout. |
| `OBS-V7-003` | Low | `CreateOrder.jsx` gửi `serialNo` trong `pricingParametersJson`, `ord.usp_Order_GetForShip` trả thêm `PricingParametersJson`, và `PaymentAppService.TryAutoIssuePosOrderAsync` trích xuất `SerialNo` truyền sang `ShipOrderLineRequest` cho `SPECIFIC_ID`. |
| *(E2E Fix 1)* | High | `OrderService/Program.cs` & `appsettings.json`: sửa port fallback `SettingsBaseUrl` từ `5109` → **`5106`** khớp `deploy.manifest.json` và khai báo đủ `ProductBaseUrl` (`5102`), `SettingsBaseUrl` (`5106`). |
| *(E2E Fix 2)* | High | `inv.usp_ReceiptPO_CreateV2` tự đảm bảo dòng `inv.InventoryBalances` inline (xóa phụ thuộc `inv.usp_InventoryBalance_Ensure`) và bổ sung seed idempotent cho `inv.DocumentTypeLkp` / `DocumentStatusLkp` / `InventoryReasonCodes`. |

### Bảng đối chiếu khắc phục 8 Defect từ `QA-REVIEW-V7-001`

| Defect ID | Mức độ | Khắc phục thực tế của `DEV-01` |
| :--- | :---: | :--- |
| `DEF-V7-001` | Critical | `inv.usp_Issue` cập nhật `inv.InventoryBalances.AvgCost = @RemainingAvgCost` cho FIFO/FEFO/SPECIFIC_ID; `inv.usp_Dashboard_InventorySummary` ưu tiên tính giá trị tồn kho từ `SUM(RemainingQty * EffectiveUnitCost)` của `inv.InventoryCostLayers` (nhất quán RS1 & RS2). |
| `DEF-V7-002` | Critical | `OrderAppService` đọc 100% `Pricing.BelowCostPolicy` / `Inventory.CostingMethod` từ `SettingsService`, `MinSellingPrice` từ `ProductService` và `NextFifoCost` từ `InventoryService` (bỏ qua hoàn toàn client payload); `CreateOrder.jsx` gọi `/api/pricing/resolve-price`, hiển thị Margin Guard (ẩn giá vốn với Cashier theo `BR-06`) & ô nhập `belowCostReason` cho Manager. |
| `DEF-V7-003` | High | Bổ sung `InternalSystemAuthDelegatingHandler` (scope `order-saga`) cho `InventoryInternalApi`/`ProductInternalApi`/`SettingsInternalApi` trong `OrderService`; `PaymentAppService` không nuốt lỗi Auto-Issue POS (ghi `LogError`, enqueue `PosAutoIssueFailed`, trả `autoIssueWarning`). |
| `DEF-V7-004` | High | `PaymentAppService.ComputeOrderPaidCogsPolicy` chỉ bật `IncludeCogs = true` đúng trên `autoIssuedCogs` khi chính phiên này vừa Auto-Issue POS (chặn triệt để double COGS với `PARTIAL_SHIPPED`); `InventoryOutboxRelayWorker.RelayGrnReceivedAsync` chỉ đánh dấu `Processed` khi cả `AccountingService` và `ProductService` đều trả HTTP 2xx. |
| `DEF-V7-005` | High | `inv.usp_Issue` (`SPECIFIC_ID`) bắt buộc `@Qty = 1`, kiểm tra `WarehouseId`, `VariantRef`, `SerialStatus = 'IN_STOCK'` (`THROW 50002` nếu sai/đã bán); `OrderAppService.ComputeReturnAccountingSummary` & `acc.usp_Event_PostOrderReturned` bảo toàn `ReturnedCogsAmount` của dòng `SELLABLE` trong phiếu trả hỗn hợp `SELLABLE + DAMAGED` và kẹp `@NetRev <= @RefundAmount` để `@Vat >= 0`. |
| `DEF-V7-006` | High | `SystemDiscoveryService` quét thêm `WEB/src/config/adminNavigation.js` (`routePath`) → `ERP.QA.PlatformTests` đạt `16/16 PASS`. |
| `DEF-V7-007` | Medium | Đồng bộ policy: `SuppliersController` (`purchase.suppliers.view`, `purchase.ap.view`, `purchase.ap.pay`) và `OrdersController` (`order.returns.manage`, `report.closing.view`). |
| `DEF-V7-008` | Medium | `Sidebar.jsx` kiểm tra `hasPermission('report.analytics.view')` / `hasPermission('pricing.prices.view')` trước khi gọi API badge; `PricingManagementPage.jsx` bổ sung Tab **Bảng giá đa cấp (`cat.PriceLists`)** đầy đủ CRUD + nút điều hướng nhanh sang Giá thời điểm & Lớp giá vốn. |

---

## 9. Known Limitations & Risks

- **Phát hiện Pre-existing ngoài phạm vi V7 (trong `deploy.manifest.json` bản V6)**: Khi nạp từ đầu một DB mới tinh theo `deploy.manifest.json`, `SQL/Func/04_CRM.sql` và `SQL/Func/05_Inventory_Api_Queries.sql` chạy sau `SQL/Table/13_V6_MasterData_Business_Enrichment.sql`, ghi đè lại phiên bản cũ (ít tham số hơn) của `crm.usp_Customer_GetPaged` và `inv.usp_Warehouse_GetAll` gây HTTP 500 (SQL Error `8144`) trên 2 endpoint V6 cũ này trong môi trường DB mới tinh (không ảnh hưởng các endpoint V7 mới). Đề xuất `Project Owner` / `QA-02` đưa vào task riêng điều chỉnh thứ tự `deploy.manifest.json`.
- Tab `Bảng giá đa cấp` trong `PricingManagementPage.jsx`: phần CRUD Header (`cat.PriceLists`) = **`IMPLEMENTED`**, phần CRUD chi tiết từng dòng SKU (`cat.PriceListItems`) = **`NOT_IMPLEMENTED`** (có thể mở rộng ở phase sau).
- Recharts chunk (~503KB minified / `140.86 kB` gzip) đã được tách vào lazy chunk của `GeneralDashboard`, không ảnh hưởng Storefront B2C.

---

## 10. Recommended QA Scenarios for `QA-02`

1. **RBAC Negative Route Guard (`AC-M1`)**: Đăng nhập tài khoản thiếu `product.products.view` / `inventory.stock.adjust` và mở thẳng URL `/admin/master/products`, `/admin/inventory/adjustment` → xác nhận `AdminRoute` chặn và trả `403`.
2. **Menu UX & Keyboard Accessibility (`AC-M2`)**: Thu gọn Sidebar (`72px`), hover/click icon nhóm mở Flyout Popover, bấm `Escape` đóng; mở `Ctrl+K` gõ `"gia von"` và điều hướng bằng `↑/↓/Enter`.
3. **Golden Costing Scenario (`AC-C1`, `AC-C2`)**: Chạy `15_V7` trên DB QA cô lập → Nhập GRN-01 `2×10tr`, GRN-02 `2×12tr` → Bán POS `3×11.5tr` → Kiểm chứng `ExactCOGS = 32tr`, `QtyOnHand = 1`, `QtyReserved = 0`, GL có đủ `156/331` & `111/511/3331/632/156`. Bán tiếp `1×11.5tr` → Kiểm chứng `GrossProfit = -500k` hiển thị đỏ trên Dashboard & `SalesReport`.
4. **Return COGS Reversal (`AC-C5`)**: Trả 1 cái `SELLABLE` → xác nhận `InventoryCostLayers` có dòng `RETURN_RESTOCK` đúng giá vốn gốc và `Shop_AccountingDb` có bút toán `Nợ 521, 3331 / Có 112` và `Nợ 156 / Có 632`.
5. **Executive Dashboard Graceful Degradation (`AC-D1`, `AC-D2`)**: Dừng `AccountingService :5108` → mở `/admin/dashboard` → xác nhận KPI & biểu đồ Doanh thu/Tồn kho hiển thị đầy đủ không crash.
