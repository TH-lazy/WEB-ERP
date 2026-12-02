# ProductService — 12. Entity Relationship Diagram (ERD)

> Sơ đồ dưới đây chỉ biểu diễn **Khóa ngoại vật lý (Physical Foreign Keys)** nội bộ của `Shop_CatalogDb`. Các tham chiếu logic xuyên service KHÔNG được vẽ thành FK vật lý (xem mục 21 tại [INTEGRATION.md](./INTEGRATION.md)).

```mermaid
erDiagram
    cat_Attributes {
        uniqueidentifier AttributeId PK
        varchar AttributeCode
        nvarchar AttributeName
        varchar AttributeType
        bit IsActive
    }
    cat_AttributeValues {
        uniqueidentifier AttributeValueId PK
        uniqueidentifier AttributeId FK
        nvarchar AttributeValue
        nvarchar ValueText
        int ValueNumber
        bit IsActive
    }
    cat_Brands {
        uniqueidentifier BrandId PK
        varchar BrandCode
        nvarchar BrandName
        bit IsActive
        datetime2 CreatedAt
        uniqueidentifier OrganizationId
    }
    cat_Categories {
        uniqueidentifier CategoryId PK
        varchar CategoryCode
        nvarchar CategoryName
        uniqueidentifier ParentCategoryId FK
        int DisplayOrder
        bit IsActive
        uniqueidentifier OrganizationId
    }
    cat_PriceSchedules {
        uniqueidentifier PriceScheduleId PK
        uniqueidentifier OrganizationId
        varchar IndustryCode
        varchar ItemCode
        nvarchar ItemName
        bit IsActive
    }
    cat_PricingFormulas {
        uniqueidentifier FormulaId PK
        uniqueidentifier OrganizationId
        varchar IndustryCode
        varchar FormulaCode
        nvarchar FormulaName
        bit IsActive
    }
    cat_ProductAttributeMappings {
        uniqueidentifier AttributeMappingId PK
        uniqueidentifier ProductId FK
        uniqueidentifier AttributeId FK
        uniqueidentifier AttributeValueId FK
        datetime2 CreatedAt
    }
    cat_ProductImages {
        uniqueidentifier ProductImageId PK
        uniqueidentifier ProductId FK
        varchar ImageUrl
        int DisplayOrder
        bit IsActive
    }
    cat_Products {
        uniqueidentifier ProductId PK
        varchar ProductCode
        nvarchar ProductName
        nvarchar ShortName
        uniqueidentifier CategoryId FK
        uniqueidentifier BrandId FK
        uniqueidentifier BaseUnitId FK
        bit IsActive
        uniqueidentifier OrganizationId
    }
    cat_ProductUnitConversions {
        uniqueidentifier ConversionId PK
        uniqueidentifier ProductId FK
        uniqueidentifier FromUnitId FK
        uniqueidentifier ToUnitId FK
        decimal MultiplyValue
        bit IsActive
    }
    cat_ProductVariantAttributeMappings {
        uniqueidentifier ProductVariantAttributeMappingId PK
        uniqueidentifier ProductVariantId FK
        uniqueidentifier AttributeId FK
        uniqueidentifier AttributeValueId FK
        datetime2 CreatedAt
    }
    cat_ProductVariantAttributeValues {
        uniqueidentifier ProductVariantAttributeValueId PK
        uniqueidentifier ProductVariantId FK
        uniqueidentifier AttributeId FK
        uniqueidentifier AttributeValueId FK
        nvarchar ValueText
    }
    cat_ProductVariantImages {
        uniqueidentifier ProductVariantImageId PK
        uniqueidentifier ProductVariantId FK
        varchar ImageUrl
        int DisplayOrder
        bit IsActive
    }
    cat_ProductVariantPricing {
        uniqueidentifier ProductVariantPricingId PK
        uniqueidentifier ProductVariantId FK
        decimal Price
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    cat_ProductVariants {
        uniqueidentifier ProductVariantId PK
        uniqueidentifier ProductId FK
        varchar VariantCode
        nvarchar VariantName
        varchar Barcode
        bit IsActive
    }
    cat_Units {
        uniqueidentifier UnitId PK
        varchar UnitCode
        nvarchar UnitName
        bit IsActive
        datetime2 CreatedAt
    }
    cat_Attributes ||--}| cat_AttributeValues : "AttributeId"
    cat_Categories ||--o{ cat_Categories : "ParentCategoryId"
    cat_Attributes ||--}| cat_ProductAttributeMappings : "AttributeId"
    cat_AttributeValues ||--}| cat_ProductAttributeMappings : "AttributeValueId"
    cat_Products ||--}| cat_ProductAttributeMappings : "ProductId"
    cat_Products ||--}| cat_ProductImages : "ProductId"
    cat_Units ||--o{ cat_Products : "BaseUnitId"
    cat_Brands ||--o{ cat_Products : "BrandId"
    cat_Categories ||--}| cat_Products : "CategoryId"
    cat_Units ||--}| cat_ProductUnitConversions : "FromUnitId"
    cat_Products ||--}| cat_ProductUnitConversions : "ProductId"
    cat_Units ||--}| cat_ProductUnitConversions : "ToUnitId"
    cat_Attributes ||--}| cat_ProductVariantAttributeMappings : "AttributeId"
    cat_AttributeValues ||--}| cat_ProductVariantAttributeMappings : "AttributeValueId"
    cat_ProductVariants ||--}| cat_ProductVariantAttributeMappings : "ProductVariantId"
    cat_Attributes ||--}| cat_ProductVariantAttributeValues : "AttributeId"
    cat_AttributeValues ||--}| cat_ProductVariantAttributeValues : "AttributeValueId"
    cat_ProductVariants ||--}| cat_ProductVariantAttributeValues : "ProductVariantId"
    cat_ProductVariants ||--}| cat_ProductVariantImages : "ProductVariantId"
    cat_ProductVariants ||--}| cat_ProductVariantPricing : "ProductVariantId"
    cat_Products ||--}| cat_ProductVariants : "ProductId"
```

## Danh sách Quan hệ Khóa ngoại Vật lý (21 quan hệ)

| Source Table | Source Columns | Target Table | Target Columns | Cardinality | Optional | Kind | Delete Behavior |
| --- | --- | --- | --- | --- | --- | --- | --- |
| cat.AttributeValues | AttributeId | cat.Attributes | AttributeId | 1..N : 1 | No | Physical FK | NO_ACTION |
| cat.Categories | ParentCategoryId | cat.Categories | CategoryId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
| cat.ProductAttributeMappings | AttributeId | cat.Attributes | AttributeId | 1..N : 1 | No | Physical FK | NO_ACTION |
| cat.ProductAttributeMappings | AttributeValueId | cat.AttributeValues | AttributeValueId | 1..N : 1 | No | Physical FK | NO_ACTION |
| cat.ProductAttributeMappings | ProductId | cat.Products | ProductId | 1..N : 1 | No | Physical FK | NO_ACTION |
| cat.ProductImages | ProductId | cat.Products | ProductId | 1..N : 1 | No | Physical FK | NO_ACTION |
| cat.Products | BaseUnitId | cat.Units | UnitId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
| cat.Products | BrandId | cat.Brands | BrandId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
| cat.Products | CategoryId | cat.Categories | CategoryId | 1..N : 1 | No | Physical FK | NO_ACTION |
| cat.ProductUnitConversions | FromUnitId | cat.Units | UnitId | 1..N : 1 | No | Physical FK | NO_ACTION |
| cat.ProductUnitConversions | ProductId | cat.Products | ProductId | 1..N : 1 | No | Physical FK | NO_ACTION |
| cat.ProductUnitConversions | ToUnitId | cat.Units | UnitId | 1..N : 1 | No | Physical FK | NO_ACTION |
| cat.ProductVariantAttributeMappings | AttributeId | cat.Attributes | AttributeId | 1..N : 1 | No | Physical FK | NO_ACTION |
| cat.ProductVariantAttributeMappings | AttributeValueId | cat.AttributeValues | AttributeValueId | 1..N : 1 | No | Physical FK | NO_ACTION |
| cat.ProductVariantAttributeMappings | ProductVariantId | cat.ProductVariants | ProductVariantId | 1..N : 1 | No | Physical FK | NO_ACTION |
| cat.ProductVariantAttributeValues | AttributeId | cat.Attributes | AttributeId | 1..N : 1 | No | Physical FK | NO_ACTION |
| cat.ProductVariantAttributeValues | AttributeValueId | cat.AttributeValues | AttributeValueId | 1..N : 1 | No | Physical FK | NO_ACTION |
| cat.ProductVariantAttributeValues | ProductVariantId | cat.ProductVariants | ProductVariantId | 1..N : 1 | No | Physical FK | NO_ACTION |
| cat.ProductVariantImages | ProductVariantId | cat.ProductVariants | ProductVariantId | 1..N : 1 | No | Physical FK | NO_ACTION |
| cat.ProductVariantPricing | ProductVariantId | cat.ProductVariants | ProductVariantId | 1..N : 1 | No | Physical FK | NO_ACTION |
| cat.ProductVariants | ProductId | cat.Products | ProductId | 1..N : 1 | No | Physical FK | NO_ACTION |
