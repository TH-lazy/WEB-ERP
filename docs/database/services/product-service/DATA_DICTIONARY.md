# ProductService — 13. Data Dictionary Đầy đủ (`Shop_CatalogDb`)

> Bao phủ **100%** đối tượng phát hiện: **17 bảng** và **171 cột** (`VERIFIED_RUNTIME`).

## TBL-PRODUCT-ATTRIBUTES — `cat.Attributes`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_CatalogDb` / `cat` / `Attributes` |
| Entity Name / Owner Service | `Attribute` / `ProductService` |
| Business Description | Danh mục thuộc tính kỹ thuật sản phẩm. |
| Data Classification / Aggregate Root | Reference Data / **No** |
| Primary Key / FKs / Indexes | `AttributeId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAt, UpdatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `516` |
| DDL / Migration Source Paths | `SQL/Table/CatalogDb_01_Tables.sql:L198` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (7 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `AttributeId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng Attributes. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.Attributes.AttributeId, VERIFIED_RUNTIME) |
| 2 | `AttributeCode` | Dynamic / SP-mapped | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AttributeCode của thực thể Attributes. | NOT NULL | `ATT-001` | Shop_CatalogDb.sys.columns (cat.Attributes.AttributeCode, VERIFIED_RUNTIME) |
| 3 | `AttributeName` | Dynamic / SP-mapped | `string` | `NVARCHAR(100)` | 100 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AttributeName của thực thể Attributes. | NOT NULL | `Mẫu Attributes` | Shop_CatalogDb.sys.columns (cat.Attributes.AttributeName, VERIFIED_RUNTIME) |
| 4 | `AttributeType` | Dynamic / SP-mapped | `string` | `VARCHAR(20)` | 20 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AttributeType của thực thể Attributes. | NOT NULL | `sample_value` | Shop_CatalogDb.sys.columns (cat.Attributes.AttributeType, VERIFIED_RUNTIME) |
| 5 | `IsActive` | ProductFilterQuery.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_CatalogDb.sys.columns (cat.Attributes.IsActive, VERIFIED_RUNTIME) |
| 6 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(7)` | - | - | 7 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.Attributes.CreatedAt, VERIFIED_RUNTIME) |
| 7 | `UpdatedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(7)` | - | - | 7 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.Attributes.UpdatedAt, VERIFIED_RUNTIME) |

## TBL-PRODUCT-ATTRIBUTEVALUES — `cat.AttributeValues`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_CatalogDb` / `cat` / `AttributeValues` |
| Entity Name / Owner Service | `AttributeValue` / `ProductService` |
| Business Description | Giá trị chi tiết của từng thuộc tính. |
| Data Classification / Aggregate Root | Reference Data / **No** |
| Primary Key / FKs / Indexes | `AttributeValueId` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAt, UpdatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `6417` |
| DDL / Migration Source Paths | `SQL/Table/CatalogDb_01_Tables.sql:L218` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (10 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `AttributeValueId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng AttributeValues. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.AttributeValues.AttributeValueId, VERIFIED_RUNTIME) |
| 2 | `AttributeId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | cat.Attributes.AttributeId | - | - | - | NO | Khóa ngoại tham chiếu tới cat.Attributes.AttributeId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.AttributeValues.AttributeId, VERIFIED_RUNTIME) |
| 3 | `AttributeValue` | Dynamic / SP-mapped | `string` | `NVARCHAR(100)` | 100 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AttributeValue của thực thể AttributeValues. | NOT NULL | `sample_value` | Shop_CatalogDb.sys.columns (cat.AttributeValues.AttributeValue, VERIFIED_RUNTIME) |
| 4 | `ValueText` | Dynamic / SP-mapped | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ValueText của thực thể AttributeValues. | Optional | `sample_value` | Shop_CatalogDb.sys.columns (cat.AttributeValues.ValueText, VERIFIED_RUNTIME) |
| 5 | `ValueNumber` | Dynamic / SP-mapped | `int?` | `INT` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ValueNumber của thực thể AttributeValues. | Optional | `1` | Shop_CatalogDb.sys.columns (cat.AttributeValues.ValueNumber, VERIFIED_RUNTIME) |
| 6 | `ValueDecimal` | Dynamic / SP-mapped | `decimal?` | `DECIMAL(18,2)` | - | 18 | 2 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ValueDecimal của thực thể AttributeValues. | Optional | `150000.00` | Shop_CatalogDb.sys.columns (cat.AttributeValues.ValueDecimal, VERIFIED_RUNTIME) |
| 7 | `ValueBool` | Dynamic / SP-mapped | `bool?` | `BIT` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ValueBool của thực thể AttributeValues. | Optional | `0 (false)` | Shop_CatalogDb.sys.columns (cat.AttributeValues.ValueBool, VERIFIED_RUNTIME) |
| 8 | `IsActive` | ProductFilterQuery.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_CatalogDb.sys.columns (cat.AttributeValues.IsActive, VERIFIED_RUNTIME) |
| 9 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(7)` | - | - | 7 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.AttributeValues.CreatedAt, VERIFIED_RUNTIME) |
| 10 | `UpdatedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(7)` | - | - | 7 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.AttributeValues.UpdatedAt, VERIFIED_RUNTIME) |

## TBL-PRODUCT-BRANDS — `cat.Brands`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_CatalogDb` / `cat` / `Brands` |
| Entity Name / Owner Service | `Brand` / `ProductService` |
| Business Description | Danh mục thương hiệu sản phẩm theo tổ chức. |
| Data Classification / Aggregate Root | Master Data / **No** |
| Primary Key / FKs / Indexes | `BrandId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAt, UpdatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `2444` |
| DDL / Migration Source Paths | `SQL/Table/01_MultiOrg_Tenant_Upgrade.sql:L140`, `SQL/Table/CatalogDb_01_Tables.sql:L70` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (7 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `BrandId` | ProductFilterQuery.BrandId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng Brands. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.Brands.BrandId, VERIFIED_RUNTIME) |
| 2 | `BrandCode` | CreateBrandRequest.BrandCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ BrandCode của thực thể Brands. | NOT NULL | `BRA-001` | Shop_CatalogDb.sys.columns (cat.Brands.BrandCode, VERIFIED_RUNTIME) |
| 3 | `BrandName` | CreateBrandRequest.BrandName | `string` | `NVARCHAR(100)` | 100 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ BrandName của thực thể Brands. | NOT NULL | `Mẫu Brands` | Shop_CatalogDb.sys.columns (cat.Brands.BrandName, VERIFIED_RUNTIME) |
| 4 | `IsActive` | ProductFilterQuery.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_CatalogDb.sys.columns (cat.Brands.IsActive, VERIFIED_RUNTIME) |
| 5 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(7)` | - | - | 7 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.Brands.CreatedAt, VERIFIED_RUNTIME) |
| 6 | `UpdatedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(7)` | - | - | 7 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.Brands.UpdatedAt, VERIFIED_RUNTIME) |
| 7 | `OrganizationId` | ProductFilterQuery.OrganizationId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.Brands.OrganizationId, VERIFIED_RUNTIME) |

## TBL-PRODUCT-CATEGORIES — `cat.Categories`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_CatalogDb` / `cat` / `Categories` |
| Entity Name / Owner Service | `Categorie` / `ProductService` |
| Business Description | Cây danh mục sản phẩm theo cửa hàng & ngành hàng, chứa AttributeSchemaJson và DefaultVatRate. |
| Data Classification / Aggregate Root | Master Data / **Yes** |
| Primary Key / FKs / Indexes | `CategoryId` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAt, UpdatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `1608` |
| DDL / Migration Source Paths | `SQL/Table/01_MultiOrg_Tenant_Upgrade.sql:L132`, `SQL/Table/01_MultiOrg_Tenant_Upgrade.sql:L134`, `SQL/Table/13_V6_MasterData_Business_Enrichment.sql:L309`, `SQL/Table/13_V6_MasterData_Business_Enrichment.sql:L311`, `SQL/Table/13_V6_MasterData_Business_Enrichment.sql:L313` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (14 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `CategoryId` | ProductFilterQuery.CategoryId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng Categories. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.Categories.CategoryId, VERIFIED_RUNTIME) |
| 2 | `CategoryCode` | CategoryDto.CategoryCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CategoryCode của thực thể Categories. | NOT NULL | `CAT-001` | Shop_CatalogDb.sys.columns (cat.Categories.CategoryCode, VERIFIED_RUNTIME) |
| 3 | `CategoryName` | CategoryDto.CategoryName | `string` | `NVARCHAR(100)` | 100 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CategoryName của thực thể Categories. | NOT NULL | `Mẫu Categories` | Shop_CatalogDb.sys.columns (cat.Categories.CategoryName, VERIFIED_RUNTIME) |
| 4 | `ParentCategoryId` | CategoryDto.ParentCategoryId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | cat.Categories.CategoryId | - | - | - | NO | Khóa ngoại tham chiếu tới cat.Categories.CategoryId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.Categories.ParentCategoryId, VERIFIED_RUNTIME) |
| 5 | `DisplayOrder` | CategoryDto.DisplayOrder | `int` | `INT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DisplayOrder của thực thể Categories. | NOT NULL | `1` | Shop_CatalogDb.sys.columns (cat.Categories.DisplayOrder, VERIFIED_RUNTIME) |
| 6 | `IsActive` | ProductFilterQuery.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | IX | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_CatalogDb.sys.columns (cat.Categories.IsActive, VERIFIED_RUNTIME) |
| 7 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(7)` | - | - | 7 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.Categories.CreatedAt, VERIFIED_RUNTIME) |
| 8 | `UpdatedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(7)` | - | - | 7 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.Categories.UpdatedAt, VERIFIED_RUNTIME) |
| 9 | `OrganizationId` | ProductFilterQuery.OrganizationId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | IX | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.Categories.OrganizationId, VERIFIED_RUNTIME) |
| 10 | `IndustryCode` | ProductFilterQuery.IndustryCode | `string?` | `VARCHAR(30)` | 30 | - | - | YES | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ IndustryCode của thực thể Categories. | Optional | `CAT-001` | Shop_CatalogDb.sys.columns (cat.Categories.IndustryCode, VERIFIED_RUNTIME) |
| 11 | `AttributeSchemaJson` | CategoryDto.AttributeSchemaJson | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Dữ liệu bán cấu trúc định dạng JSON (AttributeSchemaJson). | Optional | `{"sample":true}` | Shop_CatalogDb.sys.columns (cat.Categories.AttributeSchemaJson, VERIFIED_RUNTIME) |
| 12 | `DefaultVatRate` | CategoryDto.DefaultVatRate | `decimal` | `DECIMAL(5,2)` | - | 5 | 2 | NO | ((10.00)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DefaultVatRate của thực thể Categories. | NOT NULL | `150000.00` | Shop_CatalogDb.sys.columns (cat.Categories.DefaultVatRate, VERIFIED_RUNTIME) |
| 13 | `ShowOnBackoffice` | CategoryDto.ShowOnBackoffice | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ShowOnBackoffice của thực thể Categories. | NOT NULL | `0 (false)` | Shop_CatalogDb.sys.columns (cat.Categories.ShowOnBackoffice, VERIFIED_RUNTIME) |
| 14 | `ShowOnStorefront` | CategoryDto.ShowOnStorefront | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ShowOnStorefront của thực thể Categories. | NOT NULL | `0 (false)` | Shop_CatalogDb.sys.columns (cat.Categories.ShowOnStorefront, VERIFIED_RUNTIME) |

## TBL-PRODUCT-PRICESCHEDULES — `cat.PriceSchedules`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_CatalogDb` / `cat` / `PriceSchedules` |
| Entity Name / Owner Service | `PriceSchedule` / `ProductService` |
| Business Description | Lịch biểu giá khuyến mãi / giá theo khung giờ và tổ chức. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `PriceScheduleId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedBy, CreatedAtUtc, UpdatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `11` |
| DDL / Migration Source Paths | `SQL/Table/11_V6_Category_And_Formula_Pricing.sql:L26` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (16 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `PriceScheduleId` | PriceScheduleDto.PriceScheduleId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng PriceSchedules. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.PriceSchedules.PriceScheduleId, VERIFIED_RUNTIME) |
| 2 | `OrganizationId` | ProductFilterQuery.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | IX | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.PriceSchedules.OrganizationId, VERIFIED_RUNTIME) |
| 3 | `IndustryCode` | ProductFilterQuery.IndustryCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ IndustryCode của thực thể PriceSchedules. | NOT NULL | `PRI-001` | Shop_CatalogDb.sys.columns (cat.PriceSchedules.IndustryCode, VERIFIED_RUNTIME) |
| 4 | `ItemCode` | PriceScheduleDto.ItemCode | `string` | `VARCHAR(60)` | 60 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ItemCode của thực thể PriceSchedules. | NOT NULL | `PRI-001` | Shop_CatalogDb.sys.columns (cat.PriceSchedules.ItemCode, VERIFIED_RUNTIME) |
| 5 | `ItemName` | PriceScheduleDto.ItemName | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ItemName của thực thể PriceSchedules. | NOT NULL | `Mẫu PriceSchedules` | Shop_CatalogDb.sys.columns (cat.PriceSchedules.ItemName, VERIFIED_RUNTIME) |
| 6 | `UnitCode` | PriceScheduleDto.UnitCode | `string` | `VARCHAR(30)` | 30 | - | - | NO | ('KG') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ UnitCode của thực thể PriceSchedules. | NOT NULL | `PRI-001` | Shop_CatalogDb.sys.columns (cat.PriceSchedules.UnitCode, VERIFIED_RUNTIME) |
| 7 | `BuyPrice` | PriceScheduleDto.BuyPrice | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ BuyPrice của thực thể PriceSchedules. | NOT NULL | `150000.00` | Shop_CatalogDb.sys.columns (cat.PriceSchedules.BuyPrice, VERIFIED_RUNTIME) |
| 8 | `SellPrice` | PriceScheduleDto.SellPrice | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SellPrice của thực thể PriceSchedules. | NOT NULL | `150000.00` | Shop_CatalogDb.sys.columns (cat.PriceSchedules.SellPrice, VERIFIED_RUNTIME) |
| 9 | `PricingMode` | PriceScheduleDto.PricingMode | `string` | `VARCHAR(30)` | 30 | - | - | NO | ('DAILY_MARKET') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PricingMode của thực thể PriceSchedules. | NOT NULL | `sample_value` | Shop_CatalogDb.sys.columns (cat.PriceSchedules.PricingMode, VERIFIED_RUNTIME) |
| 10 | `EffectiveFromUtc` | PriceScheduleDto.EffectiveFromUtc | `DateTime` | `DATETIME2(7)` | - | - | 7 | NO | (sysutcdatetime()) | - | - | - | IX | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ EffectiveFromUtc của thực thể PriceSchedules. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.PriceSchedules.EffectiveFromUtc, VERIFIED_RUNTIME) |
| 11 | `EffectiveToUtc` | PriceScheduleDto.EffectiveToUtc | `DateTime?` | `DATETIME2(7)` | - | - | 7 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ EffectiveToUtc của thực thể PriceSchedules. | Optional | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.PriceSchedules.EffectiveToUtc, VERIFIED_RUNTIME) |
| 12 | `Note` | PriceScheduleDto.Note | `string?` | `NVARCHAR(300)` | 300 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Note của thực thể PriceSchedules. | Optional | `sample_value` | Shop_CatalogDb.sys.columns (cat.PriceSchedules.Note, VERIFIED_RUNTIME) |
| 13 | `IsActive` | ProductFilterQuery.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | IX | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_CatalogDb.sys.columns (cat.PriceSchedules.IsActive, VERIFIED_RUNTIME) |
| 14 | `CreatedBy` | PriceScheduleDto.CreatedBy | `string?` | `NVARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_CatalogDb.sys.columns (cat.PriceSchedules.CreatedBy, VERIFIED_RUNTIME) |
| 15 | `CreatedAtUtc` | PriceScheduleDto.CreatedAtUtc | `DateTime` | `DATETIME2(7)` | - | - | 7 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.PriceSchedules.CreatedAtUtc, VERIFIED_RUNTIME) |
| 16 | `UpdatedAtUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(7)` | - | - | 7 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.PriceSchedules.UpdatedAtUtc, VERIFIED_RUNTIME) |

## TBL-PRODUCT-PRICINGFORMULAS — `cat.PricingFormulas`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_CatalogDb` / `cat` / `PricingFormulas` |
| Entity Name / Owner Service | `PricingFormula` / `ProductService` |
| Business Description | Công thức định giá động (FormulaPricingEngine — VD ngành trang sức vàng bạc tính theo trọng lượng x giá vàng + tiền công). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `FormulaId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAtUtc, UpdatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `4` |
| DDL / Migration Source Paths | `SQL/Table/11_V6_Category_And_Formula_Pricing.sql:L52` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (17 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `FormulaId` | PricingFormulaDto.FormulaId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng PricingFormulas. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.PricingFormulas.FormulaId, VERIFIED_RUNTIME) |
| 2 | `OrganizationId` | ProductFilterQuery.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | IX | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.PricingFormulas.OrganizationId, VERIFIED_RUNTIME) |
| 3 | `IndustryCode` | ProductFilterQuery.IndustryCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IndustryCode của thực thể PricingFormulas. | NOT NULL | `PRI-001` | Shop_CatalogDb.sys.columns (cat.PricingFormulas.IndustryCode, VERIFIED_RUNTIME) |
| 4 | `FormulaCode` | PricingFormulaDto.FormulaCode | `string` | `VARCHAR(60)` | 60 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ FormulaCode của thực thể PricingFormulas. | NOT NULL | `PRI-001` | Shop_CatalogDb.sys.columns (cat.PricingFormulas.FormulaCode, VERIFIED_RUNTIME) |
| 5 | `FormulaName` | PricingFormulaDto.FormulaName | `string` | `NVARCHAR(160)` | 160 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ FormulaName của thực thể PricingFormulas. | NOT NULL | `Mẫu PricingFormulas` | Shop_CatalogDb.sys.columns (cat.PricingFormulas.FormulaName, VERIFIED_RUNTIME) |
| 6 | `FormulaType` | PricingFormulaDto.FormulaType | `string` | `VARCHAR(40)` | 40 | - | - | NO | ('JEWELRY_GOLD_CRAFT') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ FormulaType của thực thể PricingFormulas. | NOT NULL | `sample_value` | Shop_CatalogDb.sys.columns (cat.PricingFormulas.FormulaType, VERIFIED_RUNTIME) |
| 7 | `ExpressionText` | PricingFormulaDto.ExpressionText | `string` | `NVARCHAR(350)` | 350 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ExpressionText của thực thể PricingFormulas. | NOT NULL | `sample_value` | Shop_CatalogDb.sys.columns (cat.PricingFormulas.ExpressionText, VERIFIED_RUNTIME) |
| 8 | `DefaultUnitCode` | PricingFormulaDto.DefaultUnitCode | `string` | `VARCHAR(30)` | 30 | - | - | NO | ('CHI') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DefaultUnitCode của thực thể PricingFormulas. | NOT NULL | `PRI-001` | Shop_CatalogDb.sys.columns (cat.PricingFormulas.DefaultUnitCode, VERIFIED_RUNTIME) |
| 9 | `DefaultLaborFee` | PricingFormulaDto.DefaultLaborFee | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DefaultLaborFee của thực thể PricingFormulas. | NOT NULL | `150000.00` | Shop_CatalogDb.sys.columns (cat.PricingFormulas.DefaultLaborFee, VERIFIED_RUNTIME) |
| 10 | `DefaultStoneFee` | PricingFormulaDto.DefaultStoneFee | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DefaultStoneFee của thực thể PricingFormulas. | NOT NULL | `150000.00` | Shop_CatalogDb.sys.columns (cat.PricingFormulas.DefaultStoneFee, VERIFIED_RUNTIME) |
| 11 | `DefaultCraftFee` | PricingFormulaDto.DefaultCraftFee | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DefaultCraftFee của thực thể PricingFormulas. | NOT NULL | `150000.00` | Shop_CatalogDb.sys.columns (cat.PricingFormulas.DefaultCraftFee, VERIFIED_RUNTIME) |
| 12 | `DefaultPrepFee` | PricingFormulaDto.DefaultPrepFee | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DefaultPrepFee của thực thể PricingFormulas. | NOT NULL | `150000.00` | Shop_CatalogDb.sys.columns (cat.PricingFormulas.DefaultPrepFee, VERIFIED_RUNTIME) |
| 13 | `DefaultWastagePct` | PricingFormulaDto.DefaultWastagePct | `decimal` | `DECIMAL(6,3)` | - | 6 | 3 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DefaultWastagePct của thực thể PricingFormulas. | NOT NULL | `10.000` | Shop_CatalogDb.sys.columns (cat.PricingFormulas.DefaultWastagePct, VERIFIED_RUNTIME) |
| 14 | `DefaultTaxRate` | PricingFormulaDto.DefaultTaxRate | `decimal` | `DECIMAL(6,3)` | - | 6 | 3 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DefaultTaxRate của thực thể PricingFormulas. | NOT NULL | `10.000` | Shop_CatalogDb.sys.columns (cat.PricingFormulas.DefaultTaxRate, VERIFIED_RUNTIME) |
| 15 | `IsActive` | ProductFilterQuery.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_CatalogDb.sys.columns (cat.PricingFormulas.IsActive, VERIFIED_RUNTIME) |
| 16 | `CreatedAtUtc` | PriceScheduleDto.CreatedAtUtc | `DateTime` | `DATETIME2(7)` | - | - | 7 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.PricingFormulas.CreatedAtUtc, VERIFIED_RUNTIME) |
| 17 | `UpdatedAtUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(7)` | - | - | 7 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.PricingFormulas.UpdatedAtUtc, VERIFIED_RUNTIME) |

## TBL-PRODUCT-PRODUCTATTRIBUTEMAPPINGS — `cat.ProductAttributeMappings`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_CatalogDb` / `cat` / `ProductAttributeMappings` |
| Entity Name / Owner Service | `ProductAttributeMapping` / `ProductService` |
| Business Description | Ánh xạ giá trị thuộc tính cho sản phẩm (bảng lớn nhất Catalog: ~103,164 dòng). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `AttributeMappingId` · FKs: 3 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAt, UpdatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `103164` |
| DDL / Migration Source Paths | `SQL/Table/CatalogDb_01_Tables.sql:L244` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (6 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `AttributeMappingId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng ProductAttributeMappings. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.ProductAttributeMappings.AttributeMappingId, VERIFIED_RUNTIME) |
| 2 | `ProductId` | UnitConversionEdge.ProductId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | cat.Products.ProductId | - | - | - | NO | Khóa ngoại tham chiếu tới cat.Products.ProductId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.ProductAttributeMappings.ProductId, VERIFIED_RUNTIME) |
| 3 | `AttributeId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | cat.Attributes.AttributeId | - | - | - | NO | Khóa ngoại tham chiếu tới cat.Attributes.AttributeId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.ProductAttributeMappings.AttributeId, VERIFIED_RUNTIME) |
| 4 | `AttributeValueId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | cat.AttributeValues.AttributeValueId | - | - | - | NO | Khóa ngoại tham chiếu tới cat.AttributeValues.AttributeValueId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.ProductAttributeMappings.AttributeValueId, VERIFIED_RUNTIME) |
| 5 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(7)` | - | - | 7 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.ProductAttributeMappings.CreatedAt, VERIFIED_RUNTIME) |
| 6 | `UpdatedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(7)` | - | - | 7 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.ProductAttributeMappings.UpdatedAt, VERIFIED_RUNTIME) |

## TBL-PRODUCT-PRODUCTIMAGES — `cat.ProductImages`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_CatalogDb` / `cat` / `ProductImages` |
| Entity Name / Owner Service | `ProductImage` / `ProductService` |
| Business Description | Danh sách URL hình ảnh sản phẩm (~96,202 dòng). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `ProductImageId` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAt, UpdatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `96202` |
| DDL / Migration Source Paths | `SQL/Table/CatalogDb_01_Tables.sql:L156` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (7 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `ProductImageId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng ProductImages. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.ProductImages.ProductImageId, VERIFIED_RUNTIME) |
| 2 | `ProductId` | UnitConversionEdge.ProductId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | cat.Products.ProductId | - | IX | - | NO | Khóa ngoại tham chiếu tới cat.Products.ProductId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.ProductImages.ProductId, VERIFIED_RUNTIME) |
| 3 | `ImageUrl` | Dynamic / SP-mapped | `string` | `VARCHAR(500)` | 500 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ImageUrl của thực thể ProductImages. | NOT NULL | `sample_value` | Shop_CatalogDb.sys.columns (cat.ProductImages.ImageUrl, VERIFIED_RUNTIME) |
| 4 | `DisplayOrder` | CategoryDto.DisplayOrder | `int` | `INT` | - | - | - | NO | ((0)) | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ DisplayOrder của thực thể ProductImages. | NOT NULL | `1` | Shop_CatalogDb.sys.columns (cat.ProductImages.DisplayOrder, VERIFIED_RUNTIME) |
| 5 | `IsActive` | ProductFilterQuery.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | IX | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_CatalogDb.sys.columns (cat.ProductImages.IsActive, VERIFIED_RUNTIME) |
| 6 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(7)` | - | - | 7 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.ProductImages.CreatedAt, VERIFIED_RUNTIME) |
| 7 | `UpdatedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(7)` | - | - | 7 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.ProductImages.UpdatedAt, VERIFIED_RUNTIME) |

## TBL-PRODUCT-PRODUCTS — `cat.Products`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_CatalogDb` / `cat` / `Products` |
| Entity Name / Owner Service | `Product` / `ProductService` |
| Business Description | Bảng gốc sản phẩm (Aggregate Root) đa ngành hàng, hỗ trợ SKU, Barcode, theo dõi tồn kho (STANDARD/SERIAL_IMEI/LOT_EXPIRY/WEIGHT_FORMULA), bảo hành và thông số kỹ thuật JSON. Là bảng duy nhất đang bật SQL Server RLS. |
| Data Classification / Aggregate Root | Master Data / **Yes** |
| Primary Key / FKs / Indexes | `ProductId` · FKs: 3 · UQs: 0 · CHECKs: 0 · Indexes: 4 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) + SQL RLS (Fail-Open) · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAt, UpdatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `43235` |
| DDL / Migration Source Paths | `SQL/Indexing/index.sql:L53`, `SQL/Table/01_MultiOrg_Tenant_Upgrade.sql:L136`, `SQL/Table/01_MultiOrg_Tenant_Upgrade.sql:L138`, `SQL/Table/13_V6_MasterData_Business_Enrichment.sql:L319`, `SQL/Table/13_V6_MasterData_Business_Enrichment.sql:L321` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · RLS Predicate sec.fn_TenantAccessPredicate đang Fail-Open khi SESSION_CONTEXT IS NULL. |

### Chi tiết Toàn bộ Cột (26 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `ProductId` | UnitConversionEdge.ProductId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng Products. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.Products.ProductId, VERIFIED_RUNTIME) |
| 2 | `ProductCode` | CreateProductRequest.ProductCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ProductCode của thực thể Products. | NOT NULL | `PRO-001` | Shop_CatalogDb.sys.columns (cat.Products.ProductCode, VERIFIED_RUNTIME) |
| 3 | `ProductName` | CreateProductRequest.ProductName | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ProductName của thực thể Products. | NOT NULL | `Mẫu Products` | Shop_CatalogDb.sys.columns (cat.Products.ProductName, VERIFIED_RUNTIME) |
| 4 | `ShortName` | CreateProductRequest.ShortName | `string?` | `NVARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ShortName của thực thể Products. | Optional | `Mẫu Products` | Shop_CatalogDb.sys.columns (cat.Products.ShortName, VERIFIED_RUNTIME) |
| 5 | `CategoryId` | ProductFilterQuery.CategoryId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | cat.Categories.CategoryId | - | IX | - | NO | Khóa ngoại tham chiếu tới cat.Categories.CategoryId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.Products.CategoryId, VERIFIED_RUNTIME) |
| 6 | `BrandId` | ProductFilterQuery.BrandId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | cat.Brands.BrandId | - | IX | - | NO | Khóa ngoại tham chiếu tới cat.Brands.BrandId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.Products.BrandId, VERIFIED_RUNTIME) |
| 7 | `BaseUnitId` | CreateProductRequest.BaseUnitId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | cat.Units.UnitId | - | - | - | NO | Khóa ngoại tham chiếu tới cat.Units.UnitId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.Products.BaseUnitId, VERIFIED_RUNTIME) |
| 8 | `ProductType` | CreateProductRequest.ProductType | `string` | `VARCHAR(20)` | 20 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ProductType của thực thể Products. | NOT NULL | `sample_value` | Shop_CatalogDb.sys.columns (cat.Products.ProductType, VERIFIED_RUNTIME) |
| 9 | `Barcode` | CreateProductRequest.Barcode | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ Barcode của thực thể Products. | Optional | `PRO-001` | Shop_CatalogDb.sys.columns (cat.Products.Barcode, VERIFIED_RUNTIME) |
| 10 | `SKU` | CreateProductRequest.Sku | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SKU của thực thể Products. | Optional | `sample_value` | Shop_CatalogDb.sys.columns (cat.Products.SKU, VERIFIED_RUNTIME) |
| 11 | `Description` | CreateProductRequest.Description | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Description của thực thể Products. | Optional | `127.0.0.1` | Shop_CatalogDb.sys.columns (cat.Products.Description, VERIFIED_RUNTIME) |
| 12 | `IsActive` | ProductFilterQuery.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | IX | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_CatalogDb.sys.columns (cat.Products.IsActive, VERIFIED_RUNTIME) |
| 13 | `IsSellable` | ProductFilterQuery.IsSellable | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsSellable của thực thể Products. | NOT NULL | `1 (true)` | Shop_CatalogDb.sys.columns (cat.Products.IsSellable, VERIFIED_RUNTIME) |
| 14 | `IsPurchasable` | CreateProductRequest.IsPurchasable | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsPurchasable của thực thể Products. | NOT NULL | `0 (false)` | Shop_CatalogDb.sys.columns (cat.Products.IsPurchasable, VERIFIED_RUNTIME) |
| 15 | `HasVariant` | CreateProductRequest.HasVariant | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ HasVariant của thực thể Products. | NOT NULL | `0 (false)` | Shop_CatalogDb.sys.columns (cat.Products.HasVariant, VERIFIED_RUNTIME) |
| 16 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(7)` | - | - | 7 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.Products.CreatedAt, VERIFIED_RUNTIME) |
| 17 | `UpdatedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(7)` | - | - | 7 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.Products.UpdatedAt, VERIFIED_RUNTIME) |
| 18 | `SearchNormalized` | Dynamic / SP-mapped | `string?` | `NVARCHAR(400)` | 400 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SearchNormalized của thực thể Products. | Optional | `sample_value` | Shop_CatalogDb.sys.columns (cat.Products.SearchNormalized, VERIFIED_RUNTIME) |
| 19 | `OrganizationId` | ProductFilterQuery.OrganizationId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | IX | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.Products.OrganizationId, VERIFIED_RUNTIME) |
| 20 | `IndustryCode` | ProductFilterQuery.IndustryCode | `string?` | `VARCHAR(30)` | 30 | - | - | YES | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ IndustryCode của thực thể Products. | Optional | `PRO-001` | Shop_CatalogDb.sys.columns (cat.Products.IndustryCode, VERIFIED_RUNTIME) |
| 21 | `InventoryTrackingType` | ProductFilterQuery.InventoryTrackingType | `string` | `VARCHAR(30)` | 30 | - | - | NO | ('STANDARD') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ InventoryTrackingType của thực thể Products. | NOT NULL | `sample_value` | Shop_CatalogDb.sys.columns (cat.Products.InventoryTrackingType, VERIFIED_RUNTIME) |
| 22 | `ManufacturerPartNo` | CreateProductRequest.ManufacturerPartNo | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ManufacturerPartNo của thực thể Products. | Optional | `sample_value` | Shop_CatalogDb.sys.columns (cat.Products.ManufacturerPartNo, VERIFIED_RUNTIME) |
| 23 | `WarrantyMonths` | CreateProductRequest.WarrantyMonths | `int` | `INT` | - | - | - | NO | ((12)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ WarrantyMonths của thực thể Products. | NOT NULL | `1` | Shop_CatalogDb.sys.columns (cat.Products.WarrantyMonths, VERIFIED_RUNTIME) |
| 24 | `WarrantyType` | CreateProductRequest.WarrantyType | `string` | `VARCHAR(30)` | 30 | - | - | NO | ('MANUFACTURER') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ WarrantyType của thực thể Products. | NOT NULL | `sample_value` | Shop_CatalogDb.sys.columns (cat.Products.WarrantyType, VERIFIED_RUNTIME) |
| 25 | `ReorderPoint` | CreateProductRequest.ReorderPoint | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | ((5)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ReorderPoint của thực thể Products. | NOT NULL | `10.000` | Shop_CatalogDb.sys.columns (cat.Products.ReorderPoint, VERIFIED_RUNTIME) |
| 26 | `SpecificationsJson` | CreateProductRequest.SpecificationsJson | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Dữ liệu bán cấu trúc định dạng JSON (SpecificationsJson). | Optional | `{"sample":true}` | Shop_CatalogDb.sys.columns (cat.Products.SpecificationsJson, VERIFIED_RUNTIME) |

## TBL-PRODUCT-PRODUCTUNITCONVERSIONS — `cat.ProductUnitConversions`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_CatalogDb` / `cat` / `ProductUnitConversions` |
| Entity Name / Owner Service | `ProductUnitConversion` / `ProductService` |
| Business Description | Đồ thị cạnh quy đổi đơn vị tính theo sản phẩm (phục vụ thuật toán BFS 2 chiều tại ProductCatalogService). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `ConversionId` · FKs: 3 · UQs: 0 · CHECKs: 2 · Indexes: 3 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAt, UpdatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `24` |
| DDL / Migration Source Paths | `SQL/Table/CatalogDb_01_Tables.sql:L341`, `SQL/Table/Dữ liệu mẫu/CatalogDb_01_Tables_Data.sql:L16` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (9 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `ConversionId` | UnitConversionEdge.ConversionId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng ProductUnitConversions. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.ProductUnitConversions.ConversionId, VERIFIED_RUNTIME) |
| 2 | `ProductId` | UnitConversionEdge.ProductId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | cat.Products.ProductId | - | IX | - | NO | Khóa ngoại tham chiếu tới cat.Products.ProductId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.ProductUnitConversions.ProductId, VERIFIED_RUNTIME) |
| 3 | `FromUnitId` | UpsertUnitConversionRequest.FromUnitId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | cat.Units.UnitId | - | IX | - | NO | Khóa ngoại tham chiếu tới cat.Units.UnitId. | NOT NULL; CHECK ([FromUnitId]<>[ToUnitId]) | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.ProductUnitConversions.FromUnitId, VERIFIED_RUNTIME) |
| 4 | `ToUnitId` | UpsertUnitConversionRequest.ToUnitId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | cat.Units.UnitId | - | IX | - | NO | Khóa ngoại tham chiếu tới cat.Units.UnitId. | NOT NULL; CHECK ([FromUnitId]<>[ToUnitId]) | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.ProductUnitConversions.ToUnitId, VERIFIED_RUNTIME) |
| 5 | `MultiplyValue` | UpsertUnitConversionRequest.MultiplyValue | `decimal` | `DECIMAL(18,6)` | - | 18 | 6 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ MultiplyValue của thực thể ProductUnitConversions. | NOT NULL; CHECK ([MultiplyValue]>(0)) | `10.000` | Shop_CatalogDb.sys.columns (cat.ProductUnitConversions.MultiplyValue, VERIFIED_RUNTIME) |
| 6 | `IsActive` | ProductFilterQuery.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_CatalogDb.sys.columns (cat.ProductUnitConversions.IsActive, VERIFIED_RUNTIME) |
| 7 | `Notes` | UpsertUnitConversionRequest.Notes | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Notes của thực thể ProductUnitConversions. | Optional | `sample_value` | Shop_CatalogDb.sys.columns (cat.ProductUnitConversions.Notes, VERIFIED_RUNTIME) |
| 8 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(7)` | - | - | 7 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.ProductUnitConversions.CreatedAt, VERIFIED_RUNTIME) |
| 9 | `UpdatedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(7)` | - | - | 7 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.ProductUnitConversions.UpdatedAt, VERIFIED_RUNTIME) |

## TBL-PRODUCT-PRODUCTVARIANTATTRIBUTEMAPPINGS — `cat.ProductVariantAttributeMappings`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_CatalogDb` / `cat` / `ProductVariantAttributeMappings` |
| Entity Name / Owner Service | `ProductVariantAttributeMapping` / `ProductService` |
| Business Description | Ánh xạ thuộc tính cho biến thể. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `ProductVariantAttributeMappingId` · FKs: 3 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAt, UpdatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `27` |
| DDL / Migration Source Paths | `SQL/Table/CatalogDb_01_Tables.sql:L268` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (6 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `ProductVariantAttributeMappingId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng ProductVariantAttributeMappings. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.ProductVariantAttributeMappings.ProductVariantAttributeMappingId, VERIFIED_RUNTIME) |
| 2 | `ProductVariantId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | cat.ProductVariants.ProductVariantId | - | - | - | NO | Khóa ngoại tham chiếu tới cat.ProductVariants.ProductVariantId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.ProductVariantAttributeMappings.ProductVariantId, VERIFIED_RUNTIME) |
| 3 | `AttributeId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | cat.Attributes.AttributeId | - | - | - | NO | Khóa ngoại tham chiếu tới cat.Attributes.AttributeId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.ProductVariantAttributeMappings.AttributeId, VERIFIED_RUNTIME) |
| 4 | `AttributeValueId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | cat.AttributeValues.AttributeValueId | - | - | - | NO | Khóa ngoại tham chiếu tới cat.AttributeValues.AttributeValueId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.ProductVariantAttributeMappings.AttributeValueId, VERIFIED_RUNTIME) |
| 5 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(7)` | - | - | 7 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.ProductVariantAttributeMappings.CreatedAt, VERIFIED_RUNTIME) |
| 6 | `UpdatedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(7)` | - | - | 7 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.ProductVariantAttributeMappings.UpdatedAt, VERIFIED_RUNTIME) |

## TBL-PRODUCT-PRODUCTVARIANTATTRIBUTEVALUES — `cat.ProductVariantAttributeValues`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_CatalogDb` / `cat` / `ProductVariantAttributeValues` |
| Entity Name / Owner Service | `ProductVariantAttributeValue` / `ProductService` |
| Business Description | Giá trị thuộc tính cho biến thể. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `ProductVariantAttributeValueId` · FKs: 3 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAt, UpdatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `27` |
| DDL / Migration Source Paths | `SQL/Table/CatalogDb_01_Tables.sql:L312` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (10 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `ProductVariantAttributeValueId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng ProductVariantAttributeValues. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.ProductVariantAttributeValues.ProductVariantAttributeValueId, VERIFIED_RUNTIME) |
| 2 | `ProductVariantId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | cat.ProductVariants.ProductVariantId | - | - | - | NO | Khóa ngoại tham chiếu tới cat.ProductVariants.ProductVariantId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.ProductVariantAttributeValues.ProductVariantId, VERIFIED_RUNTIME) |
| 3 | `AttributeId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | cat.Attributes.AttributeId | - | - | - | NO | Khóa ngoại tham chiếu tới cat.Attributes.AttributeId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.ProductVariantAttributeValues.AttributeId, VERIFIED_RUNTIME) |
| 4 | `AttributeValueId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | cat.AttributeValues.AttributeValueId | - | - | - | NO | Khóa ngoại tham chiếu tới cat.AttributeValues.AttributeValueId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.ProductVariantAttributeValues.AttributeValueId, VERIFIED_RUNTIME) |
| 5 | `ValueText` | Dynamic / SP-mapped | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ValueText của thực thể ProductVariantAttributeValues. | Optional | `sample_value` | Shop_CatalogDb.sys.columns (cat.ProductVariantAttributeValues.ValueText, VERIFIED_RUNTIME) |
| 6 | `ValueNumber` | Dynamic / SP-mapped | `int?` | `INT` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ValueNumber của thực thể ProductVariantAttributeValues. | Optional | `1` | Shop_CatalogDb.sys.columns (cat.ProductVariantAttributeValues.ValueNumber, VERIFIED_RUNTIME) |
| 7 | `ValueDecimal` | Dynamic / SP-mapped | `decimal?` | `DECIMAL(18,2)` | - | 18 | 2 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ValueDecimal của thực thể ProductVariantAttributeValues. | Optional | `150000.00` | Shop_CatalogDb.sys.columns (cat.ProductVariantAttributeValues.ValueDecimal, VERIFIED_RUNTIME) |
| 8 | `ValueBool` | Dynamic / SP-mapped | `bool?` | `BIT` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ValueBool của thực thể ProductVariantAttributeValues. | Optional | `0 (false)` | Shop_CatalogDb.sys.columns (cat.ProductVariantAttributeValues.ValueBool, VERIFIED_RUNTIME) |
| 9 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(7)` | - | - | 7 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.ProductVariantAttributeValues.CreatedAt, VERIFIED_RUNTIME) |
| 10 | `UpdatedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(7)` | - | - | 7 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.ProductVariantAttributeValues.UpdatedAt, VERIFIED_RUNTIME) |

## TBL-PRODUCT-PRODUCTVARIANTIMAGES — `cat.ProductVariantImages`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_CatalogDb` / `cat` / `ProductVariantImages` |
| Entity Name / Owner Service | `ProductVariantImage` / `ProductService` |
| Business Description | Hình ảnh riêng theo từng biến thể sản phẩm. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `ProductVariantImageId` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAt, UpdatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `6` |
| DDL / Migration Source Paths | `SQL/Table/CatalogDb_01_Tables.sql:L177` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (7 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `ProductVariantImageId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng ProductVariantImages. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.ProductVariantImages.ProductVariantImageId, VERIFIED_RUNTIME) |
| 2 | `ProductVariantId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | cat.ProductVariants.ProductVariantId | - | - | - | NO | Khóa ngoại tham chiếu tới cat.ProductVariants.ProductVariantId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.ProductVariantImages.ProductVariantId, VERIFIED_RUNTIME) |
| 3 | `ImageUrl` | Dynamic / SP-mapped | `string` | `VARCHAR(500)` | 500 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ImageUrl của thực thể ProductVariantImages. | NOT NULL | `sample_value` | Shop_CatalogDb.sys.columns (cat.ProductVariantImages.ImageUrl, VERIFIED_RUNTIME) |
| 4 | `DisplayOrder` | CategoryDto.DisplayOrder | `int` | `INT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DisplayOrder của thực thể ProductVariantImages. | NOT NULL | `1` | Shop_CatalogDb.sys.columns (cat.ProductVariantImages.DisplayOrder, VERIFIED_RUNTIME) |
| 5 | `IsActive` | ProductFilterQuery.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_CatalogDb.sys.columns (cat.ProductVariantImages.IsActive, VERIFIED_RUNTIME) |
| 6 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(7)` | - | - | 7 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.ProductVariantImages.CreatedAt, VERIFIED_RUNTIME) |
| 7 | `UpdatedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(7)` | - | - | 7 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.ProductVariantImages.UpdatedAt, VERIFIED_RUNTIME) |

## TBL-PRODUCT-PRODUCTVARIANTPRICING — `cat.ProductVariantPricing`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_CatalogDb` / `cat` / `ProductVariantPricing` |
| Entity Name / Owner Service | `ProductVariantPricing` / `ProductService` |
| Business Description | Lịch sử và giá bán hiện hành của từng biến thể sản phẩm. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `ProductVariantPricingId` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 3 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAt, UpdatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `74294` |
| DDL / Migration Source Paths | `SQL/Func/03_Master.sql:L20`, `SQL/Table/CatalogDb_01_Tables.sql:L291`, `SQL/Table/Dữ liệu mẫu/02_Scraped_Catalog_Seed.sql:L17` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (6 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `ProductVariantPricingId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng ProductVariantPricing. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.ProductVariantPricing.ProductVariantPricingId, VERIFIED_RUNTIME) |
| 2 | `ProductVariantId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | cat.ProductVariants.ProductVariantId | - | IX | - | NO | Khóa ngoại tham chiếu tới cat.ProductVariants.ProductVariantId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.ProductVariantPricing.ProductVariantId, VERIFIED_RUNTIME) |
| 3 | `Price` | CreateVariantRequest.Price | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Price của thực thể ProductVariantPricing. | NOT NULL | `150000.00` | Shop_CatalogDb.sys.columns (cat.ProductVariantPricing.Price, VERIFIED_RUNTIME) |
| 4 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(7)` | - | - | 7 | NO | (getdate()) | - | - | - | IX | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.ProductVariantPricing.CreatedAt, VERIFIED_RUNTIME) |
| 5 | `UpdatedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(7)` | - | - | 7 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.ProductVariantPricing.UpdatedAt, VERIFIED_RUNTIME) |
| 6 | `OriginalPrice` | Dynamic / SP-mapped | `decimal?` | `DECIMAL(18,2)` | - | 18 | 2 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ OriginalPrice của thực thể ProductVariantPricing. | Optional | `150000.00` | Shop_CatalogDb.sys.columns (cat.ProductVariantPricing.OriginalPrice, VERIFIED_RUNTIME) |

## TBL-PRODUCT-PRODUCTVARIANTS — `cat.ProductVariants`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_CatalogDb` / `cat` / `ProductVariants` |
| Entity Name / Owner Service | `ProductVariant` / `ProductService` |
| Business Description | Các biến thể sản phẩm (size, màu sắc, cấu hình) sở hữu SKU/Barcode riêng để bán hàng và quản lý tồn kho. |
| Data Classification / Aggregate Root | Master Data / **No** |
| Primary Key / FKs / Indexes | `ProductVariantId` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 5 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAt, UpdatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `74294` |
| DDL / Migration Source Paths | `SQL/Table/CatalogDb_01_Tables.sql:L128` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (12 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `ProductVariantId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng ProductVariants. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.ProductVariants.ProductVariantId, VERIFIED_RUNTIME) |
| 2 | `ProductId` | UnitConversionEdge.ProductId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | cat.Products.ProductId | - | IX | - | NO | Khóa ngoại tham chiếu tới cat.Products.ProductId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.ProductVariants.ProductId, VERIFIED_RUNTIME) |
| 3 | `VariantCode` | CreateVariantRequest.VariantCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ VariantCode của thực thể ProductVariants. | NOT NULL | `PRO-001` | Shop_CatalogDb.sys.columns (cat.ProductVariants.VariantCode, VERIFIED_RUNTIME) |
| 4 | `VariantName` | CreateVariantRequest.VariantName | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ VariantName của thực thể ProductVariants. | NOT NULL | `Mẫu ProductVariants` | Shop_CatalogDb.sys.columns (cat.ProductVariants.VariantName, VERIFIED_RUNTIME) |
| 5 | `Barcode` | CreateProductRequest.Barcode | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ Barcode của thực thể ProductVariants. | Optional | `PRO-001` | Shop_CatalogDb.sys.columns (cat.ProductVariants.Barcode, VERIFIED_RUNTIME) |
| 6 | `SKU` | CreateProductRequest.Sku | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ SKU của thực thể ProductVariants. | Optional | `sample_value` | Shop_CatalogDb.sys.columns (cat.ProductVariants.SKU, VERIFIED_RUNTIME) |
| 7 | `Description` | CreateProductRequest.Description | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Description của thực thể ProductVariants. | Optional | `127.0.0.1` | Shop_CatalogDb.sys.columns (cat.ProductVariants.Description, VERIFIED_RUNTIME) |
| 8 | `IsActive` | ProductFilterQuery.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | IX | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_CatalogDb.sys.columns (cat.ProductVariants.IsActive, VERIFIED_RUNTIME) |
| 9 | `IsSellable` | ProductFilterQuery.IsSellable | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsSellable của thực thể ProductVariants. | NOT NULL | `1 (true)` | Shop_CatalogDb.sys.columns (cat.ProductVariants.IsSellable, VERIFIED_RUNTIME) |
| 10 | `IsPurchasable` | CreateProductRequest.IsPurchasable | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsPurchasable của thực thể ProductVariants. | NOT NULL | `0 (false)` | Shop_CatalogDb.sys.columns (cat.ProductVariants.IsPurchasable, VERIFIED_RUNTIME) |
| 11 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(7)` | - | - | 7 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.ProductVariants.CreatedAt, VERIFIED_RUNTIME) |
| 12 | `UpdatedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(7)` | - | - | 7 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.ProductVariants.UpdatedAt, VERIFIED_RUNTIME) |

## TBL-PRODUCT-UNITS — `cat.Units`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_CatalogDb` / `cat` / `Units` |
| Entity Name / Owner Service | `Unit` / `ProductService` |
| Business Description | Danh mục đơn vị tính chuẩn (PCS, BOX, CARTON, CHI, GRAM, KG...). |
| Data Classification / Aggregate Root | Reference Data / **No** |
| Primary Key / FKs / Indexes | `UnitId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAt, UpdatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `24` |
| DDL / Migration Source Paths | `SQL/Table/CatalogDb_01_Tables.sql:L47` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (6 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `UnitId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng Units. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_CatalogDb.sys.columns (cat.Units.UnitId, VERIFIED_RUNTIME) |
| 2 | `UnitCode` | PriceScheduleDto.UnitCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ UnitCode của thực thể Units. | NOT NULL | `UNI-001` | Shop_CatalogDb.sys.columns (cat.Units.UnitCode, VERIFIED_RUNTIME) |
| 3 | `UnitName` | CreateUnitRequest.UnitName | `string` | `NVARCHAR(100)` | 100 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ UnitName của thực thể Units. | NOT NULL | `Mẫu Units` | Shop_CatalogDb.sys.columns (cat.Units.UnitName, VERIFIED_RUNTIME) |
| 4 | `IsActive` | ProductFilterQuery.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_CatalogDb.sys.columns (cat.Units.IsActive, VERIFIED_RUNTIME) |
| 5 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(7)` | - | - | 7 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.Units.CreatedAt, VERIFIED_RUNTIME) |
| 6 | `UpdatedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(7)` | - | - | 7 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_CatalogDb.sys.columns (cat.Units.UpdatedAt, VERIFIED_RUNTIME) |

## TBL-PRODUCT-SYSDIAGRAMS — `dbo.sysdiagrams`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_CatalogDb` / `dbo` / `sysdiagrams` |
| Entity Name / Owner Service | `sysdiagram` / `ProductService` |
| Business Description | Bảng hệ thống do SQL Server Management Studio (SSMS) tự sinh khi vẽ Database Diagram — KHÔNG thuộc thiết kế miền nghiệp vụ (Schema Drift / SSMS Pollution). |
| Data Classification / Aggregate Root | System Metadata (SSMS Pollution) / **No** |
| Primary Key / FKs / Indexes | `diagram_id` · FKs: 0 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `1` |
| DDL / Migration Source Paths | `SQL/Table/CatalogDb_01_Tables.sql` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · SSMS Diagram pollution — không thuộc thiết kế nghiệp vụ. |

### Chi tiết Toàn bộ Cột (5 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `name` | Dynamic / SP-mapped | `object` | `SYSNAME` | - | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ name của thực thể sysdiagrams. | NOT NULL; UNIQUE | `Mẫu sysdiagrams` | Shop_CatalogDb.sys.columns (dbo.sysdiagrams.name, VERIFIED_RUNTIME) |
| 2 | `principal_id` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ principal_id của thực thể sysdiagrams. | NOT NULL; UNIQUE | `1` | Shop_CatalogDb.sys.columns (dbo.sysdiagrams.principal_id, VERIFIED_RUNTIME) |
| 3 | `diagram_id` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | - | PK | - | - | IX | IDENTITY | NO | Khóa chính định danh duy nhất bản ghi của bảng sysdiagrams. | NOT NULL; PK | `1` | Shop_CatalogDb.sys.columns (dbo.sysdiagrams.diagram_id, VERIFIED_RUNTIME) |
| 4 | `version` | Dynamic / SP-mapped | `int?` | `INT` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ version của thực thể sysdiagrams. | Optional | `1` | Shop_CatalogDb.sys.columns (dbo.sysdiagrams.version, VERIFIED_RUNTIME) |
| 5 | `definition` | Dynamic / SP-mapped | `byte[]?` | `VARBINARY(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ definition của thực thể sysdiagrams. | Optional | `0x...` | Shop_CatalogDb.sys.columns (dbo.sysdiagrams.definition, VERIFIED_RUNTIME) |
