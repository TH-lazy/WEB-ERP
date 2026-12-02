# ProductService — Service & Database Overview (`SVC-PRODUCT`)

## 1. Service Overview
- **Service ID:** `SVC-PRODUCT` | **Tên Service:** `ProductService` | **Port:** `:5102`
- **Project Path:** `API/PRODUCT_SERVICE/ProductService/ProductService.csproj`
- **Technology Stack:** .NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4
- **Background Workers:** None
- **Source Metrics:** 13 file C# · 19 Models/DTOs · 28 HTTP Endpoints · 24 Stored Procedures được gọi.

## 2. Business Responsibility
Quản lý danh mục sản phẩm đa ngành (8 ngành hàng), biến thể (SKU/Barcode), thuộc tính động, hình ảnh, thương hiệu, đơn vị tính và đồ thị quy đổi đa cấp (BFS), bảng giá theo lịch (PriceSchedules) và công thức tính giá động (PricingFormulas - VD giá vàng/trọng lượng).

## 3. Bounded Context
**Product Master Catalog, Variants, Multi-Unit Conversion & Formula Pricing** — Quyền sở hữu: **Owner (Source of Truth)**.

## 4. Database Overview
- **Database ID:** `DB-CATALOG` | **Database Name:** `Shop_CatalogDb`
- **DBMS:** Microsoft SQL Server `15.0.2000.5` (Express Edition (64-bit))
- **Compatibility Level:** `150` | **Collation:** `SQL_Latin1_General_CP1_CI_AS` | **Recovery Model:** `SIMPLE`
- **Dung lượng cấp phát (Runtime):** Data `328.00 MB` · Log `584.00 MB`
- **Tổng số đối tượng:** 3 Schemas · **17 Tables** · **171 Columns** · 17 PKs · 21 FKs · 1 UQs · 2 CHECKs · 55 DEFAULTs · **33 Indexes** · **31 SPs** · 0 Views · 3 Functions · 0 Triggers · 0 TVPs · 1 RLS Policies.

## 5. Database Provider
Microsoft.Data.SqlClient 6.1.4 + Dapper 2.1.66 (Zero Inline T-SQL / 100% Stored Procedures)

## 6. DbContext
- **Class:** `CatalogDbContext (Dapper SqlConnection Factory)`
- **Source Path:** `API/PRODUCT_SERVICE/ProductService/Data/CatalogDbContext.cs`
- **Cơ chế:** Không dùng EF Core; triển khai Connection Factory (`CreateConnection() => new SqlConnection(_connectionString)`) kết hợp Dapper `CommandType.StoredProcedure`.

## 7. Schema Inventory
| Schema | Vai trò | Số bảng |
| --- | --- | --- |
| cat | Schema thuộc Shop_CatalogDb | 16 |
| dbo | Schema thuộc Shop_CatalogDb | 1 |
| sec | Schema thuộc Shop_CatalogDb | 0 |


## 8. Table Inventory
| Table ID | Table | Phân loại | AR | Primary Key | Cols | FKs | Idx | Approx Rows | Tenant Isolation | Concurrency | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| TBL-PRODUCT-ATTRIBUTES | cat.Attributes | Reference Data | No | AttributeId | 7 | 0 | 1 | 516 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PRODUCT-ATTRIBUTEVALUES | cat.AttributeValues | Reference Data | No | AttributeValueId | 10 | 1 | 1 | 6417 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PRODUCT-BRANDS | cat.Brands | Master Data | No | BrandId | 7 | 0 | 1 | 2444 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PRODUCT-CATEGORIES | cat.Categories | Master Data | Yes | CategoryId | 14 | 1 | 2 | 1608 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PRODUCT-PRICESCHEDULES | cat.PriceSchedules | Transaction Data | No | PriceScheduleId | 16 | 0 | 2 | 11 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PRODUCT-PRICINGFORMULAS | cat.PricingFormulas | Transaction Data | No | FormulaId | 17 | 0 | 2 | 4 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PRODUCT-PRODUCTATTRIBUTEMAPPINGS | cat.ProductAttributeMappings | Transaction Data | No | AttributeMappingId | 6 | 3 | 1 | 103164 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PRODUCT-PRODUCTIMAGES | cat.ProductImages | Transaction Data | No | ProductImageId | 7 | 1 | 2 | 96202 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PRODUCT-PRODUCTS | cat.Products | Master Data | Yes | ProductId | 26 | 3 | 4 | 43235 | OrganizationId Column (App/SP Filter) + SQL RLS (Fail-Open) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PRODUCT-PRODUCTUNITCONVERSIONS | cat.ProductUnitConversions | Transaction Data | No | ConversionId | 9 | 3 | 3 | 24 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PRODUCT-PRODUCTVARIANTATTRIBUTEMAPPINGS | cat.ProductVariantAttributeMappings | Transaction Data | No | ProductVariantAttributeMappingId | 6 | 3 | 1 | 27 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PRODUCT-PRODUCTVARIANTATTRIBUTEVALUES | cat.ProductVariantAttributeValues | Transaction Data | No | ProductVariantAttributeValueId | 10 | 3 | 1 | 27 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PRODUCT-PRODUCTVARIANTIMAGES | cat.ProductVariantImages | Transaction Data | No | ProductVariantImageId | 7 | 1 | 1 | 6 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PRODUCT-PRODUCTVARIANTPRICING | cat.ProductVariantPricing | Transaction Data | No | ProductVariantPricingId | 6 | 1 | 3 | 74294 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PRODUCT-PRODUCTVARIANTS | cat.ProductVariants | Master Data | No | ProductVariantId | 12 | 1 | 5 | 74294 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PRODUCT-UNITS | cat.Units | Reference Data | No | UnitId | 6 | 0 | 1 | 24 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PRODUCT-SYSDIAGRAMS | dbo.sysdiagrams | System Metadata (SSMS Pollution) | No | diagram_id | 5 | 0 | 2 | 1 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
