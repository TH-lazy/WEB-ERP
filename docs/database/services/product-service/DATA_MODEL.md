# ProductService — Data Model, Master Data & Reference Data

## 9. Conceptual Data Model
- **Bounded Context:** Product Master Catalog, Variants, Multi-Unit Conversion & Formula Pricing
- **Aggregate Roots chính:** `cat.Categories`, `cat.Products`.
- Toàn bộ thực thể thuộc miền `ProductService` được cô lập hoàn toàn trong `Shop_CatalogDb`, chỉ giao tiếp với các miền khác qua mã tham chiếu logic (`OrganizationId`, `VariantRef`, `ProductRef`, `OrderNo`...) hoặc sự kiện Outbox/Inbox.

## 10. Logical Data Model
- Chuẩn hóa **3NF** cho các thực thể cốt lõi kết hợp **denormalized snapshot columns** tại các bảng giao dịch/bản sao để tránh truy vấn xuyên database (VD: `ProductNameSnapshot`, `UnitCostSnapshot`, `CatalogVariantSnapshots`).
- Tổng số quan hệ khóa ngoại vật lý nội bộ: **21** (chi tiết trong [CONSTRAINTS.md](./CONSTRAINTS.md)).

## 11. Physical Data Model
- Lưu trữ trên SQL Server với Clustered Primary Key (`UNIQUEIDENTIFIER` hoặc `BIGINT IDENTITY`), sử dụng `DATETIME2(0)` chuẩn UTC, `DECIMAL(18,2..4)` cho số liệu tài chính/kho, và `ROWVERSION` cho kiểm soát xung đột đồng thời.
- Các đối tượng lập trình vật lý:
  - **Stored Procedures (31):** `cat.usp_Brand_Create`, `cat.usp_Brand_GetAll`, `cat.usp_Category_Create`, `cat.usp_Category_GetAll`, `cat.usp_Category_Merge`, `cat.usp_Category_Update`, `cat.usp_PriceSchedule_Deactivate`, `cat.usp_PriceSchedule_GetActive`, `cat.usp_PriceSchedule_Upsert`, `cat.usp_PricingFormula_GetAll`, `cat.usp_PricingFormula_Upsert`, `cat.usp_Product_Create`, `cat.usp_Product_Deactivate`, `cat.usp_Product_GetAll`, `cat.usp_Product_GetById`, `cat.usp_Product_LookupByCode`, `cat.usp_Product_Update`, `cat.usp_Unit_Create`, `cat.usp_Unit_GetAll`, `cat.usp_UnitConversion_GetByProduct`, `cat.usp_UnitConversion_Upsert`, `cat.usp_Variant_Create`, `cat.usp_Variant_GetPriceHistory`, `cat.usp_Variant_SetPrice`, `dbo.sp_alterdiagram` ...
  - **Table-Valued Parameters (0):** None
  - **Views (0):** None
  - **Functions (3):** `cat.fn_NormalizeVietnamese`, `dbo.fn_diagramobjects`, `sec.fn_TenantAccessPredicate`
  - **Triggers (0):** None

## 19. Master Data
| Table | Mô tả nghiệp vụ | Tenant Isolation | Approx Rows |
| --- | --- | --- | --- |
| cat.Brands | Danh mục thương hiệu sản phẩm theo tổ chức. | OrganizationId Column (App/SP Filter) | 2444 |
| cat.Categories | Cây danh mục sản phẩm theo cửa hàng & ngành hàng, chứa AttributeSchemaJson và DefaultVatRate. | OrganizationId Column (App/SP Filter) | 1608 |
| cat.Products | Bảng gốc sản phẩm (Aggregate Root) đa ngành hàng, hỗ trợ SKU, Barcode, theo dõi tồn kho (STANDARD/SERIAL_IMEI/LOT_EXPIRY/WEIGHT_FORMULA), bảo hành và thông số kỹ thuật JSON. Là bảng duy nhất đang bật SQL Server RLS. | OrganizationId Column (App/SP Filter) + SQL RLS (Fail-Open) | 43235 |
| cat.ProductVariants | Các biến thể sản phẩm (size, màu sắc, cấu hình) sở hữu SKU/Barcode riêng để bán hàng và quản lý tồn kho. | Shared / Child-via-FK / Global | 74294 |


## 20. Reference Data
| Table | Mô tả nghiệp vụ | Soft Delete / Active | Approx Rows |
| --- | --- | --- | --- |
| cat.Attributes | Danh mục thuộc tính kỹ thuật sản phẩm. | IsActive Flag (Logical Deactivation) | 516 |
| cat.AttributeValues | Giá trị chi tiết của từng thuộc tính. | IsActive Flag (Logical Deactivation) | 6417 |
| cat.Units | Danh mục đơn vị tính chuẩn (PCS, BOX, CARTON, CHI, GRAM, KG...). | IsActive Flag (Logical Deactivation) | 24 |
