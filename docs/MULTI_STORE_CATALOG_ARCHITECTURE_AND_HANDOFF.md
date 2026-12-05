# Đặc Tả Kiến Trúc & Bàn Giao Nghiệm Thu — Danh Mục Sản Phẩm Đa Cửa Hàng (Multi-Store Catalog, Scoped Codes & Formula/Trade-In)

| Trường | Giá trị |
| :--- | :--- |
| **Document ID** | `ERP-SAD-014` |
| **Version** | `1.0.0` |
| **Status** | `Review` (Sẵn sàng bàn giao `QA-02`) |
| **Author** | `DEV-01` |
| **Reviewer** | `Project Owner` / `QA-02` |
| **Scope** | Toàn ngành hàng (`FIXED`, `WEIGHT_BASED`, `LENGTH_BASED`, `PACKAGING_UOM`, `JEWELRY_GOLD_CRAFT`, `BUYBACK`, `TRADE_IN`). Ví dụ nghiệm thu: `NT1C`. |

---

## 01. Tóm tắt điều hành (Executive Summary)

Triển khai chuẩn hóa danh mục sản phẩm đa tổ chức và đa chi nhánh (`V6.5`) theo 5 trụ cột:
1. **Kiểm soát phạm vi fail-closed trước khi mở trùng mã** (`IMPLEMENTED`): mọi API tra mã, truy cập theo ID, biến thể, ảnh, giá và quy đổi đơn vị đều kiểm tra quyền theo `OrganizationId` và `BranchCode`.
2. **Dùng chung danh mục trong tổ chức & giá/trạng thái bán riêng theo chi nhánh** (`IMPLEMENTED`): các tổ chức có danh mục riêng và được dùng trùng mã; các chi nhánh cùng tổ chức dùng chung `ProductId`/`VariantId` với `SellingPrice`, `BuyPrice`, `IsSellable`, `WarehouseRef` và `PricingMode` riêng qua `cat.BranchVariantCatalogs`.
3. **Tách mã bán hàng khỏi định danh (`ProductId`/`ProductVariantId`)** (`IMPLEMENTED`): bảng sổ mã `cat.CatalogCodeAssignments` quản lý `PRODUCT_CODE`/`SKU`/`BARCODE` theo phạm vi (`ORGANIZATION`/`BRANCH`) và hiệu lực thời gian (`EffectiveFromUtc`/`EffectiveToUtc`, `ACTIVE`/`RETIRED`). POS giải mã tất định (1 đích duy nhất, yêu cầu chọn biến thể khi có nhiều biến thể, báo lỗi `ERR_AMBIGUOUS_CODE` khi xung đột). Ghi đè mã chung cấp chi nhánh bắt buộc `confirmOverride = true` (`50010` / `ERR_ORG_CODE_OVERRIDE_REQUIRED`), POS ưu tiên mã chi nhánh.
4. **Đa chế độ tính giá & chốt snapshot giao dịch bất biến** (`IMPLEMENTED`): hỗ trợ giá cố định, cân ký, theo mét, quy cách đóng gói (UoM `ConversionFactor`/`BaseQtySnapshot`), vàng theo trọng lượng/tuổi vàng/tiền công, cùng luồng thu mua (`BUYBACK`) và thu đổi (`TRADE_IN`) theo `BuyPrice`. Chứng từ cũ lưu bất biến `ProductRef`, `VariantRef`, `MatchedCodeSnapshot`, `UnitCodeSnapshot`, `BaseUnitCodeSnapshot`, `BaseQtySnapshot`, `PricingModeSnapshot`, `PricingParametersJson`, `UnitPrice`, `UnitCostSnapshot`.
5. **Nghiệm thu & dọn dữ liệu kiểm thử tái lập được** (`IMPLEMENTED`): bổ sung `9` xUnit test (`MSC01..MSC09`) nâng tổng lên `119/119` và script kiểm thử SQL sống `scripts/test-multistore-catalog-acceptance.ps1` kèm SP dọn sạch dữ liệu test theo tiền tố an toàn (`ACC-MSC-` / `TEST-MSC-`).

---

## 02. Kiến trúc dữ liệu & Luồng xử lý (Diagrams & Data Models)

```mermaid
flowchart TD
    POS[POS / Storefront Request\nJWT org_id + X-Branch-Code] --> Guard[CatalogScopeGuard\nFail-Closed Org & Branch]
    Guard --> Lookup[cat.usp_Product_LookupByCode]
    Lookup --> BranchCode{Active BRANCH Code\nin CatalogCodeAssignments?}
    BranchCode -- Yes --> TargetCheck
    BranchCode -- No --> OrgCode[Active ORGANIZATION Code\nin CatalogCodeAssignments]
    OrgCode --> TargetCheck{Distinct Targets?}
    TargetCheck -- 0 --> NotFound[404 ERR_NOT_FOUND]
    TargetCheck -- ">1 Conflict" --> Ambig[400 ERR_AMBIGUOUS_CODE]
    TargetCheck -- "1 Product (>=2 Variants)" --> PickVar[REQUIRES_VARIANT_SELECTION]
    TargetCheck -- "1 Variant" --> Resolved[RESOLVED_VARIANT\nBranch Price/BuyPrice/Sellable]
    Resolved --> Checkout[POST /api/orders\nProductRef + VariantRef + Snapshots]
    Checkout --> InvRes[SALE -> Reserve BaseQty\nBUYBACK -> BuybackReceive at BuyPrice]
```

### Đối tượng CSDL mới / nâng cấp (100% Stored Procedures — Zero Inline T-SQL)

| Database | Đối tượng | Trạng thái | Mục đích |
| :--- | :--- | :---: | :--- |
| `Shop_CatalogDb` | `cat.BranchVariantCatalogs` | `IMPLEMENTED` | Giá bán, `BuyPrice`, `IsSellable`, `PricingMode`, công thức/bảng giá riêng theo chi nhánh trên `VariantId` dùng chung |
| `Shop_CatalogDb` | `cat.CatalogCodeAssignments` | `IMPLEMENTED` | Sổ mã bán hàng tách rời định danh theo `ScopeType`, `BranchCode`, `CodeType`, `EffectiveFromUtc..EffectiveToUtc`, `Status` |
| `Shop_CatalogDb` | `cat.ProductVariantPricing` (`+OrganizationId, BranchCode, BuyPrice`) | `IMPLEMENTED` | Lịch sử giá append-only theo tổ chức/chi nhánh |
| `Shop_CatalogDb` | `cat.PriceSchedules` (`+BranchCode, GoldPurityPercent`) | `IMPLEMENTED` | Bảng giá phiên theo chi nhánh & tuổi vàng `%` |
| `Shop_CatalogDb` | `cat.usp_Product_GetById`, `Update`, `Deactivate`, `Variant_*`, `UnitConversion_*`, `ProductImage_*` | `IMPLEMENTED` | Kiểm tra chặt `@OrganizationId` (`THROW 50006` Forbidden nếu khác tổ chức) |
| `Shop_CatalogDb` | `cat.usp_BranchCatalog_Upsert/GetByProduct`, `cat.usp_CatalogCode_Assign/Retire/List` | `IMPLEMENTED` | Quản lý danh mục chi nhánh, xác nhận ghi đè (`50010`), kết thúc & cấp lại mã |
| `Shop_OrderDb` | `ord.SalesOrders` (`+BranchCode, TransactionType, BuybackTotal, NetSettlementAmount`) | `IMPLEMENTED` | Hỗ trợ `SALE` / `BUYBACK` / `TRADE_IN` và chênh lệch thanh toán |
| `Shop_OrderDb` | `ord.SalesOrderLines` (`+LineType, BaseUnitCodeSnapshot, BaseQtySnapshot, ConversionFactorSnapshot, PricingModeSnapshot, PricingParametersJson, MatchedCodeSnapshot`) | `IMPLEMENTED` | Chốt bất biến thông số tính giá, đơn vị quy đổi, giá bán, giá vốn (`UnitCostSnapshot`) và mã đã quét |
| `Shop_InventoryDb` | `inv.Warehouses.BranchCode`, `inv.usp_InventoryBalance_BuybackReceive` | `IMPLEMENTED` | Ánh xạ kho-chi nhánh và nhập kho hàng thu mua theo `BuyPrice` cập nhật MWAC |
| 3 DB trên | `cat/ord/inv.usp_AcceptanceTest_Cleanup` | `IMPLEMENTED` | Dọn sạch dữ liệu kiểm thử tiền tố `ACC-MSC-` / `TEST-MSC-` |

---

## 03. API Contracts mới / nâng cấp

| Service | Method & Route | Auth Policy | Mô tả |
| :--- | :--- | :--- | :--- |
| `ProductService` | `GET /api/products/lookup?code=&branchCode=&atUtc=` | Scoped (`OrganizationId` bắt buộc) | Tra cứu POS tất định: `RESOLVED_VARIANT`, `REQUIRES_VARIANT_SELECTION`, hoặc `ERR_AMBIGUOUS_CODE` |
| `ProductService` | `GET /api/products/{productId}/branch-catalog` | `product.products.view` | Danh sách cấu hình giá/trạng thái bán theo chi nhánh |
| `ProductService` | `PUT /api/variants/{variantId}/branch-catalog` | `product.products.update` | Cập nhật giá bán, `BuyPrice`, `IsSellable`, `PricingMode` cho chi nhánh |
| `ProductService` | `GET /api/products/codes` | `product.products.view` | Sổ mã bán hàng đang hiệu lực & lịch sử đã kết thúc |
| `ProductService` | `POST /api/products/codes` | `product.products.update` | Cấp / ghi đè (`confirmOverride`) / cấp lại (`reassignPrevious`) mã theo tổ chức hoặc chi nhánh |
| `ProductService` | `POST /api/products/codes/{id}/retire` | `product.products.update` | Kết thúc hiệu lực mã cũ để chuẩn bị tái sử dụng |
| `ProductService` | `POST /api/pricing/calculate-buyback` | Public / POS | Tính giá trị thu mua theo `BuyPrice` & tuổi vàng |
| `ProductService` | `POST /api/pricing/calculate-trade-in` | Public / POS | Tính chênh lệch thu đổi (`Sale - Buyback`) |
| `InventoryService` | `POST /api/InventoryBalance/buyback-receive` | `[Authorize]` | Nhập tồn kho hàng thu mua/thu đổi với giá vốn = `BuyPrice` |
| `OrderService` | `POST /api/orders` | `[Authorize]` (`order.orders.create`) | Chốt đơn `SALE`/`BUYBACK`/`TRADE_IN`, bắt buộc `ProductRef`/`VariantRef` GUID thật và lưu đủ snapshot |

---

## 04. Bằng chứng kiểm thử & Bàn giao QA-02 (Evidence & QA Handoff)

### A. Kiểm thử ĐÃ CHẠY & ĐẠT (`PASSED`)
1. **Cổng kiểm chứng tổng hợp** (`.\scripts\verify-project.ps1`): **6/6 PASS**
   - `PS1 Pure-ASCII & Parser`: PASS
   - `deploy.manifest.json Integrity`: PASS
   - `Gateway Port 5100 Sync`: PASS
   - `Zero Inline T-SQL (API/**/*.cs)`: `0` vi phạm
   - `dotnet build API/ERP_ELITE.sln`: **12/12 projects — `0 Warning(s), 0 Error(s)`**
   - `dotnet test API/TESTS/ERP.UnitTests`: **`119/119 Passed` (`0 Failed, 0 Skipped`)** (gồm 9 test mới `MSC01..MSC09`)
   - `WEB npm run lint` & `npm run build`: **`0 Error(s)`**
2. **Triển khai SQL idempotent** (`SQL/Table/14_V6_MultiStore_Catalog_Codes_And_Pricing.sql`): chạy lặp 2 lần liên tiếp trên SQL Server phát triển đều `EXIT=0`.
3. **Kiểm thử nghiệm thu SQL sống tái lập được** (`.\scripts\test-multistore-catalog-acceptance.ps1`): **8/8 kịch bản PASS** + chạy lặp lại sạch sau dọn dữ liệu test:
   - Cách ly tổ chức (`50006` trên 7 thao tác cross-org: GetById, Update, Variant Create, SetPrice, PriceHistory, AddImage, UnitConversion).
   - Trùng mã `NT1C` giữa 2 tổ chức hoạt động độc lập.
   - Chi nhánh cùng tổ chức dùng chung `ProductId`/`VariantId` với giá bán, `BuyPrice`, `IsSellable` riêng.
   - Ghi đè mã chi nhánh trùng mã chung bị chặn (`50010`) nếu chưa xác nhận, thành công khi `confirmOverride = 1` và POS ưu tiên mã chi nhánh.
   - Đa biến thể + 5 chế độ giá (`FIXED`, `WEIGHT_BASED`, `LENGTH_BASED`, `PACKAGING_UOM` 2 thùng = 48 lon, `JEWELRY_GOLD_CRAFT`) + thu mua & thu đổi theo `BuyPrice` + nhập kho thu mua MWAC.
   - Kết thúc & cấp lại mã `NT1C` sang mặt hàng mới + đổi giá -> chứng từ cũ vẫn giữ nguyên `ProductRef`, `VariantRef`, `MatchedCodeSnapshot`, `UnitPrice`, `UnitCostSnapshot`, `PricingParametersJson`.

### B. Kiểm thử BỊ CHẶN (`BLOCKED`)
- **HTTP E2E trực tiếp qua API Gateway (`:5100`) & Playwright Browser E2E trên các cổng `:5001..:6008`**: `BLOCKED` trong phiên này vì cụm 10 runtime microservices (`IdentityService`, `ProductService`, `InventoryService`, `OrderService`, `ApiGateway`, `WEB`) hiện chưa được khởi chạy trong môi trường phiên làm việc (và `DEV-01` không tự ý bật cụm production/shared runtime khi chưa yêu cầu).

### C. Kiểm thử CHƯA CHẠY (`NOT_VERIFIED` / `NOT_RUN`)
- Kiểm thử UI trực quan trình duyệt cho màn hình `ProductManagement.jsx` (quản trị UI cấp/thu hồi mã chi nhánh — hiện các API và `catalogService.js` đã sẵn sàng, UI quản trị chi tiết sổ mã tại `ProductManagement.jsx` ở trạng thái `PROPOSED` cho đợt UI tiếp theo).
- Kiểm thử chịu tải đồng thời (k6) khi nhiều quầy POS cùng quét/cấp lại mã đồng thời.
- Đánh giá độc lập cuối cùng bởi `QA-02` qua `QA/` Platform v3.0 (`ERP.QA.Api :5200`) trước khi duyệt lên Production.

### D. Kịch bản đề xuất cho `QA-02`
1. Khởi chạy cụm local (`npm run deploy`) và chạy lại kiểm thử HTTP qua Gateway `:5100` với 2 tài khoản `STAFF` khác tổ chức và 2 tài khoản `BRANCH` khác chi nhánh kiểm chứng HTTP `403` trên toàn bộ endpoint ID/lookup/variant/image/price/UoM.
2. Chạy `.\scripts\test-multistore-catalog-acceptance.ps1 -SqlServer <TargetQA>` (có thể dùng `-CleanupOnly` để kiểm chứng dọn sạch và chạy lại từ đầu).
3. Kiểm thử UI POS (`CreateOrder.jsx` và `FormulaPosPage.jsx`) với mã `NT1C` (ưu tiên mã chi nhánh, popup chọn biến thể, chặn mã xung đột, thu đổi vàng theo `BuyPrice`).
