# ProductService — 15. Index Specification (`Shop_CatalogDb`)

> Tổng số Index đã xác minh: **33** (`VERIFIED_RUNTIME`).
> *Lưu ý phân tích hiệu năng:* Không có thống kê workload production / execution plan tại môi trường local; mọi nhận định tối ưu được đánh dấu là `Static Analysis / Performance Risk Candidate`.

| Index Name | Table | Key Columns | Included Columns | Sort Order | Unique | Filter | Query Purpose | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| PK_Attribute | cat.Attributes | AttributeId | - | AttributeId ASC | YES | - | Primary Key Clustered/Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_ProductAttributeValue | cat.AttributeValues | AttributeValueId | - | AttributeValueId ASC | YES | - | Primary Key Clustered/Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_Brand | cat.Brands | BrandId | - | BrandId ASC | YES | - | Primary Key Clustered/Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_Category | cat.Categories | CategoryId | - | CategoryId ASC | YES | - | Primary Key Clustered/Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_cat_Categories_Org | cat.Categories | OrganizationId, IndustryCode, IsActive | - | OrganizationId ASC, IndustryCode ASC, IsActive ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| PK__PriceSch__527D66125C976527 | cat.PriceSchedules | PriceScheduleId | - | PriceScheduleId ASC | YES | - | Primary Key Clustered/Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_PriceSchedules_Org_Ind_Effective | cat.PriceSchedules | OrganizationId, IndustryCode, IsActive, EffectiveFromUtc | - | OrganizationId ASC, IndustryCode ASC, IsActive ASC, EffectiveFromUtc DESC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| PK__PricingF__227429A5D4A6C010 | cat.PricingFormulas | FormulaId | - | FormulaId ASC | YES | - | Primary Key Clustered/Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_PricingFormulas_Org_Code | cat.PricingFormulas | OrganizationId, FormulaCode | - | OrganizationId ASC, FormulaCode ASC | YES | - | Query Acceleration / FK & Filter Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_AttributeMapping | cat.ProductAttributeMappings | AttributeMappingId | - | AttributeMappingId ASC | YES | - | Primary Key Clustered/Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_ProductImage | cat.ProductImages | ProductImageId | - | ProductImageId ASC | YES | - | Primary Key Clustered/Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_cat_ProductImages_Product_Order | cat.ProductImages | ProductId, IsActive, DisplayOrder | ImageUrl | ProductId ASC, IsActive ASC, DisplayOrder ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_Product | cat.Products | ProductId | - | ProductId ASC | YES | - | Primary Key Clustered/Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_cat_Products_SearchNorm | cat.Products | IsActive, CategoryId, BrandId | ProductCode, ProductName, SKU, Barcode, SearchNormalized | IsActive ASC, CategoryId ASC, BrandId ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_cat_Products_Barcode | cat.Products | Barcode | - | Barcode ASC | NO | ([Barcode] IS NOT NULL) | Filtered Unique / Partial Index | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_cat_Products_Org_Ind | cat.Products | OrganizationId, IndustryCode, IsActive | - | OrganizationId ASC, IndustryCode ASC, IsActive ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_ProductUnitConversions | cat.ProductUnitConversions | ConversionId | - | ConversionId ASC | YES | - | Primary Key Clustered/Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| UX_ProductUnitConversions_Product_From_To | cat.ProductUnitConversions | ProductId, FromUnitId, ToUnitId | - | ProductId ASC, FromUnitId ASC, ToUnitId ASC | YES | - | Query Acceleration / FK & Filter Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_ProductUnitConversions_Product | cat.ProductUnitConversions | ProductId | - | ProductId ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_ProductVariantAttributeMapping | cat.ProductVariantAttributeMappings | ProductVariantAttributeMappingId | - | ProductVariantAttributeMappingId ASC | YES | - | Primary Key Clustered/Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_ProductVariantAttributeValue | cat.ProductVariantAttributeValues | ProductVariantAttributeValueId | - | ProductVariantAttributeValueId ASC | YES | - | Primary Key Clustered/Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_ProductVariantImage | cat.ProductVariantImages | ProductVariantImageId | - | ProductVariantImageId ASC | YES | - | Primary Key Clustered/Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_ProductVariantPricing | cat.ProductVariantPricing | ProductVariantPricingId | - | ProductVariantPricingId ASC | YES | - | Primary Key Clustered/Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_cat_VariantPricing_Latest | cat.ProductVariantPricing | ProductVariantId, CreatedAt | Price | ProductVariantId ASC, CreatedAt DESC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_cat_ProductVariantPricing_Var_Created | cat.ProductVariantPricing | ProductVariantId, CreatedAt | Price, OriginalPrice | ProductVariantId ASC, CreatedAt DESC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_ProductVariant | cat.ProductVariants | ProductVariantId | - | ProductVariantId ASC | YES | - | Primary Key Clustered/Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_cat_ProductVariants_Barcode | cat.ProductVariants | Barcode | - | Barcode ASC | NO | ([Barcode] IS NOT NULL) | Filtered Unique / Partial Index | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_cat_ProductVariants_SKU | cat.ProductVariants | SKU | - | SKU ASC | NO | ([SKU] IS NOT NULL) | Filtered Unique / Partial Index | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_cat_ProductVariants_Product | cat.ProductVariants | ProductId, IsActive | VariantCode, VariantName, SKU, Barcode | ProductId ASC, IsActive ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_cat_ProductVariants_Product_Active | cat.ProductVariants | ProductId, IsActive, VariantCode | - | ProductId ASC, IsActive ASC, VariantCode ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_Unit | cat.Units | UnitId | - | UnitId ASC | YES | - | Primary Key Clustered/Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| PK__sysdiagr__C2B05B61805A033C | dbo.sysdiagrams | diagram_id | - | diagram_id ASC | YES | - | Primary Key Clustered/Lookup | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
| UK_principal_name | dbo.sysdiagrams | principal_id, name | - | principal_id ASC, name ASC | YES | - | Unique Constraint Enforcement | Shop_CatalogDb.sys.indexes (VERIFIED_RUNTIME) |
