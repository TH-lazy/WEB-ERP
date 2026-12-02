# ProductService — 16. Business Rules & 17. State Machine

## 16. Business Rules Đang Được Thực thi (`ENFORCED`)

| Rule ID | Rule Name | Description | Trigger | Validation | Enforcement Layer | Related Tables | Expected Result | Test Case | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| BR-CAT-001 | Unique ProductCode & Strict Active Default | ProductCode chuẩn hóa chữ hoa không trùng (THROW 50003); cat.usp_Product_GetAll mặc định @IsActive=1 để ẩn sản phẩm khác ngành; Category không được là cha của chính nó. | POST/PUT /api/products & /api/categories | MasterDataValidator + SP cat.usp_Product_Create / cat.usp_Category_Update | Application + Database SP + Unique Index | cat.Products, cat.Categories | 50003 Conflict / 50002 ValidationError | TEST-CAT-001 | SQL/Table/13_V6_MasterData_Business_Enrichment.sql:L549,L578,L798; ProductCatalogService.cs:L50-L85 |
| BR-CAT-002 | Bidirectional Multi-Hop Unit Conversion (BFS) | Hệ số quy đổi (MultiplyValue) phải > 0, FromUnitId != ToUnitId; hỗ trợ tìm đường quy đổi đa cấp 2 chiều bằng thuật toán BFS (VD: CARTON <-> PACK <-> CAN). | POST /api/products/{id}/unit-conversions & GET convert | ProductCatalogService.UpsertUnitConversionAsync & ConvertUnitAsync | Application + Database SP | cat.ProductUnitConversions, cat.Units | Trả hệ số quy đổi chính xác 6 chữ số thập phân | TEST-CAT-002 | ProductCatalogService.cs:L134-L231 |
| BR-CAT-003 | Default VAT Rate Bounds (0%–100%) | Thuế suất GTGT mặc định của danh mục phải nằm trong khoảng [0, 100]. | POST/PUT /api/categories | IF @DefaultVatRate < 0 OR @DefaultVatRate > 100 THROW 50002 | Database SP (cat.usp_Category_Create/Update) | cat.Categories | Chặn thuế suất âm hoặc > 100% | TEST-CAT-003 | SQL/Table/13_V6_MasterData_Business_Enrichment.sql:L495,L539 |
| BR-CAT-004 | Dynamic Formula Pricing Evaluation | Tính giá bán tự động theo công thức ngành hàng (VD: trang sức vàng bạc tính theo trọng lượng x giá vàng + tiền công) bằng FormulaPricingEngine. | POST /api/pricing/calculate | FormulaPricingEngine (ERP.BuildingBlocks) | Application + Database Config | cat.PricingFormulas | Giá tính toán không âm, có thể audit | TEST-CAT-004 | API/INFRASTRUCTURE/ERP.BuildingBlocks/Pricing/FormulaPricingEngine.cs; SQL/Table/11_V6_Category_And_Formula_Pricing.sql |


## 17. State Machine

_Not Applicable — Service chủ yếu quản lý Master/Configuration/Ledger CRUD (trạng thái nhị phân `IsActive` hoặc Append-Only)._
