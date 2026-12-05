# ERP ELITE V8.0 — QA Handoff Package: Grid-First POS, Daily Price Board (Carry-Forward), Formula Governance, CCCD QR & Benchmark B1–B4

> **Document ID**: `ERP-HND-002`
> **Version**: `1.1.0` (Round 2 Fix Pass — Closed `DEF-V8-001`..`DEF-V8-005` from `QA-REVIEW-V8-001`)
> **Status**: `READY_FOR_QA` (Chờ QA-02 nghiệm thu Vòng 2)
> **Author**: `DEV-01` (Principal Enterprise Software Engineer)
> **Reviewer**: `QA-02` (Independent Assurance) & `Project Owner`
> **Source Specification**: `ERP-SPEC-002 v1.1.0` (`IMP-UX-003` + `IMP-ARCH-002` + `IMP-UX-004` + Benchmark `B1–B4`)
> **Git Branch**: `feat/v8-pos-grid-priceboard-formulas-cccd`

---

## 01. Document Control & Revision History

| Version | Date | Author | Summary |
| :--- | :--- | :--- | :--- |
| 1.0.0 | 2026-12-05 | DEV-01 | Hoàn thiện triển khai trọn gói ERP ELITE V8.0 theo `ERP-SPEC-002 v1.1.0` và bàn giao kiểm thử độc lập cho `QA-02`. |
| 1.1.0 | 2026-12-05 | DEV-01 | Khắc phục dứt điểm 5/5 lỗi từ `QA-REVIEW-V8-001` (`DEF-V8-001`, `DEF-V8-002`, `DEF-V8-003`, `DEF-V8-004`, `DEF-V8-005`), bổ sung Unit Tests (`138/138`) + JS parity tests + kiểm chứng LocalDB 2x. |

### Ma trận khắc phục lỗi từ `QA-REVIEW-V8-001` (Round 2 Closure)

| Defect ID | Mức độ | Nguyên nhân & Cách khắc phục | Bằng chứng xác minh |
| :--- | :--- | :--- | :--- |
| `DEF-V8-001` | CRITICAL | `PaymentAppService.ShouldEnqueueOrderPaidEvent` chỉ phát `OrderPaid` đúng 1 lần khi `INBOUND` đạt `PAID`/`OVERPAID` (không phát ở chặng 1 `PARTIAL_PAID` và tuyệt đối không phát cho `OUTBOUND` payout). Đồng thời bổ sung khóa chống trùng cấp `(OrganizationId, SourceType='ORDER_PAID', ReferenceNo=@OrderNo)` trong `acc.usp_Event_PostOrderPaid` (`16_V8` Part 6). | Unit Test `V8_07` PASS + LocalDB smoke test gọi `acc.usp_Event_PostOrderPaid` 2 lần với 2 `MessageId` khác nhau cho cùng 1 `OrderNo`: `AlreadyProcessed = 0` rồi `1`, `JournalEntryCountForSplitOrder = 1`. |
| `DEF-V8-002` | CRITICAL | Bổ sung `buildOrderLinePayloadAmounts(...)` trong `formulaCalcEngine.js` dùng `subTotalBeforeDiscount / effectiveWeight` làm `unitPrice` khi gửi `lineDiscount` lên `OrderService` -> triệt tiêu hoàn toàn Double-Discount (`qty * unitPrice - lineDiscount == taxableAmount`, sai số `<= 1đ`). | Node parity test PASS (`10M - 1M = 9M`, Gold TLV `12M` sai số `<= 1đ`). |
| `DEF-V8-003` | HIGH | Đồng nhất `[Authorize(Policy = "pricing.prices.manage")]` trên `UpsertSchedule`, `DeactivateSchedule`, `UpsertFormula` trong `PricingController.cs` khớp với `bulk-publish`, `bind-categories` và menu quản trị; đảm bảo seed quyền `pricing.prices.manage` cho `ADMIN`/`ORG_ADMIN`/`STORE_MANAGER` trong `16_V8`. | Reflection Unit Test `V8_09` PASS trên cả 5 mutation endpoints. |
| `DEF-V8-004` | HIGH | Chuẩn hóa 1 đơn vị VAT `%` (`0..30`) trong `cat.PricingFormulas.DefaultTaxRate`: thêm backfill idempotent `DefaultTaxRate * 100 WHERE DefaultTaxRate > 0 AND DefaultTaxRate <= 1` trong `16_V8` + chuẩn hóa tại `cat.usp_PricingFormula_Upsert`; `FormulaPricingEngine.NormalizeTaxRateToDecimal` hỗ trợ tương thích ngược cả `0..0.30` lẫn `>1..30`; UI `FormulaManagementPage` & `FormulaPosPage` chuẩn hóa qua `normalizeTaxRatePercent(...)`. | LocalDB smoke test `LegacyDecimalTaxFormulaCount = 0` (`5.000 / 8.000 / 10.000`) + Unit Test `V8_08` PASS + Node parity test PASS. |
| `DEF-V8-005` | MEDIUM | Truyền tường minh `amount: qrAmount` / `amount: vietQrAmount` (chỉ phần đợt 2 khi Split Payment) vào payload `vietQr` của `BroadcastChannel` từ `FormulaPosPage.jsx` & `CreateOrder.jsx`; `CustomerDisplayPage.jsx` dùng `displayState.vietQr.amount ?? displayState.netSettlementAmount`. | Code audit & ESLint/Vite build PASS. |

---

## 02. Task Objective (Mục tiêu nhiệm vụ)

Triển khai trọn gói **Phương án 1 + Phương án 2** theo bản thiết kế `ERP-SPEC-002 v1.1.0` đã được Project Owner phê duyệt, bao gồm 4 trụ cột:
1. **`IMP-UX-003` — Grid-First POS & Unified Checkout**: Thiết kế lại `/admin/orders/formula-pos` thành màn hình bán hàng 100% Grid-First (tách quản trị Bảng giá & Công thức ra trang riêng), nâng cấp Retail POS (`/admin/orders/create`) với chế độ Tile/Grid, sửa đơn giá trực tiếp (kèm Margin Guard & quyền `pricing.prices.override`), sửa triệt để lỗi `POS_FORMULA` Auto-Issue & Split Payment Idempotency, hỗ trợ Hold Orders (tối đa 5 đơn treo) và in bill K80 / Giấy đảm bảo vàng A5.
2. **`IMP-ARCH-002` — Daily/Session Price Board (Carry-Forward) & Formula Governance**: Xây dựng trang cập nhật giá hàng loạt `/admin/pricing/daily-schedules` (tự động đóng phiên cũ & tự động kế thừa phiên gần nhất cho mặt hàng chưa đổi giá hôm nay), Bảng Giá Niêm Yết TV công khai `/price-board` (Zero cost/margin exposure), trang quản trị Công thức & Gắn Nhóm hàng `/admin/pricing/formulas`, và cơ chế kế thừa 4 tầng (`BranchVariant > Product > Category > IndustryDefault`) trong `cat.usp_Product_LookupByCode`.
3. **`IMP-UX-004` — Extended CRM Customer Profile & Local CCCD QR Scanner**: Mở rộng bảng `crm.Customers` thêm 6 cột CCCD/nhân khẩu học, endpoint `GET /api/customers/lookup-identity` chống tạo trùng CCCD theo tổ chức (`THROW 50003`), tích hợp `html5-qrcode@2.3.8` giải mã 100% cục bộ tại trình duyệt (Zero image upload — NĐ 13/2023/NĐ-CP) + hỗ trợ máy quét 2D USB + component dùng chung `CustomerQuickPicker.jsx`.
4. **Benchmark `B1–B4`**: Parser mã vạch cân điện tử EAN-13 (`B1`), VietQR động theo cấu hình `SettingsService` (`B2`), Màn hình phụ hướng khách hàng `/customer-display` qua `BroadcastChannel` (`B3`), và Web Audio API + TTS phản hồi POS (`B4`).

---

## 03. Requirements & Acceptance Criteria Classification

| ID | Hạng mục | Trạng thái | Ghi chú kiểm chứng |
| :--- | :--- | :--- | :--- |
| AC-P01 | Grid-First POS (`/admin/orders/formula-pos`) + Retail POS (`/admin/orders/create`) + Hold Orders + K80/A5 Print | `IMPLEMENTED` | Build/Lint pass; JS calc parity verified |
| AC-P02 | `PaymentAppService` hỗ trợ `POS_FORMULA` Auto-Issue + Split Payment Idempotency + Outbound Payout (`BUYBACK`/`TRADE_IN`) | `IMPLEMENTED` | Unit tests `V8_05` PASS + SQL SP verified 2x |
| AC-P03 | Daily Price Board Carry-Forward + Auto-Close prior session (`cat.usp_PriceSchedule_BulkPublish` & `GetEffectiveBoard`) | `IMPLEMENTED` | LocalDB smoke test PASS (`OpenSessionsGold18K = 1`) |
| AC-P04 | Public TV Price Board (`/price-board`, `GET /api/pricing/public/price-board`) Zero cost/margin exposure | `IMPLEMENTED` | Strict Whitelist DTO `PublicPriceBoardItemDto` verified by Reflection test `V8_06` |
| AC-P05 | Formula Governance (`/admin/pricing/formulas`), Category Binding (`bind-categories`), 4-Level Lookup (`LookupByCode`) | `IMPLEMENTED` | LocalDB smoke test PASS + Category UI updated |
| AC-P06 | CRM 6 CCCD columns + `GET /api/customers/lookup-identity` + Duplicate CCCD `50003` guard | `IMPLEMENTED` | LocalDB smoke test PASS (`CaughtDupErrNo = 50003`) |
| AC-P07 | Local CCCD QR Parser (6/7 fields, UTF-8, date validation) & `CccdQrScannerModal` (Zero image upload, safe camera stop) | `IMPLEMENTED` | Node unit assertions PASS; physical webcam testing `NOT_VERIFIED` (cần thiết bị thật) |
| AC-P08 | `FormulaPricingEngine` (TLT/TLH/TLV, `TLH > TLT` guard, `LUONG/CHI/PHAN/LY/GRAM/KG` conversion) | `IMPLEMENTED` | C# `V8_01..V8_04` PASS + JS `formulaCalcEngine.js` 1-1 parity PASS |
| AC-P09 | Benchmark `B1` — Scale EAN-13 Barcode Parser (`20 + 5-digit PLU + 5-digit weight + checksum`) | `IMPLEMENTED` | Node unit assertions PASS |
| AC-P10 | Benchmark `B2` — Dynamic VietQR Payment Box (`Payment.BankBin / BankAccountNo / BankAccountName`) | `IMPLEMENTED` | Settings seeded (7 keys); offline/unconfigured fallback built; live bank transfer `NOT_VERIFIED` |
| AC-P11 | Benchmark `B3` — Dual-purpose Customer Display (`/customer-display`) via `BroadcastChannel('erp_elite_pos_display')` | `IMPLEMENTED` | Zero cost/margin fields transmitted; idle fallback to `/price-board` |
| AC-P12 | Benchmark `B4` — Web Audio API scan feedback & optional Vietnamese Web Speech TTS | `IMPLEMENTED` | Safe AudioContext fallback; toggleable in POS toolbar |

---

## 04. Implementation Summary (Tóm tắt triển khai)

- **Database (5 DBs, 100% Stored Procedures, 100% Rerunnable)**: Tạo mới migration `SQL/Table/16_V8_PosGrid_PriceBoard_Formulas_Cccd.sql` (đăng ký cuối cùng trong `deploy.manifest.json`) nâng cấp additive trên `Shop_CatalogDb`, `Shop_CrmDb`, `Shop_OrderDb`, `Shop_SettingsDb`, và `Shop_IdentityDb`.
- **Backend (.NET 8.0 + Dapper)**:
  - `ERP.BuildingBlocks`: Nâng cấp `FormulaPricingEngine.cs` hỗ trợ `CalculationMode`, `TotalWeight`/`StoneWeight`/`GoldWeight`, `ConvertGoldWeight(...)` chuẩn đơn vị vàng Việt Nam và Buyback TLV.
  - `ProductService`: Bổ sung 4 endpoint V8 trong `PricingController.cs` (`daily-board`, `schedules/bulk-publish`, `public/price-board`, `formulas/{formulaId}/bind-categories`), strict whitelist DTO `PublicPriceBoardItemDto`, nâng cấp `Categories` và `ProductLookup` 4 tầng.
  - `CrmService`: Mở rộng `CreateCustomerRequest`/`UpdateCustomerRequest` thêm 6 cột CCCD và thêm `GET /api/customers/lookup-identity` (fail-closed theo `_tenant.OrganizationId`).
  - `OrderService`: Mở rộng `PaymentAppService.cs` chấp nhận kênh `POS_FORMULA`, chặn Auto-Issue sớm khi `PARTIAL_PAID` (Split Payment Idempotency), và hỗ trợ `PaymentDirection = OUTBOUND` cho giao dịch chi trả khách (`BUYBACK`/`TRADE_IN`).
- **Frontend (React 19 + Vite 8 + Custom CSS Tokens)**:
  - Cài đặt `html5-qrcode@2.3.8` (`Apache-2.0`, 0 install scripts).
  - Tạo 4 utilities (`cccdQrParser.js`, `scaleBarcodeParser.js`, `posAudioFeedback.js`, `formulaCalcEngine.js`), 5 shared POS components (`CccdQrScannerModal.jsx`, `CustomerQuickPicker.jsx`, `HoldOrderTabs.jsx`, `VietQrPaymentBox.jsx`, `ReceiptPrintModal.jsx`), và 4 trang mới (`DailyPriceSchedulePage.jsx`, `PublicPriceBoardPage.jsx`, `CustomerDisplayPage.jsx`, `FormulaManagementPage.jsx`).
  - Thiết kế lại `FormulaPosPage.jsx` (100% Grid-First), nâng cấp `CreateOrder.jsx` (đồng thời sửa lỗi gọi nhầm `resolveEffectivePrice` -> `resolvePrice`), `CategoryManagement.jsx`, `CustomerList.jsx`, `adminNavigation.js`, và `App.jsx`.

---

## 05. Affected Files & Modules (Danh sách tệp thay đổi)

### Database & Manifest
- `SQL/Table/16_V8_PosGrid_PriceBoard_Formulas_Cccd.sql` *(new, local-only per gitignore)*
- `deploy.manifest.json` *(registered `16_V8`)*

### Backend (.NET 8.0)
- `API/INFRASTRUCTURE/ERP.BuildingBlocks/Pricing/FormulaPricingEngine.cs`
- `API/PRODUCT_SERVICE/ProductService/Models/CatalogModels.cs`
- `API/PRODUCT_SERVICE/ProductService/Repositories/MasterDataRepository.cs`
- `API/PRODUCT_SERVICE/ProductService/Services/MasterDataService.cs`
- `API/PRODUCT_SERVICE/ProductService/Services/ProductCatalogService.cs`
- `API/PRODUCT_SERVICE/ProductService/Controllers/PricingController.cs`
- `API/CRM_SERVICE/CrmService/Models/CrmModels.cs`
- `API/CRM_SERVICE/CrmService/Repositories/CrmRepository.cs`
- `API/CRM_SERVICE/CrmService/Services/CrmAppService.cs`
- `API/CRM_SERVICE/CrmService/Controllers/CustomersController.cs`
- `API/ORDER_SERVICE/OrderService/Models/OrderModels.cs`
- `API/ORDER_SERVICE/OrderService/Repositories/PaymentRepository.cs`
- `API/ORDER_SERVICE/OrderService/Services/PaymentAppService.cs`
- `API/TESTS/ERP.UnitTests/PosGridPriceBoardV8Tests.cs` *(new)*

### Frontend (React 19 + Vite 8)
- `WEB/package.json`, `WEB/package-lock.json` (`+html5-qrcode@2.3.8`)
- `WEB/src/services/catalogService.js`, `WEB/src/services/crmService.js`
- `WEB/src/utils/cccdQrParser.js`, `scaleBarcodeParser.js`, `posAudioFeedback.js`, `formulaCalcEngine.js` *(new)*
- `WEB/src/components/pos/CccdQrScannerModal.jsx`, `CustomerQuickPicker.jsx`, `HoldOrderTabs.jsx`, `VietQrPaymentBox.jsx`, `ReceiptPrintModal.jsx` *(new)*
- `WEB/src/modules/pricing/pages/DailyPriceSchedulePage.jsx`, `PublicPriceBoardPage.jsx`, `FormulaManagementPage.jsx` *(new)*
- `WEB/src/modules/sales/pages/CustomerDisplayPage.jsx` *(new)*
- `WEB/src/modules/sales/pages/FormulaPosPage.jsx`, `CreateOrder.jsx`
- `WEB/src/modules/masterdata/pages/CategoryManagement.jsx`
- `WEB/src/modules/crm/pages/CustomerList.jsx`
- `WEB/src/config/adminNavigation.js`, `WEB/src/App.jsx`

---

## 06. Architecture Decisions (Quyết định kiến trúc)

1. **Zero Cross-DB Query cho Public Price Board**: Thay vì truy vấn chéo `Shop_IdentityDb` từ `Shop_CatalogDb`, bổ sung bảng read-directory nhẹ `cat.OrganizationDirectory` trong `Shop_CatalogDb` để `cat.usp_PriceSchedule_GetEffectiveBoard` phân giải `orgCode`/`slug` hoàn toàn độc lập, không phụ thuộc độ trễ inter-service và không phá vỡ Database-per-Service.
2. **Strict Whitelist DTO (`PublicPriceBoardItemDto`)**: API công khai `[AllowAnonymous] GET /api/pricing/public/price-board` ánh xạ rõ ràng qua DTO đóng kín chỉ gồm giá niêm yết & biến động — bảo vệ tuyệt đối giá vốn/biên lợi nhuận bằng kiểm thử Reflection tự động (`V8_06`).
3. **100% Client-Side CCCD QR Decoding**: Toàn bộ giải mã ảnh/camera QR thực hiện cục bộ qua `html5-qrcode`, không gửi bất kỳ ảnh giấy tờ tùy thân nào qua mạng, tự động giải phóng luồng camera khi đóng modal hoặc unmount.
4. **Split Payment Auto-Issue Idempotency**: `PaymentAppService` chỉ kích hoạt `TryAutoIssuePosOrderAsync` khi trạng thái đơn đạt `PAID` hoặc `OVERPAID`, tránh xuất kho lặp hoặc hạch toán COGS sớm ở chặng 1 (`PARTIAL_PAID`).

---

## 07. Database Changes (Thay đổi cơ sở dữ liệu)

- **`Shop_CatalogDb`**: Bảng `cat.OrganizationDirectory`; mở rộng cột trên `cat.PriceSchedules` (`IsPublishedToBoard`, `DisplayOrder`, `BoardGroupName`, `BusinessDate`), `cat.PricingFormulas` (`CalculationMode`, `FormulaGroupName`, `DefaultScheduleItemCode`, `DefaultGoldPurityPercent`, `ApplyPurityFactor`, `VisibleFieldsJson`, `AllowManualPriceEdit`), `cat.Categories` & `cat.Products` (`DefaultPricingFormulaId`, `DefaultPriceScheduleItemCode`); TVPs `cat.tt_BulkPriceScheduleItem`, `cat.tt_GuidIdList`; SPs `cat.usp_PriceSchedule_Upsert`, `cat.usp_PriceSchedule_BulkPublish`, `cat.usp_PriceSchedule_GetEffectiveBoard`, `cat.usp_PricingFormula_GetAll`, `Upsert`, `BindCategories`, `cat.usp_Category_GetAll/Create/Update`, `cat.usp_Product_LookupByCode`.
- **`Shop_CrmDb`**: Mở rộng `crm.Customers` thêm 6 cột (`OldIdentityNo`, `DateOfBirth`, `Gender`, `PermanentAddress`, `IdentityIssuedDate`, `IdentityIssuedPlace`) + filtered index `IX_crm_Customers_Org_IdentityNo`; SP mới `crm.usp_Customer_GetByIdentityNo` và nâng cấp `GetPaged`/`Create`/`Update` (kèm kiểm tra trùng `IdentityNo` theo `OrganizationId` ném `THROW 50003`).
- **`Shop_OrderDb`**: Bổ sung `ord.Payments.PaymentDirection` (`INBOUND`/`OUTBOUND`) và nâng cấp `ord.usp_Payment_Record` xử lý đối chiếu `NetSettlementAmount` cho `BUYBACK`/`TRADE_IN`.
- **`Shop_SettingsDb`**: Seed nhóm `POS_OPERATIONS` và 7 cấu hình (`Pos.ScaleBarcodePrefix`, `Pos.ScalePluLength`, `Pos.ScaleWeightDivisor`, `Pos.EnableAudioFeedback`, `Payment.BankBin`, `Payment.BankAccountNo`, `Payment.BankAccountName`).
- **`Shop_IdentityDb`**: Seed quyền `pricing.prices.override` và cấp mặc định cho `ADMIN`, `ORG_ADMIN`, `STORE_MANAGER`.

---

## 08. API Changes (Thay đổi API)

| Method | Endpoint | Auth Policy | Mô tả |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/pricing/daily-board` | `pricing.prices.view` | Lấy bảng giá hiệu lực theo ngày (Carry-Forward + Delta) |
| `POST` | `/api/pricing/schedules/bulk-publish` | `pricing.prices.manage` | Công bố hàng loạt phiên giá mới (1 Transaction, auto-close phiên cũ) |
| `GET` | `/api/pricing/public/price-board` | `[AllowAnonymous]` | Bảng giá TV niêm yết công khai (Strict Whitelist, 0 giá vốn) |
| `POST` | `/api/pricing/formulas/{formulaId}/bind-categories` | `pricing.prices.manage` | Gán công thức mặc định cho danh sách Danh mục ngành |
| `GET` | `/api/customers/lookup-identity` | `crm.customers.view` | Tra cứu khách hàng theo CCCD/CMND hoặc SĐT (fail-closed theo Tenant) |
| `POST` | `/api/payments` | `order.orders.create` | Mở rộng `paymentDirection` (`INBOUND`/`OUTBOUND`), `POS_FORMULA` Auto-Issue & Split Payment guard |

---

## 09. Test Commands & Actual Results (Kết quả kiểm chứng thực tế)

| Hạng mục kiểm chứng | Lệnh thực thi | Kết quả thực tế | Trạng thái |
| :--- | :--- | :--- | :--- |
| Isolated LocalDB 2x SQL Rerunnable + Smoke Tests (R1 & R2) | `sqllocaldb create ERP_V8_R2_VERIFY` + `sqlcmd -I -b` (Pass 1 & Pass 2 `16_V8` trên 6 DB + `smoke_r2.sql`) | Pass 1 = 0 lỗi; Pass 2 = 0 lỗi; `LegacyDecimalTaxFormulaCount = 0`; `JournalEntryCountForSplitOrder = 1` (2 `MessageId` khác nhau); `OpenSessionsGold18K = 1`; `CaughtDupErrNo = 50003` | `COMPLETED` |
| .NET 8 Release Build | `dotnet build API/ERP_ELITE.sln -c Release --nologo` | `Build succeeded. 0 Warning(s), 0 Error(s)` (12/12 projects) | `COMPLETED` |
| Backend Unit Tests | `dotnet test API/TESTS/ERP.UnitTests/ERP.UnitTests.csproj -c Release --no-build --nologo` | `Passed! Failed: 0, Passed: 138, Skipped: 0, Total: 138` (bao gồm 9 test V8 mới `V8_01..V8_09`) | `COMPLETED` |
| QA Platform Self-Tests (ACC15 Discovery) | `dotnet test QA/tests/ERP.QA.PlatformTests/ERP.QA.PlatformTests.csproj -c Release --nologo` | `Passed! Failed: 0, Passed: 16, Skipped: 0, Total: 16` | `COMPLETED` |
| Client JS Utilities Parity Tests (R1 & R2) | `node --input-type=module` (`cccdQrParser.js`, `scaleBarcodeParser.js`, `formulaCalcEngine.js`) | `ALL_JS_V8_UTIL_TESTS_PASSED` + `POST_LINT_JS_PARITY_PASSED` (xác minh 0 Double-Discount & chuẩn hóa VAT 10%) | `COMPLETED` |
| Mandatory Project Verification Gate | `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/verify-project.ps1` | `=== ALL VERIFICATION GATES PASSED ===` (`6/6 PASS`: ASCII PS1, Manifest, Port 5100, Zero Inline T-SQL, 0W/0E + 138/138 xUnit, ESLint 0 lỗi + Vite build) | `COMPLETED` |
| Physical Webcam CCCD Scan / Live Bank VietQR Settlement | Yêu cầu thiết bị phần cứng webcam/máy quét thật & tài khoản ngân hàng live | Chưa thực hiện trên phần cứng vật lý (đã verify parser + UI modal) | `NOT_VERIFIED` |

---

## 10. Known Limitations & Risks (Hạn chế & Rủi ro)

1. **HTTPS / Localhost requirement cho Webcam**: Trình duyệt chặn `navigator.mediaDevices.getUserMedia` trên các domain HTTP không bảo mật (khác `localhost`). Đã có cơ chế phát hiện `window.isSecureContext` và fallback sang Máy quét 2D USB hoặc Chọn ảnh QR cục bộ.
2. **Same-Origin cho `BroadcastChannel`**: Màn hình phụ `/customer-display` đồng bộ tức thời với POS thu ngân khi mở cùng origin trình duyệt (màn hình kép trên cùng máy POS). Nếu triển khai trên thiết bị độc lập khác mạng, có thể bổ sung SignalR/WebSocket ở pha sau.
3. **Deploy SQL vào môi trường QA/Dev**: Tệp `SQL/Table/16_V8_PosGrid_PriceBoard_Formulas_Cccd.sql` đã đăng ký vào `deploy.manifest.json` nhưng không commit vào Git repo công khai theo quy ước `.gitignore` (`SQL/` bị loại trừ). Cần chạy script trên môi trường QA DB cô lập trước khi QA-02 chạy E2E live.

---

## 11. Documentation Updates (Cập nhật tài liệu)

- Tạo mới tài liệu bàn giao 12 phần `docs/V8_POS_GRID_PRICEBOARD_FORMULAS_CCCD_HANDOFF.md`.
- Cập nhật `deploy.manifest.json` thêm `SQL/Table/16_V8_PosGrid_PriceBoard_Formulas_Cccd.sql`.

---

## 12. Recommended QA Scenarios (Kịch bản kiểm thử đề xuất cho QA-02)

1. **Grid-First POS & Auto-Issue (`AC-P01`, `AC-P02`)**: Tạo đơn bán vàng TLT `150 LY`, TLH `10 LY` -> kiểm tra `TLV = 140 LY`, thành tiền khớp `FormulaPricingEngine`, thanh toán Split Payment (`CASH` + `VIETQR`) -> xác nhận `PARTIAL_PAID` ở chặng 1 không xuất kho sớm và `PAID` ở chặng 2 kích hoạt Auto-Issue đúng 1 lần (`QtyOnHand` trừ chính xác, `COGS` không bị đúp).
2. **Trade-In Store-Pays (`BUYBACK` > `SALE`)**: Tạo đơn thu đổi với tổng thu mua lớn hơn tổng bán mới -> xác nhận `NetSettlementAmount < 0`, ghi nhận `PaymentDirection = OUTBOUND` (`CASH_PAYOUT`).
3. **Daily Price Board Carry-Forward & Public TV Board (`AC-P03`, `AC-P04`)**: Kiểm tra `GET /api/pricing/daily-board` phân biệt đúng `UPDATED_TODAY` vs `CARRIED_FORWARD`; công bố phiên mới cho `GOLD-18K` -> kiểm tra chỉ còn đúng 1 phiên mở (`EffectiveToUtc IS NULL`); gọi ẩn danh `GET /api/pricing/public/price-board?orgCode=STORE-JEWELRY` -> kiểm tra HTTP 200 và JSON trả về có **0** trường giá vốn/biên lợi nhuận.
4. **Formula Governance & 4-Level Inheritance (`AC-P05`)**: Gán công thức `GOLD-9999-LY` cho một danh mục qua `/admin/pricing/formulas` -> quét sản phẩm thuộc danh mục đó tại `/admin/orders/formula-pos` -> kiểm tra tự động nạp cột `TLT/TLH/TLV` và đơn vị `LY`.
5. **CCCD QR Duplicate Protection (`AC-P06`, `AC-P07`)**: Mở modal quét QR CCCD -> nhập chuỗi 7 trường qua tab `Máy quét 2D USB` -> lưu khách hàng mới -> quét lại đúng CCCD đó -> xác nhận hệ thống tự động gọi `GET /api/customers/lookup-identity` và gán lại khách hàng cũ (không tạo trùng; và tạo trùng trực tiếp qua API bị chặn `409 Conflict` / SQL `50003`); kiểm tra tab Network có **0** request upload ảnh.
6. **Benchmark `B1–B4` (`AC-P09..AC-P12`)**: Quét mã EAN-13 cân điện tử hợp lệ (`20` + 5 số PLU + 5 số gram + check digit) -> kiểm tra tự động điền trọng lượng `KG`; mở `/customer-display` ở tab thứ 2 -> thêm hàng trên POS -> xác nhận màn hình phụ hiển thị giỏ hàng + VietQR và quay về `/price-board` sau 10s khi hoàn tất đơn.
