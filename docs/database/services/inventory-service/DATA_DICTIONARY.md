# InventoryService — 13. Data Dictionary Đầy đủ (`Shop_InventoryDb`)

> Bao phủ **100%** đối tượng phát hiện: **25 bảng** và **427 cột** (`VERIFIED_RUNTIME`).

## TBL-INVENTORY-SYSDIAGRAMS — `dbo.sysdiagrams`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_InventoryDb` / `dbo` / `sysdiagrams` |
| Entity Name / Owner Service | `sysdiagram` / `InventoryService` |
| Business Description | Bảng hệ thống do SQL Server Management Studio (SSMS) tự sinh khi vẽ Database Diagram — KHÔNG thuộc thiết kế miền nghiệp vụ (Schema Drift / SSMS Pollution). |
| Data Classification / Aggregate Root | System Metadata (SSMS Pollution) / **No** |
| Primary Key / FKs / Indexes | `diagram_id` · FKs: 0 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `1` |
| DDL / Migration Source Paths | `SQL/Table/InventoryDb_01_Tables.sql` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · SSMS Diagram pollution — không thuộc thiết kế nghiệp vụ. |

### Chi tiết Toàn bộ Cột (5 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `name` | Dynamic / SP-mapped | `object` | `SYSNAME` | - | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ name của thực thể sysdiagrams. | NOT NULL; UNIQUE | `Mẫu sysdiagrams` | Shop_InventoryDb.sys.columns (dbo.sysdiagrams.name, VERIFIED_RUNTIME) |
| 2 | `principal_id` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ principal_id của thực thể sysdiagrams. | NOT NULL; UNIQUE | `1` | Shop_InventoryDb.sys.columns (dbo.sysdiagrams.principal_id, VERIFIED_RUNTIME) |
| 3 | `diagram_id` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | - | PK | - | - | IX | IDENTITY | NO | Khóa chính định danh duy nhất bản ghi của bảng sysdiagrams. | NOT NULL; PK | `1` | Shop_InventoryDb.sys.columns (dbo.sysdiagrams.diagram_id, VERIFIED_RUNTIME) |
| 4 | `version` | Dynamic / SP-mapped | `int?` | `INT` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ version của thực thể sysdiagrams. | Optional | `1` | Shop_InventoryDb.sys.columns (dbo.sysdiagrams.version, VERIFIED_RUNTIME) |
| 5 | `definition` | Dynamic / SP-mapped | `byte[]?` | `VARBINARY(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ definition của thực thể sysdiagrams. | Optional | `0x...` | Shop_InventoryDb.sys.columns (dbo.sysdiagrams.definition, VERIFIED_RUNTIME) |

## TBL-INVENTORY-CATALOGVARIANTSNAPSHOTS — `inv.CatalogVariantSnapshots`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_InventoryDb` / `inv` / `CatalogVariantSnapshots` |
| Entity Name / Owner Service | `CatalogVariantSnapshot` / `InventoryService` |
| Business Description | Bản sao cục bộ (Read Model Replica, ~74,294 dòng) của biến thể từ Shop_CatalogDb để InventoryService vận hành độc lập không JOIN xuyên DB. |
| Data Classification / Aggregate Root | Read Model / Replica Data / **No** |
| Primary Key / FKs / Indexes | `VariantSnapshotId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 5 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAt, UpdatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `74294` |
| DDL / Migration Source Paths | `SQL/Table/InventoryDb_01_Tables.sql:L149` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (18 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `VariantSnapshotId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng CatalogVariantSnapshots. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.CatalogVariantSnapshots.VariantSnapshotId, VERIFIED_RUNTIME) |
| 2 | `ProductId` | CatalogSnapshotSyncRequest.ProductId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ ProductId của thực thể CatalogVariantSnapshots. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.CatalogVariantSnapshots.ProductId, VERIFIED_RUNTIME) |
| 3 | `ProductVariantId` | CatalogSnapshotSyncRequest.ProductVariantId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ ProductVariantId của thực thể CatalogVariantSnapshots. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.CatalogVariantSnapshots.ProductVariantId, VERIFIED_RUNTIME) |
| 4 | `ProductCode` | CatalogSnapshotSyncRequest.ProductCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ProductCode của thực thể CatalogVariantSnapshots. | NOT NULL | `CAT-001` | Shop_InventoryDb.sys.columns (inv.CatalogVariantSnapshots.ProductCode, VERIFIED_RUNTIME) |
| 5 | `VariantCode` | CatalogSnapshotSyncRequest.VariantCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ VariantCode của thực thể CatalogVariantSnapshots. | NOT NULL | `CAT-001` | Shop_InventoryDb.sys.columns (inv.CatalogVariantSnapshots.VariantCode, VERIFIED_RUNTIME) |
| 6 | `SKU` | CatalogSnapshotSyncRequest.Sku | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ SKU của thực thể CatalogVariantSnapshots. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.CatalogVariantSnapshots.SKU, VERIFIED_RUNTIME) |
| 7 | `Barcode` | CatalogSnapshotSyncRequest.Barcode | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ Barcode của thực thể CatalogVariantSnapshots. | Optional | `CAT-001` | Shop_InventoryDb.sys.columns (inv.CatalogVariantSnapshots.Barcode, VERIFIED_RUNTIME) |
| 8 | `ProductNameSnapshot` | InventoryBalance.ProductNameSnapshot | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `Mẫu CatalogVariantSnapshots` | Shop_InventoryDb.sys.columns (inv.CatalogVariantSnapshots.ProductNameSnapshot, VERIFIED_RUNTIME) |
| 9 | `VariantNameSnapshot` | InventoryBalance.VariantNameSnapshot | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `Mẫu CatalogVariantSnapshots` | Shop_InventoryDb.sys.columns (inv.CatalogVariantSnapshots.VariantNameSnapshot, VERIFIED_RUNTIME) |
| 10 | `BrandCodeSnapshot` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | Optional | `CAT-001` | Shop_InventoryDb.sys.columns (inv.CatalogVariantSnapshots.BrandCodeSnapshot, VERIFIED_RUNTIME) |
| 11 | `CategoryCodeSnapshot` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | Optional | `CAT-001` | Shop_InventoryDb.sys.columns (inv.CatalogVariantSnapshots.CategoryCodeSnapshot, VERIFIED_RUNTIME) |
| 12 | `BaseUnitIdRef` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (BaseUnitIdRef, không có Foreign Key vật lý). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.CatalogVariantSnapshots.BaseUnitIdRef, VERIFIED_RUNTIME) |
| 13 | `BaseUnitCode` | CatalogSnapshotSyncRequest.BaseUnitCode | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ BaseUnitCode của thực thể CatalogVariantSnapshots. | Optional | `CAT-001` | Shop_InventoryDb.sys.columns (inv.CatalogVariantSnapshots.BaseUnitCode, VERIFIED_RUNTIME) |
| 14 | `HasConversion` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ HasConversion của thực thể CatalogVariantSnapshots. | NOT NULL | `0 (false)` | Shop_InventoryDb.sys.columns (inv.CatalogVariantSnapshots.HasConversion, VERIFIED_RUNTIME) |
| 15 | `IsActive` | UpsertWarehouseRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_InventoryDb.sys.columns (inv.CatalogVariantSnapshots.IsActive, VERIFIED_RUNTIME) |
| 16 | `LastSyncedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (getdate()) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LastSyncedAt của thực thể CatalogVariantSnapshots. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.CatalogVariantSnapshots.LastSyncedAt, VERIFIED_RUNTIME) |
| 17 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.CatalogVariantSnapshots.CreatedAt, VERIFIED_RUNTIME) |
| 18 | `UpdatedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.CatalogVariantSnapshots.UpdatedAt, VERIFIED_RUNTIME) |

## TBL-INVENTORY-DOCUMENTSTATUSLKP — `inv.DocumentStatusLkp`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_InventoryDb` / `inv` / `DocumentStatusLkp` |
| Entity Name / Owner Service | `DocumentStatusLkp` / `InventoryService` |
| Business Description | Bảng dữ liệu nghiệp vụ inv.DocumentStatusLkp thuộc InventoryService (Shop_InventoryDb). |
| Data Classification / Aggregate Root | Reference Data (Lookup) / **No** |
| Primary Key / FKs / Indexes | `StatusCode` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `4` |
| DDL / Migration Source Paths | `SQL/Table/InventoryDb_01_Tables.sql:L133` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (4 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `StatusCode` | Dynamic / SP-mapped | `string` | `VARCHAR(20)` | 20 | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng DocumentStatusLkp. | NOT NULL; PK | `ACTIVE` | Shop_InventoryDb.sys.columns (inv.DocumentStatusLkp.StatusCode, VERIFIED_RUNTIME) |
| 2 | `StatusName` | Dynamic / SP-mapped | `string?` | `NVARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ StatusName của thực thể DocumentStatusLkp. | Optional | `ACTIVE` | Shop_InventoryDb.sys.columns (inv.DocumentStatusLkp.StatusName, VERIFIED_RUNTIME) |
| 3 | `IsFinal` | Dynamic / SP-mapped | `bool?` | `BIT` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsFinal của thực thể DocumentStatusLkp. | Optional | `0 (false)` | Shop_InventoryDb.sys.columns (inv.DocumentStatusLkp.IsFinal, VERIFIED_RUNTIME) |
| 4 | `IsEditable` | Dynamic / SP-mapped | `bool?` | `BIT` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsEditable của thực thể DocumentStatusLkp. | Optional | `0 (false)` | Shop_InventoryDb.sys.columns (inv.DocumentStatusLkp.IsEditable, VERIFIED_RUNTIME) |

## TBL-INVENTORY-DOCUMENTTYPELKP — `inv.DocumentTypeLkp`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_InventoryDb` / `inv` / `DocumentTypeLkp` |
| Entity Name / Owner Service | `DocumentTypeLkp` / `InventoryService` |
| Business Description | Bảng dữ liệu nghiệp vụ inv.DocumentTypeLkp thuộc InventoryService (Shop_InventoryDb). |
| Data Classification / Aggregate Root | Reference Data (Lookup) / **No** |
| Primary Key / FKs / Indexes | `DocumentType` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `5` |
| DDL / Migration Source Paths | `SQL/Table/InventoryDb_01_Tables.sql:L121` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (4 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `DocumentType` | Dynamic / SP-mapped | `string` | `VARCHAR(30)` | 30 | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng DocumentTypeLkp. | NOT NULL; PK | `sample_value` | Shop_InventoryDb.sys.columns (inv.DocumentTypeLkp.DocumentType, VERIFIED_RUNTIME) |
| 2 | `DocumentTypeName` | Dynamic / SP-mapped | `string` | `NVARCHAR(100)` | 100 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DocumentTypeName của thực thể DocumentTypeLkp. | NOT NULL | `Mẫu DocumentTypeLkp` | Shop_InventoryDb.sys.columns (inv.DocumentTypeLkp.DocumentTypeName, VERIFIED_RUNTIME) |
| 3 | `Direction` | Dynamic / SP-mapped | `string?` | `VARCHAR(20)` | 20 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Direction của thực thể DocumentTypeLkp. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.DocumentTypeLkp.Direction, VERIFIED_RUNTIME) |
| 4 | `IsActive` | UpsertWarehouseRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_InventoryDb.sys.columns (inv.DocumentTypeLkp.IsActive, VERIFIED_RUNTIME) |

## TBL-INVENTORY-INVENTORYBALANCES — `inv.InventoryBalances`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_InventoryDb` / `inv` / `InventoryBalances` |
| Entity Name / Owner Service | `InventoryBalance` / `InventoryService` |
| Business Description | Bảng số dư tồn kho cốt lõi (~55,675 dòng): QtyOnHand, QtyReserved, QtyAvailable (computed), AvgCost (MWAC), bảo vệ đồng thời bằng RowVersion và UPDLOCK/HOLDLOCK. |
| Data Classification / Aggregate Root | Transaction Data / **Yes** |
| Primary Key / FKs / Indexes | `InventoryBalanceId` · FKs: 4 · UQs: 0 · CHECKs: 8 · Indexes: 6 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedBy, CreatedAt, UpdatedBy, UpdatedAt · Optimistic Lock (ROWVERSION) |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `55675` |
| DDL / Migration Source Paths | `SQL/Table/InventoryDb_01_Tables.sql:L202`, `SQL/Table/InventoryDb_01_Tables.sql:L255` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · 11/55,675 dòng có tồn > 0 nhưng AvgCost = 0. |

### Chi tiết Toàn bộ Cột (38 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `InventoryBalanceId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng InventoryBalances. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.InventoryBalanceId, VERIFIED_RUNTIME) |
| 2 | `OrganizationId` | ReceiptPoRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | inv.Organizations.OrganizationId | - | IX | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.OrganizationId, VERIFIED_RUNTIME) |
| 3 | `WarehouseId` | ReceiptPoRequest.WarehouseId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | inv.Warehouses.WarehouseId | - | IX | - | NO | Khóa ngoại tham chiếu tới inv.Warehouses.WarehouseId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.WarehouseId, VERIFIED_RUNTIME) |
| 4 | `LocationId` | ReceiptPoRequest.LocationId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | inv.StorageLocations.LocationId | - | - | - | NO | Khóa ngoại tham chiếu tới inv.StorageLocations.LocationId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.LocationId, VERIFIED_RUNTIME) |
| 5 | `VariantSnapshotId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | inv.CatalogVariantSnapshots.VariantSnapshotId | - | IX | - | NO | Khóa ngoại tham chiếu tới inv.CatalogVariantSnapshots.VariantSnapshotId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.VariantSnapshotId, VERIFIED_RUNTIME) |
| 6 | `ProductRef` | ReceiptPoLineRequest.ProductRef | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (ProductRef, không có Foreign Key vật lý). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.ProductRef, VERIFIED_RUNTIME) |
| 7 | `VariantRef` | InventoryBalance.VariantRef | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | IX | - | NO | Mã tham chiếu logic xuyên Microservice (VariantRef, không có Foreign Key vật lý). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.VariantRef, VERIFIED_RUNTIME) |
| 8 | `StockUnitRef` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | IX | - | NO | Mã tham chiếu logic xuyên Microservice (StockUnitRef, không có Foreign Key vật lý). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.StockUnitRef, VERIFIED_RUNTIME) |
| 9 | `ProductCodeSnapshot` | Dynamic / SP-mapped | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.ProductCodeSnapshot, VERIFIED_RUNTIME) |
| 10 | `ProductNameSnapshot` | InventoryBalance.ProductNameSnapshot | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `Mẫu InventoryBalances` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.ProductNameSnapshot, VERIFIED_RUNTIME) |
| 11 | `VariantCodeSnapshot` | Dynamic / SP-mapped | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.VariantCodeSnapshot, VERIFIED_RUNTIME) |
| 12 | `VariantNameSnapshot` | InventoryBalance.VariantNameSnapshot | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `Mẫu InventoryBalances` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.VariantNameSnapshot, VERIFIED_RUNTIME) |
| 13 | `SKUCodeSnapshot` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | IX | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | Optional | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.SKUCodeSnapshot, VERIFIED_RUNTIME) |
| 14 | `BarcodeSnapshot` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | Optional | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.BarcodeSnapshot, VERIFIED_RUNTIME) |
| 15 | `BaseUnitCodeSnapshot` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | Optional | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.BaseUnitCodeSnapshot, VERIFIED_RUNTIME) |
| 16 | `StockUnitCodeSnapshot` | InventoryBalance.StockUnitCodeSnapshot | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.StockUnitCodeSnapshot, VERIFIED_RUNTIME) |
| 17 | `QtyOnHand` | InventoryBalance.QtyOnHand | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ QtyOnHand của thực thể InventoryBalances. | NOT NULL; CHECK ([QtyOnHand]>=(0)); CHECK ([QtyReserved]<=[QtyOnHand]) | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.QtyOnHand, VERIFIED_RUNTIME) |
| 18 | `QtyReserved` | InventoryBalance.QtyReserved | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ QtyReserved của thực thể InventoryBalances. | NOT NULL; CHECK ([QtyReserved]<=[QtyOnHand]); CHECK ([QtyReserved]>=(0)) | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.QtyReserved, VERIFIED_RUNTIME) |
| 19 | `QtyAllocated` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ QtyAllocated của thực thể InventoryBalances. | NOT NULL; CHECK ([QtyAllocated]>=(0)) | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.QtyAllocated, VERIFIED_RUNTIME) |
| 20 | `QtyBlocked` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ QtyBlocked của thực thể InventoryBalances. | NOT NULL; CHECK ([QtyBlocked]>=(0)) | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.QtyBlocked, VERIFIED_RUNTIME) |
| 21 | `QtyDamaged` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ QtyDamaged của thực thể InventoryBalances. | NOT NULL; CHECK ([QtyDamaged]>=(0)) | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.QtyDamaged, VERIFIED_RUNTIME) |
| 22 | `QtyInTransit` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ QtyInTransit của thực thể InventoryBalances. | NOT NULL; CHECK ([QtyInTransit]>=(0)) | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.QtyInTransit, VERIFIED_RUNTIME) |
| 23 | `QtyInbound` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ QtyInbound của thực thể InventoryBalances. | NOT NULL; CHECK ([QtyInbound]>=(0)) | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.QtyInbound, VERIFIED_RUNTIME) |
| 24 | `QtyAvailable` | InventoryBalance.QtyAvailable | `decimal?` | `DECIMAL(21,3)` | - | 21 | 3 | YES | - | - | - | - | IX | COMPUTED(((([QtyOnHand]-[QtyReserved])-[QtyAllocated])-[QtyBlocked])) | NO | Cột tính toán tự động (Computed Column): ((([QtyOnHand]-[QtyReserved])-[QtyAllocated])-[QtyBlocked]). | Optional | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.QtyAvailable, VERIFIED_RUNTIME) |
| 25 | `LastTxnDateUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LastTxnDateUtc của thực thể InventoryBalances. | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.LastTxnDateUtc, VERIFIED_RUNTIME) |
| 26 | `LastInboundDateUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LastInboundDateUtc của thực thể InventoryBalances. | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.LastInboundDateUtc, VERIFIED_RUNTIME) |
| 27 | `LastOutboundDateUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LastOutboundDateUtc của thực thể InventoryBalances. | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.LastOutboundDateUtc, VERIFIED_RUNTIME) |
| 28 | `LastReservedDateUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LastReservedDateUtc của thực thể InventoryBalances. | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.LastReservedDateUtc, VERIFIED_RUNTIME) |
| 29 | `LastCountedDateUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LastCountedDateUtc của thực thể InventoryBalances. | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.LastCountedDateUtc, VERIFIED_RUNTIME) |
| 30 | `LastDocumentNo` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LastDocumentNo của thực thể InventoryBalances. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.LastDocumentNo, VERIFIED_RUNTIME) |
| 31 | `LastReasonCode` | Dynamic / SP-mapped | `string?` | `VARCHAR(30)` | 30 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LastReasonCode của thực thể InventoryBalances. | Optional | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.LastReasonCode, VERIFIED_RUNTIME) |
| 32 | `CreatedBy` | ReceiptPoRequest.CreatedBy | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.CreatedBy, VERIFIED_RUNTIME) |
| 33 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.CreatedAt, VERIFIED_RUNTIME) |
| 34 | `UpdatedBy` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.UpdatedBy, VERIFIED_RUNTIME) |
| 35 | `UpdatedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.UpdatedAt, VERIFIED_RUNTIME) |
| 36 | `RowVer` | Dynamic / SP-mapped | `byte[]` | `ROWVERSION (BINARY(8))` | - | - | - | NO | - | - | - | - | - | ROWVERSION/CONCURRENCY_TOKEN | NO | Concurrency Token do SQL Server tự động sinh (Optimistic Concurrency Control). | NOT NULL | `0x00000000000007D1` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.RowVer, VERIFIED_RUNTIME) |
| 37 | `LocationKey` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | IX | COMPUTED((isnull([LocationId],CONVERT([uniqueidentifier],'00000000-0000-0000-0000-000000000000')))) | NO | Cột tính toán tự động (Computed Column): (isnull([LocationId],CONVERT([uniqueidentifier],'00000000-0000-0000-0000-000000000000'))). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.LocationKey, VERIFIED_RUNTIME) |
| 38 | `AvgCost` | InventoryBalance.AvgCost | `decimal` | `DECIMAL(18,4)` | - | 18 | 4 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AvgCost của thực thể InventoryBalances. | NOT NULL | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryBalances.AvgCost, VERIFIED_RUNTIME) |

## TBL-INVENTORY-INVENTORYDOCUMENTLINES — `inv.InventoryDocumentLines`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_InventoryDb` / `inv` / `InventoryDocumentLines` |
| Entity Name / Owner Service | `InventoryDocumentLine` / `InventoryService` |
| Business Description | Chi tiết dòng hàng của chứng từ kho. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `DocumentLineId` · FKs: 3 · UQs: 0 · CHECKs: 0 · Indexes: 3 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `9` |
| DDL / Migration Source Paths | `SQL/Table/InventoryDb_01_Tables.sql:L299` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (29 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `DocumentLineId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng InventoryDocumentLines. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.DocumentLineId, VERIFIED_RUNTIME) |
| 2 | `DocumentId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | inv.InventoryDocuments.DocumentId | - | IX | - | NO | Khóa ngoại tham chiếu tới inv.InventoryDocuments.DocumentId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.DocumentId, VERIFIED_RUNTIME) |
| 3 | `LineNumber` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ LineNumber của thực thể InventoryDocumentLines. | NOT NULL | `1` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.LineNumber, VERIFIED_RUNTIME) |
| 4 | `VariantSnapshotId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | inv.CatalogVariantSnapshots.VariantSnapshotId | - | - | - | NO | Khóa ngoại tham chiếu tới inv.CatalogVariantSnapshots.VariantSnapshotId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.VariantSnapshotId, VERIFIED_RUNTIME) |
| 5 | `ConversionSnapshotId` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | inv.ProductUnitConversionSnapshots.ConversionSnapshotId | - | - | - | NO | Khóa ngoại tham chiếu tới inv.ProductUnitConversionSnapshots.ConversionSnapshotId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.ConversionSnapshotId, VERIFIED_RUNTIME) |
| 6 | `ProductRef` | ReceiptPoLineRequest.ProductRef | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (ProductRef, không có Foreign Key vật lý). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.ProductRef, VERIFIED_RUNTIME) |
| 7 | `VariantRef` | InventoryBalance.VariantRef | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | IX | - | NO | Mã tham chiếu logic xuyên Microservice (VariantRef, không có Foreign Key vật lý). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.VariantRef, VERIFIED_RUNTIME) |
| 8 | `ProductCodeSnapshot` | Dynamic / SP-mapped | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.ProductCodeSnapshot, VERIFIED_RUNTIME) |
| 9 | `ProductNameSnapshot` | InventoryBalance.ProductNameSnapshot | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `Mẫu InventoryDocumentLines` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.ProductNameSnapshot, VERIFIED_RUNTIME) |
| 10 | `VariantCodeSnapshot` | Dynamic / SP-mapped | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.VariantCodeSnapshot, VERIFIED_RUNTIME) |
| 11 | `VariantNameSnapshot` | InventoryBalance.VariantNameSnapshot | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `Mẫu InventoryDocumentLines` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.VariantNameSnapshot, VERIFIED_RUNTIME) |
| 12 | `SKUCodeSnapshot` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | Optional | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.SKUCodeSnapshot, VERIFIED_RUNTIME) |
| 13 | `BarcodeSnapshot` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | Optional | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.BarcodeSnapshot, VERIFIED_RUNTIME) |
| 14 | `LineUnitRef` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (LineUnitRef, không có Foreign Key vật lý). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.LineUnitRef, VERIFIED_RUNTIME) |
| 15 | `LineUnitCode` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LineUnitCode của thực thể InventoryDocumentLines. | Optional | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.LineUnitCode, VERIFIED_RUNTIME) |
| 16 | `LineQty` | ReceiptPoLineRequest.LineQty | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LineQty của thực thể InventoryDocumentLines. | NOT NULL | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.LineQty, VERIFIED_RUNTIME) |
| 17 | `StockUnitRef` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (StockUnitRef, không có Foreign Key vật lý). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.StockUnitRef, VERIFIED_RUNTIME) |
| 18 | `StockUnitCodeSnapshot` | InventoryBalance.StockUnitCodeSnapshot | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | Optional | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.StockUnitCodeSnapshot, VERIFIED_RUNTIME) |
| 19 | `StockQty` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ StockQty của thực thể InventoryDocumentLines. | NOT NULL | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.StockQty, VERIFIED_RUNTIME) |
| 20 | `ConversionMultiplyValueSnapshot` | Dynamic / SP-mapped | `decimal?` | `DECIMAL(18,6)` | - | 18 | 6 | YES | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | Optional | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.ConversionMultiplyValueSnapshot, VERIFIED_RUNTIME) |
| 21 | `UnitCost` | ReceiptPoLineRequest.UnitCost | `decimal?` | `DECIMAL(18,4)` | - | 18 | 4 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ UnitCost của thực thể InventoryDocumentLines. | Optional | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.UnitCost, VERIFIED_RUNTIME) |
| 22 | `ExtendedCost` | Dynamic / SP-mapped | `decimal?` | `DECIMAL(18,4)` | - | 18 | 4 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ExtendedCost của thực thể InventoryDocumentLines. | Optional | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.ExtendedCost, VERIFIED_RUNTIME) |
| 23 | `ReasonCode` | Dynamic / SP-mapped | `string?` | `VARCHAR(30)` | 30 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ReasonCode của thực thể InventoryDocumentLines. | Optional | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.ReasonCode, VERIFIED_RUNTIME) |
| 24 | `BatchNo` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ BatchNo của thực thể InventoryDocumentLines. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.BatchNo, VERIFIED_RUNTIME) |
| 25 | `LotNo` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LotNo của thực thể InventoryDocumentLines. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.LotNo, VERIFIED_RUNTIME) |
| 26 | `ManufacturingDate` | Dynamic / SP-mapped | `DateTime?` | `DATE` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ManufacturingDate của thực thể InventoryDocumentLines. | Optional | `2026-11-28` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.ManufacturingDate, VERIFIED_RUNTIME) |
| 27 | `ExpiryDate` | Dynamic / SP-mapped | `DateTime?` | `DATE` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ExpiryDate của thực thể InventoryDocumentLines. | Optional | `2026-11-28` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.ExpiryDate, VERIFIED_RUNTIME) |
| 28 | `Remarks` | ReceiptPoRequest.Remarks | `string?` | `NVARCHAR(300)` | 300 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Remarks của thực thể InventoryDocumentLines. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.Remarks, VERIFIED_RUNTIME) |
| 29 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.InventoryDocumentLines.CreatedAt, VERIFIED_RUNTIME) |

## TBL-INVENTORY-INVENTORYDOCUMENTS — `inv.InventoryDocuments`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_InventoryDb` / `inv` / `InventoryDocuments` |
| Entity Name / Owner Service | `InventoryDocument` / `InventoryService` |
| Business Description | Chứng từ kho (Phiếu nhập PO, Phiếu xuất, Phiếu trả hàng) cấp Header. |
| Data Classification / Aggregate Root | Transaction Data / **Yes** |
| Primary Key / FKs / Indexes | `DocumentId` · FKs: 5 · UQs: 0 · CHECKs: 0 · Indexes: 3 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedBy, CreatedAt, UpdatedBy, UpdatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `7` |
| DDL / Migration Source Paths | `SQL/Table/InventoryDb_01_Tables.sql:L266` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (26 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `DocumentId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng InventoryDocuments. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.DocumentId, VERIFIED_RUNTIME) |
| 2 | `DocumentNo` | ReceiptPoResponse.DocumentNo | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ DocumentNo của thực thể InventoryDocuments. | NOT NULL | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.DocumentNo, VERIFIED_RUNTIME) |
| 3 | `DocumentType` | Dynamic / SP-mapped | `string` | `VARCHAR(30)` | 30 | - | - | NO | - | - | inv.DocumentTypeLkp.DocumentType | - | - | - | NO | Khóa ngoại tham chiếu tới inv.DocumentTypeLkp.DocumentType. | NOT NULL | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.DocumentType, VERIFIED_RUNTIME) |
| 4 | `DocumentStatus` | Dynamic / SP-mapped | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('POSTED') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DocumentStatus của thực thể InventoryDocuments. | NOT NULL | `ACTIVE` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.DocumentStatus, VERIFIED_RUNTIME) |
| 5 | `OrganizationId` | ReceiptPoRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | inv.Organizations.OrganizationId | - | - | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.OrganizationId, VERIFIED_RUNTIME) |
| 6 | `WarehouseId` | ReceiptPoRequest.WarehouseId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | inv.Warehouses.WarehouseId | - | - | - | NO | Khóa ngoại tham chiếu tới inv.Warehouses.WarehouseId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.WarehouseId, VERIFIED_RUNTIME) |
| 7 | `FromWarehouseId` | CreateStockTransferRequest.FromWarehouseId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | inv.Warehouses.WarehouseId | - | - | - | NO | Khóa ngoại tham chiếu tới inv.Warehouses.WarehouseId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.FromWarehouseId, VERIFIED_RUNTIME) |
| 8 | `ToWarehouseId` | CreateStockTransferRequest.ToWarehouseId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | inv.Warehouses.WarehouseId | - | - | - | NO | Khóa ngoại tham chiếu tới inv.Warehouses.WarehouseId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.ToWarehouseId, VERIFIED_RUNTIME) |
| 9 | `BusinessDocType` | Dynamic / SP-mapped | `string?` | `VARCHAR(30)` | 30 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ BusinessDocType của thực thể InventoryDocuments. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.BusinessDocType, VERIFIED_RUNTIME) |
| 10 | `BusinessDocNo` | ReceiptPoRequest.BusinessDocNo | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ BusinessDocNo của thực thể InventoryDocuments. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.BusinessDocNo, VERIFIED_RUNTIME) |
| 11 | `RefType` | Dynamic / SP-mapped | `string?` | `VARCHAR(30)` | 30 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RefType của thực thể InventoryDocuments. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.RefType, VERIFIED_RUNTIME) |
| 12 | `RefNo` | InventoryTxn.RefNo | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RefNo của thực thể InventoryDocuments. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.RefNo, VERIFIED_RUNTIME) |
| 13 | `ExternalRefNo` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ExternalRefNo của thực thể InventoryDocuments. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.ExternalRefNo, VERIFIED_RUNTIME) |
| 14 | `SourceSystem` | Dynamic / SP-mapped | `string?` | `VARCHAR(30)` | 30 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SourceSystem của thực thể InventoryDocuments. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.SourceSystem, VERIFIED_RUNTIME) |
| 15 | `DocumentDate` | Dynamic / SP-mapped | `DateTime` | `DATE` | - | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DocumentDate của thực thể InventoryDocuments. | NOT NULL | `2026-11-28` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.DocumentDate, VERIFIED_RUNTIME) |
| 16 | `PostingDate` | Dynamic / SP-mapped | `DateTime?` | `DATE` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PostingDate của thực thể InventoryDocuments. | Optional | `2026-11-28` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.PostingDate, VERIFIED_RUNTIME) |
| 17 | `CurrencyCode` | Dynamic / SP-mapped | `string?` | `VARCHAR(10)` | 10 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CurrencyCode của thực thể InventoryDocuments. | Optional | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.CurrencyCode, VERIFIED_RUNTIME) |
| 18 | `Remarks` | ReceiptPoRequest.Remarks | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Remarks của thực thể InventoryDocuments. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.Remarks, VERIFIED_RUNTIME) |
| 19 | `CreatedBy` | ReceiptPoRequest.CreatedBy | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.CreatedBy, VERIFIED_RUNTIME) |
| 20 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (getdate()) | - | - | - | IX | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.CreatedAt, VERIFIED_RUNTIME) |
| 21 | `UpdatedBy` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.UpdatedBy, VERIFIED_RUNTIME) |
| 22 | `UpdatedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.UpdatedAt, VERIFIED_RUNTIME) |
| 23 | `ApprovedBy` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ApprovedBy của thực thể InventoryDocuments. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.ApprovedBy, VERIFIED_RUNTIME) |
| 24 | `ApprovedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ApprovedAt của thực thể InventoryDocuments. | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.ApprovedAt, VERIFIED_RUNTIME) |
| 25 | `PostedBy` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PostedBy của thực thể InventoryDocuments. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.PostedBy, VERIFIED_RUNTIME) |
| 26 | `PostedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PostedAt của thực thể InventoryDocuments. | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.InventoryDocuments.PostedAt, VERIFIED_RUNTIME) |

## TBL-INVENTORY-INVENTORYLOTS — `inv.InventoryLots`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_InventoryDb` / `inv` / `InventoryLots` |
| Entity Name / Owner Service | `InventoryLot` / `InventoryService` |
| Business Description | Theo dõi lô hàng và hạn sử dụng phục vụ xuất kho theo FEFO (ngành Mỹ phẩm, F&B). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `LotId` · FKs: 0 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `4` |
| DDL / Migration Source Paths | `SQL/Table/04_V4_Workflows_Serial_Fefo_Reports.sql:L180` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (11 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `LotId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng InventoryLots. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryLots.LotId, VERIFIED_RUNTIME) |
| 2 | `OrganizationId` | ReceiptPoRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryLots.OrganizationId, VERIFIED_RUNTIME) |
| 3 | `WarehouseId` | ReceiptPoRequest.WarehouseId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ WarehouseId của thực thể InventoryLots. | NOT NULL; UNIQUE | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryLots.WarehouseId, VERIFIED_RUNTIME) |
| 4 | `VariantRef` | InventoryBalance.VariantRef | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | UQ | IX | - | NO | Mã tham chiếu logic xuyên Microservice (VariantRef, không có Foreign Key vật lý). | NOT NULL; UNIQUE | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryLots.VariantRef, VERIFIED_RUNTIME) |
| 5 | `SkuCode` | InventoryBalance.SkuCode | `string` | `VARCHAR(80)` | 80 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SkuCode của thực thể InventoryLots. | NOT NULL | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryLots.SkuCode, VERIFIED_RUNTIME) |
| 6 | `ProductName` | RegisterSerialRequest.ProductName | `string` | `NVARCHAR(255)` | 255 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ProductName của thực thể InventoryLots. | NOT NULL | `Mẫu InventoryLots` | Shop_InventoryDb.sys.columns (inv.InventoryLots.ProductName, VERIFIED_RUNTIME) |
| 7 | `LotNumber` | Dynamic / SP-mapped | `string` | `VARCHAR(60)` | 60 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ LotNumber của thực thể InventoryLots. | NOT NULL; UNIQUE | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryLots.LotNumber, VERIFIED_RUNTIME) |
| 8 | `ManufactureDate` | Dynamic / SP-mapped | `DateTime?` | `DATE` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ManufactureDate của thực thể InventoryLots. | Optional | `2026-11-28` | Shop_InventoryDb.sys.columns (inv.InventoryLots.ManufactureDate, VERIFIED_RUNTIME) |
| 9 | `ExpiryDate` | Dynamic / SP-mapped | `DateTime` | `DATE` | - | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ExpiryDate của thực thể InventoryLots. | NOT NULL | `2026-11-28` | Shop_InventoryDb.sys.columns (inv.InventoryLots.ExpiryDate, VERIFIED_RUNTIME) |
| 10 | `QtyOnHand` | InventoryBalance.QtyOnHand | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ QtyOnHand của thực thể InventoryLots. | NOT NULL | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryLots.QtyOnHand, VERIFIED_RUNTIME) |
| 11 | `CreatedAtUtc` | InventoryTxn.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.InventoryLots.CreatedAtUtc, VERIFIED_RUNTIME) |

## TBL-INVENTORY-INVENTORYREASONCODES — `inv.InventoryReasonCodes`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_InventoryDb` / `inv` / `InventoryReasonCodes` |
| Entity Name / Owner Service | `InventoryReasonCode` / `InventoryService` |
| Business Description | Bảng dữ liệu nghiệp vụ inv.InventoryReasonCodes thuộc InventoryService (Shop_InventoryDb). |
| Data Classification / Aggregate Root | Reference Data / **No** |
| Primary Key / FKs / Indexes | `ReasonCode` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `12` |
| DDL / Migration Source Paths | `SQL/Table/InventoryDb_01_Tables.sql:L94` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (9 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `ReasonCode` | Dynamic / SP-mapped | `string` | `VARCHAR(30)` | 30 | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng InventoryReasonCodes. | NOT NULL; PK | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryReasonCodes.ReasonCode, VERIFIED_RUNTIME) |
| 2 | `ReasonName` | Dynamic / SP-mapped | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ReasonName của thực thể InventoryReasonCodes. | NOT NULL | `Mẫu InventoryReasonCodes` | Shop_InventoryDb.sys.columns (inv.InventoryReasonCodes.ReasonName, VERIFIED_RUNTIME) |
| 3 | `ReasonGroup` | Dynamic / SP-mapped | `string` | `VARCHAR(30)` | 30 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ReasonGroup của thực thể InventoryReasonCodes. | NOT NULL | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryReasonCodes.ReasonGroup, VERIFIED_RUNTIME) |
| 4 | `AllowPositiveQty` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AllowPositiveQty của thực thể InventoryReasonCodes. | NOT NULL | `0 (false)` | Shop_InventoryDb.sys.columns (inv.InventoryReasonCodes.AllowPositiveQty, VERIFIED_RUNTIME) |
| 5 | `AllowNegativeQty` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AllowNegativeQty của thực thể InventoryReasonCodes. | NOT NULL | `0 (false)` | Shop_InventoryDb.sys.columns (inv.InventoryReasonCodes.AllowNegativeQty, VERIFIED_RUNTIME) |
| 6 | `RequireRefDocument` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RequireRefDocument của thực thể InventoryReasonCodes. | NOT NULL | `0 (false)` | Shop_InventoryDb.sys.columns (inv.InventoryReasonCodes.RequireRefDocument, VERIFIED_RUNTIME) |
| 7 | `IsSystem` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsSystem của thực thể InventoryReasonCodes. | NOT NULL | `0 (false)` | Shop_InventoryDb.sys.columns (inv.InventoryReasonCodes.IsSystem, VERIFIED_RUNTIME) |
| 8 | `IsActive` | UpsertWarehouseRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_InventoryDb.sys.columns (inv.InventoryReasonCodes.IsActive, VERIFIED_RUNTIME) |
| 9 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.InventoryReasonCodes.CreatedAt, VERIFIED_RUNTIME) |

## TBL-INVENTORY-INVENTORYRESERVATIONHEADERS — `inv.InventoryReservationHeaders`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_InventoryDb` / `inv` / `InventoryReservationHeaders` |
| Entity Name / Owner Service | `InventoryReservationHeader` / `InventoryService` |
| Business Description | Chứng từ giữ chỗ tồn kho cho đơn bán hàng (OrderService Saga). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `ReservationHeaderId` · FKs: 3 · UQs: 0 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedBy, CreatedAt, UpdatedBy, UpdatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `6` |
| DDL / Migration Source Paths | `SQL/Table/InventoryDb_01_Tables.sql:L419` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (16 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `ReservationHeaderId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng InventoryReservationHeaders. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryReservationHeaders.ReservationHeaderId, VERIFIED_RUNTIME) |
| 2 | `ReservationCode` | Dynamic / SP-mapped | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ ReservationCode của thực thể InventoryReservationHeaders. | NOT NULL | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryReservationHeaders.ReservationCode, VERIFIED_RUNTIME) |
| 3 | `OrganizationId` | ReceiptPoRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | inv.Organizations.OrganizationId | - | - | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryReservationHeaders.OrganizationId, VERIFIED_RUNTIME) |
| 4 | `WarehouseId` | ReceiptPoRequest.WarehouseId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | inv.Warehouses.WarehouseId | - | - | - | NO | Khóa ngoại tham chiếu tới inv.Warehouses.WarehouseId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryReservationHeaders.WarehouseId, VERIFIED_RUNTIME) |
| 5 | `RefType` | Dynamic / SP-mapped | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RefType của thực thể InventoryReservationHeaders. | NOT NULL | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryReservationHeaders.RefType, VERIFIED_RUNTIME) |
| 6 | `RefId` | Dynamic / SP-mapped | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RefId của thực thể InventoryReservationHeaders. | NOT NULL | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryReservationHeaders.RefId, VERIFIED_RUNTIME) |
| 7 | `RefNo` | InventoryTxn.RefNo | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RefNo của thực thể InventoryReservationHeaders. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryReservationHeaders.RefNo, VERIFIED_RUNTIME) |
| 8 | `CustomerRef` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (CustomerRef, không có Foreign Key vật lý). | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryReservationHeaders.CustomerRef, VERIFIED_RUNTIME) |
| 9 | `SalesChannelCode` | Dynamic / SP-mapped | `string?` | `VARCHAR(30)` | 30 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SalesChannelCode của thực thể InventoryReservationHeaders. | Optional | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryReservationHeaders.SalesChannelCode, VERIFIED_RUNTIME) |
| 10 | `Status` | Dynamic / SP-mapped | `string` | `VARCHAR(20)` | 20 | - | - | NO | - | - | inv.ReservationStatusLkp.StatusCode | - | - | - | NO | Khóa ngoại tham chiếu tới inv.ReservationStatusLkp.StatusCode. | NOT NULL | `ACTIVE` | Shop_InventoryDb.sys.columns (inv.InventoryReservationHeaders.Status, VERIFIED_RUNTIME) |
| 11 | `ExpiresAtUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ExpiresAtUtc của thực thể InventoryReservationHeaders. | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.InventoryReservationHeaders.ExpiresAtUtc, VERIFIED_RUNTIME) |
| 12 | `Notes` | CreateStockTransferRequest.Notes | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Notes của thực thể InventoryReservationHeaders. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryReservationHeaders.Notes, VERIFIED_RUNTIME) |
| 13 | `CreatedBy` | ReceiptPoRequest.CreatedBy | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryReservationHeaders.CreatedBy, VERIFIED_RUNTIME) |
| 14 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.InventoryReservationHeaders.CreatedAt, VERIFIED_RUNTIME) |
| 15 | `UpdatedBy` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryReservationHeaders.UpdatedBy, VERIFIED_RUNTIME) |
| 16 | `UpdatedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.InventoryReservationHeaders.UpdatedAt, VERIFIED_RUNTIME) |

## TBL-INVENTORY-INVENTORYRESERVATIONLINES — `inv.InventoryReservationLines`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_InventoryDb` / `inv` / `InventoryReservationLines` |
| Entity Name / Owner Service | `InventoryReservationLine` / `InventoryService` |
| Business Description | Chi tiết dòng giữ chỗ tồn kho theo biến thể và kho. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `ReservationLineId` · FKs: 5 · UQs: 0 · CHECKs: 5 · Indexes: 3 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAt, UpdatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `7` |
| DDL / Migration Source Paths | `SQL/Table/InventoryDb_01_Tables.sql:L442` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (28 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `ReservationLineId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng InventoryReservationLines. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.ReservationLineId, VERIFIED_RUNTIME) |
| 2 | `ReservationHeaderId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | inv.InventoryReservationHeaders.ReservationHeaderId | - | IX | - | NO | Khóa ngoại tham chiếu tới inv.InventoryReservationHeaders.ReservationHeaderId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.ReservationHeaderId, VERIFIED_RUNTIME) |
| 3 | `LineNumber` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ LineNumber của thực thể InventoryReservationLines. | NOT NULL | `1` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.LineNumber, VERIFIED_RUNTIME) |
| 4 | `LocationId` | ReceiptPoRequest.LocationId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | inv.StorageLocations.LocationId | - | - | - | NO | Khóa ngoại tham chiếu tới inv.StorageLocations.LocationId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.LocationId, VERIFIED_RUNTIME) |
| 5 | `VariantSnapshotId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | inv.CatalogVariantSnapshots.VariantSnapshotId | - | - | - | NO | Khóa ngoại tham chiếu tới inv.CatalogVariantSnapshots.VariantSnapshotId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.VariantSnapshotId, VERIFIED_RUNTIME) |
| 6 | `ConversionSnapshotId` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | inv.ProductUnitConversionSnapshots.ConversionSnapshotId | - | - | - | NO | Khóa ngoại tham chiếu tới inv.ProductUnitConversionSnapshots.ConversionSnapshotId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.ConversionSnapshotId, VERIFIED_RUNTIME) |
| 7 | `ProductRef` | ReceiptPoLineRequest.ProductRef | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (ProductRef, không có Foreign Key vật lý). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.ProductRef, VERIFIED_RUNTIME) |
| 8 | `VariantRef` | InventoryBalance.VariantRef | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | IX | - | NO | Mã tham chiếu logic xuyên Microservice (VariantRef, không có Foreign Key vật lý). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.VariantRef, VERIFIED_RUNTIME) |
| 9 | `ProductCodeSnapshot` | Dynamic / SP-mapped | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.ProductCodeSnapshot, VERIFIED_RUNTIME) |
| 10 | `ProductNameSnapshot` | InventoryBalance.ProductNameSnapshot | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `Mẫu InventoryReservationLines` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.ProductNameSnapshot, VERIFIED_RUNTIME) |
| 11 | `VariantCodeSnapshot` | Dynamic / SP-mapped | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.VariantCodeSnapshot, VERIFIED_RUNTIME) |
| 12 | `VariantNameSnapshot` | InventoryBalance.VariantNameSnapshot | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `Mẫu InventoryReservationLines` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.VariantNameSnapshot, VERIFIED_RUNTIME) |
| 13 | `SKUCodeSnapshot` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | Optional | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.SKUCodeSnapshot, VERIFIED_RUNTIME) |
| 14 | `BarcodeSnapshot` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | Optional | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.BarcodeSnapshot, VERIFIED_RUNTIME) |
| 15 | `RequestedUnitRef` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (RequestedUnitRef, không có Foreign Key vật lý). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.RequestedUnitRef, VERIFIED_RUNTIME) |
| 16 | `RequestedUnitCodeSnapshot` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | Optional | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.RequestedUnitCodeSnapshot, VERIFIED_RUNTIME) |
| 17 | `RequestedQty` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RequestedQty của thực thể InventoryReservationLines. | NOT NULL; CHECK ([RequestedQty]>(0)) | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.RequestedQty, VERIFIED_RUNTIME) |
| 18 | `StockUnitRef` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (StockUnitRef, không có Foreign Key vật lý). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.StockUnitRef, VERIFIED_RUNTIME) |
| 19 | `StockUnitCodeSnapshot` | InventoryBalance.StockUnitCodeSnapshot | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.StockUnitCodeSnapshot, VERIFIED_RUNTIME) |
| 20 | `ReservedStockQty` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ReservedStockQty của thực thể InventoryReservationLines. | NOT NULL; CHECK (([ConsumedQty]+[ReleasedQty])<=[ReservedStockQty]); CHECK ([ReservedStockQty]>(0)) | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.ReservedStockQty, VERIFIED_RUNTIME) |
| 21 | `ConversionMultiplyValueSnapshot` | Dynamic / SP-mapped | `decimal?` | `DECIMAL(18,6)` | - | 18 | 6 | YES | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | Optional | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.ConversionMultiplyValueSnapshot, VERIFIED_RUNTIME) |
| 22 | `ConsumedQty` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ConsumedQty của thực thể InventoryReservationLines. | NOT NULL; CHECK ([ConsumedQty]>=(0)); CHECK (([ConsumedQty]+[ReleasedQty])<=[ReservedStockQty]) | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.ConsumedQty, VERIFIED_RUNTIME) |
| 23 | `ReleasedQty` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ReleasedQty của thực thể InventoryReservationLines. | NOT NULL; CHECK (([ConsumedQty]+[ReleasedQty])<=[ReservedStockQty]); CHECK ([ReleasedQty]>=(0)) | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.ReleasedQty, VERIFIED_RUNTIME) |
| 24 | `Status` | Dynamic / SP-mapped | `string` | `VARCHAR(20)` | 20 | - | - | NO | - | - | inv.ReservationStatusLkp.StatusCode | - | IX | - | NO | Khóa ngoại tham chiếu tới inv.ReservationStatusLkp.StatusCode. | NOT NULL | `ACTIVE` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.Status, VERIFIED_RUNTIME) |
| 25 | `ExpiresAtUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ExpiresAtUtc của thực thể InventoryReservationLines. | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.ExpiresAtUtc, VERIFIED_RUNTIME) |
| 26 | `Notes` | CreateStockTransferRequest.Notes | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Notes của thực thể InventoryReservationLines. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.Notes, VERIFIED_RUNTIME) |
| 27 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.CreatedAt, VERIFIED_RUNTIME) |
| 28 | `UpdatedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.InventoryReservationLines.UpdatedAt, VERIFIED_RUNTIME) |

## TBL-INVENTORY-INVENTORYTXNLINES — `inv.InventoryTxnLines`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_InventoryDb` / `inv` / `InventoryTxnLines` |
| Entity Name / Owner Service | `InventoryTxnLine` / `InventoryService` |
| Business Description | Thẻ kho chi tiết (Ledger Lines) ghi nhận số lượng, đơn giá, tồn trước/sau và chi phí bình quân. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `InventoryTxnLineId` · FKs: 7 · UQs: 0 · CHECKs: 3 · Indexes: 3 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `8` |
| DDL / Migration Source Paths | `SQL/Table/InventoryDb_01_Tables.sql:L369` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (43 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `InventoryTxnLineId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng InventoryTxnLines. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.InventoryTxnLineId, VERIFIED_RUNTIME) |
| 2 | `InventoryTxnId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | inv.InventoryTxns.InventoryTxnId | - | IX | - | NO | Khóa ngoại tham chiếu tới inv.InventoryTxns.InventoryTxnId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.InventoryTxnId, VERIFIED_RUNTIME) |
| 3 | `DocumentLineId` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | inv.InventoryDocumentLines.DocumentLineId | - | - | - | NO | Khóa ngoại tham chiếu tới inv.InventoryDocumentLines.DocumentLineId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.DocumentLineId, VERIFIED_RUNTIME) |
| 4 | `LineNumber` | Dynamic / SP-mapped | `int?` | `INT` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LineNumber của thực thể InventoryTxnLines. | Optional | `1` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.LineNumber, VERIFIED_RUNTIME) |
| 5 | `OrganizationId` | ReceiptPoRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | inv.Organizations.OrganizationId | - | - | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.OrganizationId, VERIFIED_RUNTIME) |
| 6 | `WarehouseId` | ReceiptPoRequest.WarehouseId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | inv.Warehouses.WarehouseId | - | IX | - | NO | Khóa ngoại tham chiếu tới inv.Warehouses.WarehouseId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.WarehouseId, VERIFIED_RUNTIME) |
| 7 | `LocationId` | ReceiptPoRequest.LocationId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | inv.StorageLocations.LocationId | - | - | - | NO | Khóa ngoại tham chiếu tới inv.StorageLocations.LocationId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.LocationId, VERIFIED_RUNTIME) |
| 8 | `VariantSnapshotId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | inv.CatalogVariantSnapshots.VariantSnapshotId | - | - | - | NO | Khóa ngoại tham chiếu tới inv.CatalogVariantSnapshots.VariantSnapshotId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.VariantSnapshotId, VERIFIED_RUNTIME) |
| 9 | `ConversionSnapshotId` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | inv.ProductUnitConversionSnapshots.ConversionSnapshotId | - | - | - | NO | Khóa ngoại tham chiếu tới inv.ProductUnitConversionSnapshots.ConversionSnapshotId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.ConversionSnapshotId, VERIFIED_RUNTIME) |
| 10 | `ProductRef` | ReceiptPoLineRequest.ProductRef | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (ProductRef, không có Foreign Key vật lý). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.ProductRef, VERIFIED_RUNTIME) |
| 11 | `VariantRef` | InventoryBalance.VariantRef | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | IX | - | NO | Mã tham chiếu logic xuyên Microservice (VariantRef, không có Foreign Key vật lý). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.VariantRef, VERIFIED_RUNTIME) |
| 12 | `StockUnitRef` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (StockUnitRef, không có Foreign Key vật lý). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.StockUnitRef, VERIFIED_RUNTIME) |
| 13 | `ProductCodeSnapshot` | Dynamic / SP-mapped | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.ProductCodeSnapshot, VERIFIED_RUNTIME) |
| 14 | `ProductNameSnapshot` | InventoryBalance.ProductNameSnapshot | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `Mẫu InventoryTxnLines` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.ProductNameSnapshot, VERIFIED_RUNTIME) |
| 15 | `VariantCodeSnapshot` | Dynamic / SP-mapped | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.VariantCodeSnapshot, VERIFIED_RUNTIME) |
| 16 | `VariantNameSnapshot` | InventoryBalance.VariantNameSnapshot | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `Mẫu InventoryTxnLines` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.VariantNameSnapshot, VERIFIED_RUNTIME) |
| 17 | `SKUCodeSnapshot` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | Optional | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.SKUCodeSnapshot, VERIFIED_RUNTIME) |
| 18 | `BarcodeSnapshot` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | Optional | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.BarcodeSnapshot, VERIFIED_RUNTIME) |
| 19 | `BaseUnitCodeSnapshot` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | Optional | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.BaseUnitCodeSnapshot, VERIFIED_RUNTIME) |
| 20 | `LineUnitRef` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (LineUnitRef, không có Foreign Key vật lý). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.LineUnitRef, VERIFIED_RUNTIME) |
| 21 | `LineUnitCode` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LineUnitCode của thực thể InventoryTxnLines. | Optional | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.LineUnitCode, VERIFIED_RUNTIME) |
| 22 | `LineQty` | ReceiptPoLineRequest.LineQty | `decimal?` | `DECIMAL(18,3)` | - | 18 | 3 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LineQty của thực thể InventoryTxnLines. | Optional | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.LineQty, VERIFIED_RUNTIME) |
| 23 | `StockUnitCodeSnapshot` | InventoryBalance.StockUnitCodeSnapshot | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.StockUnitCodeSnapshot, VERIFIED_RUNTIME) |
| 24 | `StockQty` | Dynamic / SP-mapped | `decimal?` | `DECIMAL(18,3)` | - | 18 | 3 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ StockQty của thực thể InventoryTxnLines. | Optional | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.StockQty, VERIFIED_RUNTIME) |
| 25 | `ConversionMultiplyValueSnapshot` | Dynamic / SP-mapped | `decimal?` | `DECIMAL(18,6)` | - | 18 | 6 | YES | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | Optional | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.ConversionMultiplyValueSnapshot, VERIFIED_RUNTIME) |
| 26 | `BeforeQtyOnHand` | Dynamic / SP-mapped | `decimal?` | `DECIMAL(18,3)` | - | 18 | 3 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ BeforeQtyOnHand của thực thể InventoryTxnLines. | Optional | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.BeforeQtyOnHand, VERIFIED_RUNTIME) |
| 27 | `AfterQtyOnHand` | Dynamic / SP-mapped | `decimal?` | `DECIMAL(18,3)` | - | 18 | 3 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AfterQtyOnHand của thực thể InventoryTxnLines. | Optional | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.AfterQtyOnHand, VERIFIED_RUNTIME) |
| 28 | `BeforeQtyReserved` | Dynamic / SP-mapped | `decimal?` | `DECIMAL(18,3)` | - | 18 | 3 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ BeforeQtyReserved của thực thể InventoryTxnLines. | Optional | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.BeforeQtyReserved, VERIFIED_RUNTIME) |
| 29 | `AfterQtyReserved` | Dynamic / SP-mapped | `decimal?` | `DECIMAL(18,3)` | - | 18 | 3 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AfterQtyReserved của thực thể InventoryTxnLines. | Optional | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.AfterQtyReserved, VERIFIED_RUNTIME) |
| 30 | `QtyIn` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ QtyIn của thực thể InventoryTxnLines. | NOT NULL; CHECK (NOT ([QtyIn]>(0) AND [QtyOut]>(0))); CHECK ([QtyIn]>=(0)) | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.QtyIn, VERIFIED_RUNTIME) |
| 31 | `QtyOut` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ QtyOut của thực thể InventoryTxnLines. | NOT NULL; CHECK (NOT ([QtyIn]>(0) AND [QtyOut]>(0))); CHECK ([QtyOut]>=(0)) | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.QtyOut, VERIFIED_RUNTIME) |
| 32 | `QtyReservedDelta` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ QtyReservedDelta của thực thể InventoryTxnLines. | NOT NULL | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.QtyReservedDelta, VERIFIED_RUNTIME) |
| 33 | `UnitCost` | ReceiptPoLineRequest.UnitCost | `decimal?` | `DECIMAL(18,4)` | - | 18 | 4 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ UnitCost của thực thể InventoryTxnLines. | Optional | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.UnitCost, VERIFIED_RUNTIME) |
| 34 | `ExtendedCost` | Dynamic / SP-mapped | `decimal?` | `DECIMAL(18,4)` | - | 18 | 4 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ExtendedCost của thực thể InventoryTxnLines. | Optional | `10.000` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.ExtendedCost, VERIFIED_RUNTIME) |
| 35 | `CurrencyCode` | Dynamic / SP-mapped | `string?` | `VARCHAR(10)` | 10 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CurrencyCode của thực thể InventoryTxnLines. | Optional | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.CurrencyCode, VERIFIED_RUNTIME) |
| 36 | `BatchNo` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ BatchNo của thực thể InventoryTxnLines. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.BatchNo, VERIFIED_RUNTIME) |
| 37 | `LotNo` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LotNo của thực thể InventoryTxnLines. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.LotNo, VERIFIED_RUNTIME) |
| 38 | `ExpiryDate` | Dynamic / SP-mapped | `DateTime?` | `DATE` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ExpiryDate của thực thể InventoryTxnLines. | Optional | `2026-11-28` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.ExpiryDate, VERIFIED_RUNTIME) |
| 39 | `ReservationLineId` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ReservationLineId của thực thể InventoryTxnLines. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.ReservationLineId, VERIFIED_RUNTIME) |
| 40 | `SourceEventName` | Dynamic / SP-mapped | `string?` | `VARCHAR(200)` | 200 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SourceEventName của thực thể InventoryTxnLines. | Optional | `Mẫu InventoryTxnLines` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.SourceEventName, VERIFIED_RUNTIME) |
| 41 | `IdempotencyKey` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Khóa chống ghi trùng giao dịch khi client retry (Idempotency UUID). | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.IdempotencyKey, VERIFIED_RUNTIME) |
| 42 | `LineNotes` | Dynamic / SP-mapped | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LineNotes của thực thể InventoryTxnLines. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.LineNotes, VERIFIED_RUNTIME) |
| 43 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.InventoryTxnLines.CreatedAt, VERIFIED_RUNTIME) |

## TBL-INVENTORY-INVENTORYTXNS — `inv.InventoryTxns`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_InventoryDb` / `inv` / `InventoryTxns` |
| Entity Name / Owner Service | `InventoryTxn` / `InventoryService` |
| Business Description | Sổ cái giao dịch kho (Header) phản ánh mọi biến động nhập/xuất/chuyển/điều chỉnh. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `InventoryTxnId` · FKs: 5 · UQs: 0 · CHECKs: 0 · Indexes: 3 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedBy, CreatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `9` |
| DDL / Migration Source Paths | `SQL/Table/InventoryDb_01_Tables.sql:L336` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (27 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `InventoryTxnId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng InventoryTxns. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.InventoryTxnId, VERIFIED_RUNTIME) |
| 2 | `TxnCode` | ReceiptPoResponse.TxnCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ TxnCode của thực thể InventoryTxns. | NOT NULL | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.TxnCode, VERIFIED_RUNTIME) |
| 3 | `TxnType` | Dynamic / SP-mapped | `string` | `VARCHAR(30)` | 30 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TxnType của thực thể InventoryTxns. | NOT NULL | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.TxnType, VERIFIED_RUNTIME) |
| 4 | `TxnSubType` | Dynamic / SP-mapped | `string?` | `VARCHAR(30)` | 30 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TxnSubType của thực thể InventoryTxns. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.TxnSubType, VERIFIED_RUNTIME) |
| 5 | `TxnStatus` | Dynamic / SP-mapped | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('POSTED') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TxnStatus của thực thể InventoryTxns. | NOT NULL | `ACTIVE` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.TxnStatus, VERIFIED_RUNTIME) |
| 6 | `ReasonCode` | Dynamic / SP-mapped | `string` | `VARCHAR(30)` | 30 | - | - | NO | - | - | inv.InventoryReasonCodes.ReasonCode | - | - | - | NO | Khóa ngoại tham chiếu tới inv.InventoryReasonCodes.ReasonCode. | NOT NULL | `INV-001` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.ReasonCode, VERIFIED_RUNTIME) |
| 7 | `TxnDateUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ TxnDateUtc của thực thể InventoryTxns. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.TxnDateUtc, VERIFIED_RUNTIME) |
| 8 | `OrganizationId` | ReceiptPoRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | inv.Organizations.OrganizationId | - | - | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.OrganizationId, VERIFIED_RUNTIME) |
| 9 | `SourceWarehouseId` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | inv.Warehouses.WarehouseId | - | - | - | NO | Khóa ngoại tham chiếu tới inv.Warehouses.WarehouseId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.SourceWarehouseId, VERIFIED_RUNTIME) |
| 10 | `TargetWarehouseId` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | inv.Warehouses.WarehouseId | - | - | - | NO | Khóa ngoại tham chiếu tới inv.Warehouses.WarehouseId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.TargetWarehouseId, VERIFIED_RUNTIME) |
| 11 | `BusinessDocType` | Dynamic / SP-mapped | `string?` | `VARCHAR(30)` | 30 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ BusinessDocType của thực thể InventoryTxns. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.BusinessDocType, VERIFIED_RUNTIME) |
| 12 | `BusinessDocNo` | ReceiptPoRequest.BusinessDocNo | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ BusinessDocNo của thực thể InventoryTxns. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.BusinessDocNo, VERIFIED_RUNTIME) |
| 13 | `RefType` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RefType của thực thể InventoryTxns. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.RefType, VERIFIED_RUNTIME) |
| 14 | `RefId` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RefId của thực thể InventoryTxns. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.RefId, VERIFIED_RUNTIME) |
| 15 | `ExternalRefNo` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ExternalRefNo của thực thể InventoryTxns. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.ExternalRefNo, VERIFIED_RUNTIME) |
| 16 | `SourceSystem` | Dynamic / SP-mapped | `string?` | `VARCHAR(30)` | 30 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SourceSystem của thực thể InventoryTxns. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.SourceSystem, VERIFIED_RUNTIME) |
| 17 | `MessageId` | ReserveRequest.MessageId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Định danh duy nhất thông điệp (UUID) dùng chống xử lý lặp (Idempotency Key / Outbox-Inbox). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.MessageId, VERIFIED_RUNTIME) |
| 18 | `CorrelationId` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Mã tương quan truy vết phân tán xuyên Microservices (X-Correlation-Id). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.CorrelationId, VERIFIED_RUNTIME) |
| 19 | `CausationId` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CausationId của thực thể InventoryTxns. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.CausationId, VERIFIED_RUNTIME) |
| 20 | `DocumentId` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | inv.InventoryDocuments.DocumentId | - | - | - | NO | Khóa ngoại tham chiếu tới inv.InventoryDocuments.DocumentId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.DocumentId, VERIFIED_RUNTIME) |
| 21 | `Notes` | CreateStockTransferRequest.Notes | `string?` | `NVARCHAR(1000)` | 1000 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Notes của thực thể InventoryTxns. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.Notes, VERIFIED_RUNTIME) |
| 22 | `CreatedBy` | ReceiptPoRequest.CreatedBy | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.CreatedBy, VERIFIED_RUNTIME) |
| 23 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.CreatedAt, VERIFIED_RUNTIME) |
| 24 | `PostedBy` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PostedBy của thực thể InventoryTxns. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.PostedBy, VERIFIED_RUNTIME) |
| 25 | `PostedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PostedAt của thực thể InventoryTxns. | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.PostedAt, VERIFIED_RUNTIME) |
| 26 | `ApprovedBy` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ApprovedBy của thực thể InventoryTxns. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.ApprovedBy, VERIFIED_RUNTIME) |
| 27 | `ApprovedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ApprovedAt của thực thể InventoryTxns. | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.InventoryTxns.ApprovedAt, VERIFIED_RUNTIME) |

## TBL-INVENTORY-ORGANIZATIONS — `inv.Organizations`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_InventoryDb` / `inv` / `Organizations` |
| Entity Name / Owner Service | `Organization` / `InventoryService` |
| Business Description | Bản sao cục bộ (Replica, 11 dòng) danh sách tổ chức từ Shop_IdentityDb. |
| Data Classification / Aggregate Root | Master Data (Tenant Root) / **Yes** |
| Primary Key / FKs / Indexes | `OrganizationId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedBy, CreatedAt, UpdatedBy, UpdatedAt · Optimistic Lock (ROWVERSION) |
| Contains Sensitive Data / Retention | **Yes** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `11` |
| DDL / Migration Source Paths | `SQL/Table/InventoryDb_01_Tables.sql:L32` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (13 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `OrganizationId` | ReceiptPoRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.Organizations.OrganizationId, VERIFIED_RUNTIME) |
| 2 | `OrganizationCode` | Dynamic / SP-mapped | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ OrganizationCode của thực thể Organizations. | NOT NULL | `ORG-001` | Shop_InventoryDb.sys.columns (inv.Organizations.OrganizationCode, VERIFIED_RUNTIME) |
| 3 | `OrganizationName` | Dynamic / SP-mapped | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ OrganizationName của thực thể Organizations. | NOT NULL | `Mẫu Organizations` | Shop_InventoryDb.sys.columns (inv.Organizations.OrganizationName, VERIFIED_RUNTIME) |
| 4 | `TaxCode` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ TaxCode của thực thể Organizations. | Optional | `ORG-001` | Shop_InventoryDb.sys.columns (inv.Organizations.TaxCode, VERIFIED_RUNTIME) |
| 5 | `AddressLine` | UpsertWarehouseRequest.AddressLine | `string?` | `NVARCHAR(300)` | 300 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ AddressLine của thực thể Organizations. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.Organizations.AddressLine, VERIFIED_RUNTIME) |
| 6 | `PhoneNumber` | UpsertWarehouseRequest.PhoneNumber | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ PhoneNumber của thực thể Organizations. | Optional | `0900-000-001` | Shop_InventoryDb.sys.columns (inv.Organizations.PhoneNumber, VERIFIED_RUNTIME) |
| 7 | `EmailAddress` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ EmailAddress của thực thể Organizations. | Optional | `user.sample@example.local` | Shop_InventoryDb.sys.columns (inv.Organizations.EmailAddress, VERIFIED_RUNTIME) |
| 8 | `IsActive` | UpsertWarehouseRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_InventoryDb.sys.columns (inv.Organizations.IsActive, VERIFIED_RUNTIME) |
| 9 | `CreatedBy` | ReceiptPoRequest.CreatedBy | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.Organizations.CreatedBy, VERIFIED_RUNTIME) |
| 10 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.Organizations.CreatedAt, VERIFIED_RUNTIME) |
| 11 | `UpdatedBy` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.Organizations.UpdatedBy, VERIFIED_RUNTIME) |
| 12 | `UpdatedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.Organizations.UpdatedAt, VERIFIED_RUNTIME) |
| 13 | `RowVer` | Dynamic / SP-mapped | `byte[]` | `ROWVERSION (BINARY(8))` | - | - | - | NO | - | - | - | - | - | ROWVERSION/CONCURRENCY_TOKEN | NO | Concurrency Token do SQL Server tự động sinh (Optimistic Concurrency Control). | NOT NULL | `0x00000000000007D1` | Shop_InventoryDb.sys.columns (inv.Organizations.RowVer, VERIFIED_RUNTIME) |

## TBL-INVENTORY-PRODUCTUNITCONVERSIONSNAPSHOTS — `inv.ProductUnitConversionSnapshots`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_InventoryDb` / `inv` / `ProductUnitConversionSnapshots` |
| Entity Name / Owner Service | `ProductUnitConversionSnapshot` / `InventoryService` |
| Business Description | Bản sao cục bộ bảng quy đổi đơn vị tính từ Shop_CatalogDb. |
| Data Classification / Aggregate Root | Read Model / Replica Data / **No** |
| Primary Key / FKs / Indexes | `ConversionSnapshotId` · FKs: 1 · UQs: 0 · CHECKs: 2 · Indexes: 4 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAt, UpdatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `10` |
| DDL / Migration Source Paths | `SQL/Table/InventoryDb_01_Tables.sql:L178` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (16 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `ConversionSnapshotId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng ProductUnitConversionSnapshots. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.ProductUnitConversionSnapshots.ConversionSnapshotId, VERIFIED_RUNTIME) |
| 2 | `ProductId` | CatalogSnapshotSyncRequest.ProductId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ ProductId của thực thể ProductUnitConversionSnapshots. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.ProductUnitConversionSnapshots.ProductId, VERIFIED_RUNTIME) |
| 3 | `VariantSnapshotId` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | inv.CatalogVariantSnapshots.VariantSnapshotId | - | IX | - | NO | Khóa ngoại tham chiếu tới inv.CatalogVariantSnapshots.VariantSnapshotId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.ProductUnitConversionSnapshots.VariantSnapshotId, VERIFIED_RUNTIME) |
| 4 | `FromUnitRef` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | IX | - | NO | Mã tham chiếu logic xuyên Microservice (FromUnitRef, không có Foreign Key vật lý). | NOT NULL; CHECK ([FromUnitRef]<>[ToUnitRef]) | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.ProductUnitConversionSnapshots.FromUnitRef, VERIFIED_RUNTIME) |
| 5 | `ToUnitRef` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | IX | - | NO | Mã tham chiếu logic xuyên Microservice (ToUnitRef, không có Foreign Key vật lý). | NOT NULL; CHECK ([FromUnitRef]<>[ToUnitRef]) | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.ProductUnitConversionSnapshots.ToUnitRef, VERIFIED_RUNTIME) |
| 6 | `FromUnitCodeSnapshot` | Dynamic / SP-mapped | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `PRO-001` | Shop_InventoryDb.sys.columns (inv.ProductUnitConversionSnapshots.FromUnitCodeSnapshot, VERIFIED_RUNTIME) |
| 7 | `ToUnitCodeSnapshot` | Dynamic / SP-mapped | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `PRO-001` | Shop_InventoryDb.sys.columns (inv.ProductUnitConversionSnapshots.ToUnitCodeSnapshot, VERIFIED_RUNTIME) |
| 8 | `MultiplyValue` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,6)` | - | 18 | 6 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ MultiplyValue của thực thể ProductUnitConversionSnapshots. | NOT NULL; CHECK ([MultiplyValue]>(0)) | `10.000` | Shop_InventoryDb.sys.columns (inv.ProductUnitConversionSnapshots.MultiplyValue, VERIFIED_RUNTIME) |
| 9 | `IsBaseConversion` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsBaseConversion của thực thể ProductUnitConversionSnapshots. | NOT NULL | `0 (false)` | Shop_InventoryDb.sys.columns (inv.ProductUnitConversionSnapshots.IsBaseConversion, VERIFIED_RUNTIME) |
| 10 | `EffectiveFrom` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ EffectiveFrom của thực thể ProductUnitConversionSnapshots. | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.ProductUnitConversionSnapshots.EffectiveFrom, VERIFIED_RUNTIME) |
| 11 | `EffectiveTo` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ EffectiveTo của thực thể ProductUnitConversionSnapshots. | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.ProductUnitConversionSnapshots.EffectiveTo, VERIFIED_RUNTIME) |
| 12 | `Notes` | CreateStockTransferRequest.Notes | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Notes của thực thể ProductUnitConversionSnapshots. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.ProductUnitConversionSnapshots.Notes, VERIFIED_RUNTIME) |
| 13 | `IsActive` | UpsertWarehouseRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_InventoryDb.sys.columns (inv.ProductUnitConversionSnapshots.IsActive, VERIFIED_RUNTIME) |
| 14 | `LastSyncedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (getdate()) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LastSyncedAt của thực thể ProductUnitConversionSnapshots. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.ProductUnitConversionSnapshots.LastSyncedAt, VERIFIED_RUNTIME) |
| 15 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.ProductUnitConversionSnapshots.CreatedAt, VERIFIED_RUNTIME) |
| 16 | `UpdatedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.ProductUnitConversionSnapshots.UpdatedAt, VERIFIED_RUNTIME) |

## TBL-INVENTORY-RESERVATIONSTATUSLKP — `inv.ReservationStatusLkp`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_InventoryDb` / `inv` / `ReservationStatusLkp` |
| Entity Name / Owner Service | `ReservationStatusLkp` / `InventoryService` |
| Business Description | Bảng dữ liệu nghiệp vụ inv.ReservationStatusLkp thuộc InventoryService (Shop_InventoryDb). |
| Data Classification / Aggregate Root | Reference Data (Lookup) / **No** |
| Primary Key / FKs / Indexes | `StatusCode` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `6` |
| DDL / Migration Source Paths | `SQL/Table/InventoryDb_01_Tables.sql:L110` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (3 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `StatusCode` | Dynamic / SP-mapped | `string` | `VARCHAR(20)` | 20 | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng ReservationStatusLkp. | NOT NULL; PK | `ACTIVE` | Shop_InventoryDb.sys.columns (inv.ReservationStatusLkp.StatusCode, VERIFIED_RUNTIME) |
| 2 | `StatusName` | Dynamic / SP-mapped | `string` | `NVARCHAR(100)` | 100 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ StatusName của thực thể ReservationStatusLkp. | NOT NULL | `ACTIVE` | Shop_InventoryDb.sys.columns (inv.ReservationStatusLkp.StatusName, VERIFIED_RUNTIME) |
| 3 | `IsFinal` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsFinal của thực thể ReservationStatusLkp. | NOT NULL | `0 (false)` | Shop_InventoryDb.sys.columns (inv.ReservationStatusLkp.IsFinal, VERIFIED_RUNTIME) |

## TBL-INVENTORY-SERIALITEMS — `inv.SerialItems`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_InventoryDb` / `inv` / `SerialItems` |
| Entity Name / Owner Service | `SerialItem` / `InventoryService` |
| Business Description | Theo dõi từng đơn vị hàng hóa theo Serial/IMEI (ngành Mobile, PC, Điện máy) kèm trạng thái IN_STOCK/SOLD/WARRANTY. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `SerialItemId` · FKs: 0 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc, UpdatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **Yes** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `3` |
| DDL / Migration Source Paths | `SQL/Table/04_V4_Workflows_Serial_Fefo_Reports.sql:L156` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (16 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `SerialItemId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng SerialItems. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.SerialItems.SerialItemId, VERIFIED_RUNTIME) |
| 2 | `OrganizationId` | ReceiptPoRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.SerialItems.OrganizationId, VERIFIED_RUNTIME) |
| 3 | `WarehouseId` | ReceiptPoRequest.WarehouseId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ WarehouseId của thực thể SerialItems. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.SerialItems.WarehouseId, VERIFIED_RUNTIME) |
| 4 | `VariantRef` | InventoryBalance.VariantRef | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (VariantRef, không có Foreign Key vật lý). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.SerialItems.VariantRef, VERIFIED_RUNTIME) |
| 5 | `SkuCode` | InventoryBalance.SkuCode | `string` | `VARCHAR(80)` | 80 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SkuCode của thực thể SerialItems. | NOT NULL | `SER-001` | Shop_InventoryDb.sys.columns (inv.SerialItems.SkuCode, VERIFIED_RUNTIME) |
| 6 | `ProductName` | RegisterSerialRequest.ProductName | `string` | `NVARCHAR(255)` | 255 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ProductName của thực thể SerialItems. | NOT NULL | `Mẫu SerialItems` | Shop_InventoryDb.sys.columns (inv.SerialItems.ProductName, VERIFIED_RUNTIME) |
| 7 | `SerialNo` | RegisterSerialRequest.SerialNo | `string` | `VARCHAR(100)` | 100 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ SerialNo của thực thể SerialItems. | NOT NULL; UNIQUE | `sample_value` | Shop_InventoryDb.sys.columns (inv.SerialItems.SerialNo, VERIFIED_RUNTIME) |
| 8 | `SerialStatus` | Dynamic / SP-mapped | `string` | `VARCHAR(25)` | 25 | - | - | NO | ('IN_STOCK') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SerialStatus của thực thể SerialItems. | NOT NULL | `ACTIVE` | Shop_InventoryDb.sys.columns (inv.SerialItems.SerialStatus, VERIFIED_RUNTIME) |
| 9 | `ReceiptDocNo` | RegisterSerialRequest.ReceiptDocNo | `string?` | `VARCHAR(60)` | 60 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ReceiptDocNo của thực thể SerialItems. | Optional | `127.0.0.1` | Shop_InventoryDb.sys.columns (inv.SerialItems.ReceiptDocNo, VERIFIED_RUNTIME) |
| 10 | `OrderNo` | AssignSerialRequest.OrderNo | `string?` | `VARCHAR(60)` | 60 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ OrderNo của thực thể SerialItems. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.SerialItems.OrderNo, VERIFIED_RUNTIME) |
| 11 | `CustomerName` | AssignSerialRequest.CustomerName | `string?` | `NVARCHAR(200)` | 200 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ CustomerName của thực thể SerialItems. | Optional | `Mẫu SerialItems` | Shop_InventoryDb.sys.columns (inv.SerialItems.CustomerName, VERIFIED_RUNTIME) |
| 12 | `WarrantyMonths` | RegisterSerialRequest.WarrantyMonths | `int` | `INT` | - | - | - | NO | ((12)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ WarrantyMonths của thực thể SerialItems. | NOT NULL | `1` | Shop_InventoryDb.sys.columns (inv.SerialItems.WarrantyMonths, VERIFIED_RUNTIME) |
| 13 | `WarrantyStartUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ WarrantyStartUtc của thực thể SerialItems. | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.SerialItems.WarrantyStartUtc, VERIFIED_RUNTIME) |
| 14 | `WarrantyExpiryUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ WarrantyExpiryUtc của thực thể SerialItems. | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.SerialItems.WarrantyExpiryUtc, VERIFIED_RUNTIME) |
| 15 | `CreatedAtUtc` | InventoryTxn.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.SerialItems.CreatedAtUtc, VERIFIED_RUNTIME) |
| 16 | `UpdatedAtUtc` | InventoryBalance.UpdatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.SerialItems.UpdatedAtUtc, VERIFIED_RUNTIME) |

## TBL-INVENTORY-STOCKADJUSTMENTS — `inv.StockAdjustments`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_InventoryDb` / `inv` / `StockAdjustments` |
| Entity Name / Owner Service | `StockAdjustment` / `InventoryService` |
| Business Description | Chứng từ điều chỉnh tăng/giảm tồn kho sau kiểm kê hoặc hao hụt. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `AdjustmentId` · FKs: 0 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedBy, CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `0` |
| DDL / Migration Source Paths | `SQL/Table/04_V4_Workflows_Serial_Fefo_Reports.sql:L134` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (14 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `AdjustmentId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng StockAdjustments. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.StockAdjustments.AdjustmentId, VERIFIED_RUNTIME) |
| 2 | `AdjustmentNo` | Dynamic / SP-mapped | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ AdjustmentNo của thực thể StockAdjustments. | NOT NULL; UNIQUE | `sample_value` | Shop_InventoryDb.sys.columns (inv.StockAdjustments.AdjustmentNo, VERIFIED_RUNTIME) |
| 3 | `OrganizationId` | ReceiptPoRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.StockAdjustments.OrganizationId, VERIFIED_RUNTIME) |
| 4 | `WarehouseId` | ReceiptPoRequest.WarehouseId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ WarehouseId của thực thể StockAdjustments. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.StockAdjustments.WarehouseId, VERIFIED_RUNTIME) |
| 5 | `VariantRef` | InventoryBalance.VariantRef | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (VariantRef, không có Foreign Key vật lý). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.StockAdjustments.VariantRef, VERIFIED_RUNTIME) |
| 6 | `SkuCode` | InventoryBalance.SkuCode | `string` | `VARCHAR(80)` | 80 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SkuCode của thực thể StockAdjustments. | NOT NULL | `STO-001` | Shop_InventoryDb.sys.columns (inv.StockAdjustments.SkuCode, VERIFIED_RUNTIME) |
| 7 | `ProductName` | RegisterSerialRequest.ProductName | `string` | `NVARCHAR(255)` | 255 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ProductName của thực thể StockAdjustments. | NOT NULL | `Mẫu StockAdjustments` | Shop_InventoryDb.sys.columns (inv.StockAdjustments.ProductName, VERIFIED_RUNTIME) |
| 8 | `SystemQty` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SystemQty của thực thể StockAdjustments. | NOT NULL | `10.000` | Shop_InventoryDb.sys.columns (inv.StockAdjustments.SystemQty, VERIFIED_RUNTIME) |
| 9 | `CountedQty` | CreateStockAdjustmentRequest.CountedQty | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CountedQty của thực thể StockAdjustments. | NOT NULL | `10.000` | Shop_InventoryDb.sys.columns (inv.StockAdjustments.CountedQty, VERIFIED_RUNTIME) |
| 10 | `DiffQty` | Dynamic / SP-mapped | `decimal?` | `DECIMAL(19,3)` | - | 19 | 3 | YES | - | - | - | - | - | COMPUTED(([CountedQty]-[SystemQty])) | NO | Cột tính toán tự động (Computed Column): ([CountedQty]-[SystemQty]). | Optional | `10.000` | Shop_InventoryDb.sys.columns (inv.StockAdjustments.DiffQty, VERIFIED_RUNTIME) |
| 11 | `Reason` | ReturnRestockRequest.Reason | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Reason của thực thể StockAdjustments. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.StockAdjustments.Reason, VERIFIED_RUNTIME) |
| 12 | `Status` | Dynamic / SP-mapped | `string` | `VARCHAR(25)` | 25 | - | - | NO | ('POSTED') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Status của thực thể StockAdjustments. | NOT NULL | `ACTIVE` | Shop_InventoryDb.sys.columns (inv.StockAdjustments.Status, VERIFIED_RUNTIME) |
| 13 | `CreatedBy` | ReceiptPoRequest.CreatedBy | `string` | `VARCHAR(100)` | 100 | - | - | NO | ('system') | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | NOT NULL | `sample_value` | Shop_InventoryDb.sys.columns (inv.StockAdjustments.CreatedBy, VERIFIED_RUNTIME) |
| 14 | `CreatedAtUtc` | InventoryTxn.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.StockAdjustments.CreatedAtUtc, VERIFIED_RUNTIME) |

## TBL-INVENTORY-STOCKTAKEHEADERS — `inv.StocktakeHeaders`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_InventoryDb` / `inv` / `StocktakeHeaders` |
| Entity Name / Owner Service | `StocktakeHeader` / `InventoryService` |
| Business Description | Phiếu kiểm kê tồn kho thực tế (Header). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `StocktakeHeaderId` · FKs: 2 · UQs: 0 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedBy, CreatedAt, UpdatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `3` |
| DDL / Migration Source Paths | `SQL/Table/InventoryDb_01_Tables.sql:L478` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (14 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `StocktakeHeaderId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng StocktakeHeaders. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.StocktakeHeaders.StocktakeHeaderId, VERIFIED_RUNTIME) |
| 2 | `StocktakeCode` | Dynamic / SP-mapped | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ StocktakeCode của thực thể StocktakeHeaders. | NOT NULL | `STO-001` | Shop_InventoryDb.sys.columns (inv.StocktakeHeaders.StocktakeCode, VERIFIED_RUNTIME) |
| 3 | `OrganizationId` | ReceiptPoRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | inv.Organizations.OrganizationId | - | - | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.StocktakeHeaders.OrganizationId, VERIFIED_RUNTIME) |
| 4 | `WarehouseId` | ReceiptPoRequest.WarehouseId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | inv.Warehouses.WarehouseId | - | - | - | NO | Khóa ngoại tham chiếu tới inv.Warehouses.WarehouseId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.StocktakeHeaders.WarehouseId, VERIFIED_RUNTIME) |
| 5 | `StocktakeDateUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ StocktakeDateUtc của thực thể StocktakeHeaders. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.StocktakeHeaders.StocktakeDateUtc, VERIFIED_RUNTIME) |
| 6 | `Status` | Dynamic / SP-mapped | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('DRAFT') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Status của thực thể StocktakeHeaders. | NOT NULL | `ACTIVE` | Shop_InventoryDb.sys.columns (inv.StocktakeHeaders.Status, VERIFIED_RUNTIME) |
| 7 | `Notes` | CreateStockTransferRequest.Notes | `string?` | `NVARCHAR(1000)` | 1000 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Notes của thực thể StocktakeHeaders. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.StocktakeHeaders.Notes, VERIFIED_RUNTIME) |
| 8 | `Counter1` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Counter1 của thực thể StocktakeHeaders. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.StocktakeHeaders.Counter1, VERIFIED_RUNTIME) |
| 9 | `Counter2` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Counter2 của thực thể StocktakeHeaders. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.StocktakeHeaders.Counter2, VERIFIED_RUNTIME) |
| 10 | `ApprovedBy` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ApprovedBy của thực thể StocktakeHeaders. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.StocktakeHeaders.ApprovedBy, VERIFIED_RUNTIME) |
| 11 | `ApprovedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ApprovedAt của thực thể StocktakeHeaders. | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.StocktakeHeaders.ApprovedAt, VERIFIED_RUNTIME) |
| 12 | `CreatedBy` | ReceiptPoRequest.CreatedBy | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.StocktakeHeaders.CreatedBy, VERIFIED_RUNTIME) |
| 13 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.StocktakeHeaders.CreatedAt, VERIFIED_RUNTIME) |
| 14 | `UpdatedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.StocktakeHeaders.UpdatedAt, VERIFIED_RUNTIME) |

## TBL-INVENTORY-STOCKTAKELINES — `inv.StocktakeLines`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_InventoryDb` / `inv` / `StocktakeLines` |
| Entity Name / Owner Service | `StocktakeLine` / `InventoryService` |
| Business Description | Chi tiết chênh lệch kiểm kê theo biến thể. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `StocktakeLineId` · FKs: 5 · UQs: 0 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `3` |
| DDL / Migration Source Paths | `SQL/Table/InventoryDb_01_Tables.sql:L498` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (23 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `StocktakeLineId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng StocktakeLines. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.StocktakeLines.StocktakeLineId, VERIFIED_RUNTIME) |
| 2 | `StocktakeHeaderId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | inv.StocktakeHeaders.StocktakeHeaderId | - | IX | - | NO | Khóa ngoại tham chiếu tới inv.StocktakeHeaders.StocktakeHeaderId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.StocktakeLines.StocktakeHeaderId, VERIFIED_RUNTIME) |
| 3 | `LineNumber` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ LineNumber của thực thể StocktakeLines. | NOT NULL | `1` | Shop_InventoryDb.sys.columns (inv.StocktakeLines.LineNumber, VERIFIED_RUNTIME) |
| 4 | `OrganizationId` | ReceiptPoRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | inv.Organizations.OrganizationId | - | - | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.StocktakeLines.OrganizationId, VERIFIED_RUNTIME) |
| 5 | `WarehouseId` | ReceiptPoRequest.WarehouseId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | inv.Warehouses.WarehouseId | - | - | - | NO | Khóa ngoại tham chiếu tới inv.Warehouses.WarehouseId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.StocktakeLines.WarehouseId, VERIFIED_RUNTIME) |
| 6 | `LocationId` | ReceiptPoRequest.LocationId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | inv.StorageLocations.LocationId | - | - | - | NO | Khóa ngoại tham chiếu tới inv.StorageLocations.LocationId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.StocktakeLines.LocationId, VERIFIED_RUNTIME) |
| 7 | `VariantSnapshotId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | inv.CatalogVariantSnapshots.VariantSnapshotId | - | - | - | NO | Khóa ngoại tham chiếu tới inv.CatalogVariantSnapshots.VariantSnapshotId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.StocktakeLines.VariantSnapshotId, VERIFIED_RUNTIME) |
| 8 | `ProductRef` | ReceiptPoLineRequest.ProductRef | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (ProductRef, không có Foreign Key vật lý). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.StocktakeLines.ProductRef, VERIFIED_RUNTIME) |
| 9 | `VariantRef` | InventoryBalance.VariantRef | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (VariantRef, không có Foreign Key vật lý). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.StocktakeLines.VariantRef, VERIFIED_RUNTIME) |
| 10 | `StockUnitRef` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (StockUnitRef, không có Foreign Key vật lý). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.StocktakeLines.StockUnitRef, VERIFIED_RUNTIME) |
| 11 | `ProductCodeSnapshot` | Dynamic / SP-mapped | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `STO-001` | Shop_InventoryDb.sys.columns (inv.StocktakeLines.ProductCodeSnapshot, VERIFIED_RUNTIME) |
| 12 | `ProductNameSnapshot` | InventoryBalance.ProductNameSnapshot | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `Mẫu StocktakeLines` | Shop_InventoryDb.sys.columns (inv.StocktakeLines.ProductNameSnapshot, VERIFIED_RUNTIME) |
| 13 | `VariantCodeSnapshot` | Dynamic / SP-mapped | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `STO-001` | Shop_InventoryDb.sys.columns (inv.StocktakeLines.VariantCodeSnapshot, VERIFIED_RUNTIME) |
| 14 | `VariantNameSnapshot` | InventoryBalance.VariantNameSnapshot | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `Mẫu StocktakeLines` | Shop_InventoryDb.sys.columns (inv.StocktakeLines.VariantNameSnapshot, VERIFIED_RUNTIME) |
| 15 | `SKUCodeSnapshot` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | Optional | `STO-001` | Shop_InventoryDb.sys.columns (inv.StocktakeLines.SKUCodeSnapshot, VERIFIED_RUNTIME) |
| 16 | `BarcodeSnapshot` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | Optional | `STO-001` | Shop_InventoryDb.sys.columns (inv.StocktakeLines.BarcodeSnapshot, VERIFIED_RUNTIME) |
| 17 | `StockUnitCodeSnapshot` | InventoryBalance.StockUnitCodeSnapshot | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `STO-001` | Shop_InventoryDb.sys.columns (inv.StocktakeLines.StockUnitCodeSnapshot, VERIFIED_RUNTIME) |
| 18 | `SystemQty` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SystemQty của thực thể StocktakeLines. | NOT NULL | `10.000` | Shop_InventoryDb.sys.columns (inv.StocktakeLines.SystemQty, VERIFIED_RUNTIME) |
| 19 | `CountedQty` | CreateStockAdjustmentRequest.CountedQty | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CountedQty của thực thể StocktakeLines. | NOT NULL | `10.000` | Shop_InventoryDb.sys.columns (inv.StocktakeLines.CountedQty, VERIFIED_RUNTIME) |
| 20 | `DifferenceQty` | Dynamic / SP-mapped | `decimal?` | `DECIMAL(19,3)` | - | 19 | 3 | YES | - | - | - | - | - | COMPUTED(([CountedQty]-[SystemQty])) | NO | Cột tính toán tự động (Computed Column): ([CountedQty]-[SystemQty]). | Optional | `10.000` | Shop_InventoryDb.sys.columns (inv.StocktakeLines.DifferenceQty, VERIFIED_RUNTIME) |
| 21 | `VarianceReasonCode` | Dynamic / SP-mapped | `string?` | `VARCHAR(30)` | 30 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ VarianceReasonCode của thực thể StocktakeLines. | Optional | `STO-001` | Shop_InventoryDb.sys.columns (inv.StocktakeLines.VarianceReasonCode, VERIFIED_RUNTIME) |
| 22 | `Notes` | CreateStockTransferRequest.Notes | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Notes của thực thể StocktakeLines. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.StocktakeLines.Notes, VERIFIED_RUNTIME) |
| 23 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.StocktakeLines.CreatedAt, VERIFIED_RUNTIME) |

## TBL-INVENTORY-STOCKTRANSFERS — `inv.StockTransfers`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_InventoryDb` / `inv` / `StockTransfers` |
| Entity Name / Owner Service | `StockTransfer` / `InventoryService` |
| Business Description | Chứng từ điều chuyển tồn kho giữa các kho nội bộ (2 bước: Transfer-Out -> Transfer-In). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `TransferId` · FKs: 0 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedBy, CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `0` |
| DDL / Migration Source Paths | `SQL/Table/04_V4_Workflows_Serial_Fefo_Reports.sql:L112` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (14 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `TransferId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng StockTransfers. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.StockTransfers.TransferId, VERIFIED_RUNTIME) |
| 2 | `TransferNo` | Dynamic / SP-mapped | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ TransferNo của thực thể StockTransfers. | NOT NULL; UNIQUE | `sample_value` | Shop_InventoryDb.sys.columns (inv.StockTransfers.TransferNo, VERIFIED_RUNTIME) |
| 3 | `OrganizationId` | ReceiptPoRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.StockTransfers.OrganizationId, VERIFIED_RUNTIME) |
| 4 | `FromWarehouseId` | CreateStockTransferRequest.FromWarehouseId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ FromWarehouseId của thực thể StockTransfers. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.StockTransfers.FromWarehouseId, VERIFIED_RUNTIME) |
| 5 | `ToWarehouseId` | CreateStockTransferRequest.ToWarehouseId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ToWarehouseId của thực thể StockTransfers. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.StockTransfers.ToWarehouseId, VERIFIED_RUNTIME) |
| 6 | `VariantRef` | InventoryBalance.VariantRef | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (VariantRef, không có Foreign Key vật lý). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.StockTransfers.VariantRef, VERIFIED_RUNTIME) |
| 7 | `SkuCode` | InventoryBalance.SkuCode | `string` | `VARCHAR(80)` | 80 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SkuCode của thực thể StockTransfers. | NOT NULL | `STO-001` | Shop_InventoryDb.sys.columns (inv.StockTransfers.SkuCode, VERIFIED_RUNTIME) |
| 8 | `ProductName` | RegisterSerialRequest.ProductName | `string` | `NVARCHAR(255)` | 255 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ProductName của thực thể StockTransfers. | NOT NULL | `Mẫu StockTransfers` | Shop_InventoryDb.sys.columns (inv.StockTransfers.ProductName, VERIFIED_RUNTIME) |
| 9 | `Qty` | ReserveRequest.Qty | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Qty của thực thể StockTransfers. | NOT NULL | `10.000` | Shop_InventoryDb.sys.columns (inv.StockTransfers.Qty, VERIFIED_RUNTIME) |
| 10 | `TransferStatus` | Dynamic / SP-mapped | `string` | `VARCHAR(25)` | 25 | - | - | NO | ('IN_TRANSIT') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TransferStatus của thực thể StockTransfers. | NOT NULL | `ACTIVE` | Shop_InventoryDb.sys.columns (inv.StockTransfers.TransferStatus, VERIFIED_RUNTIME) |
| 11 | `Notes` | CreateStockTransferRequest.Notes | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Notes của thực thể StockTransfers. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.StockTransfers.Notes, VERIFIED_RUNTIME) |
| 12 | `CreatedBy` | ReceiptPoRequest.CreatedBy | `string` | `VARCHAR(100)` | 100 | - | - | NO | ('system') | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | NOT NULL | `sample_value` | Shop_InventoryDb.sys.columns (inv.StockTransfers.CreatedBy, VERIFIED_RUNTIME) |
| 13 | `CreatedAtUtc` | InventoryTxn.CreatedAtUtc | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.StockTransfers.CreatedAtUtc, VERIFIED_RUNTIME) |
| 14 | `CompletedAtUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CompletedAtUtc của thực thể StockTransfers. | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.StockTransfers.CompletedAtUtc, VERIFIED_RUNTIME) |

## TBL-INVENTORY-STORAGELOCATIONS — `inv.StorageLocations`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_InventoryDb` / `inv` / `StorageLocations` |
| Entity Name / Owner Service | `StorageLocation` / `InventoryService` |
| Business Description | Vị trí/kệ lưu trữ chi tiết bên trong từng kho hàng. |
| Data Classification / Aggregate Root | Master Data / **No** |
| Primary Key / FKs / Indexes | `LocationId` · FKs: 2 · UQs: 0 · CHECKs: 0 · Indexes: 3 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedBy, CreatedAt, UpdatedBy, UpdatedAt · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `16` |
| DDL / Migration Source Paths | `SQL/Table/InventoryDb_01_Tables.sql:L72` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (15 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `LocationId` | ReceiptPoRequest.LocationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng StorageLocations. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.StorageLocations.LocationId, VERIFIED_RUNTIME) |
| 2 | `WarehouseId` | ReceiptPoRequest.WarehouseId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | inv.Warehouses.WarehouseId | - | IX | - | NO | Khóa ngoại tham chiếu tới inv.Warehouses.WarehouseId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.StorageLocations.WarehouseId, VERIFIED_RUNTIME) |
| 3 | `LocationCode` | InventoryBalance.LocationCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ LocationCode của thực thể StorageLocations. | NOT NULL | `STO-001` | Shop_InventoryDb.sys.columns (inv.StorageLocations.LocationCode, VERIFIED_RUNTIME) |
| 4 | `LocationName` | Dynamic / SP-mapped | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LocationName của thực thể StorageLocations. | NOT NULL | `Mẫu StorageLocations` | Shop_InventoryDb.sys.columns (inv.StorageLocations.LocationName, VERIFIED_RUNTIME) |
| 5 | `LocationType` | Dynamic / SP-mapped | `string` | `VARCHAR(30)` | 30 | - | - | NO | ('SHELF') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LocationType của thực thể StorageLocations. | NOT NULL | `sample_value` | Shop_InventoryDb.sys.columns (inv.StorageLocations.LocationType, VERIFIED_RUNTIME) |
| 6 | `ParentLocationId` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | inv.StorageLocations.LocationId | - | - | - | NO | Khóa ngoại tham chiếu tới inv.StorageLocations.LocationId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.StorageLocations.ParentLocationId, VERIFIED_RUNTIME) |
| 7 | `SequenceNo` | Dynamic / SP-mapped | `int?` | `INT` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SequenceNo của thực thể StorageLocations. | Optional | `1` | Shop_InventoryDb.sys.columns (inv.StorageLocations.SequenceNo, VERIFIED_RUNTIME) |
| 8 | `IsPickable` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsPickable của thực thể StorageLocations. | NOT NULL | `0 (false)` | Shop_InventoryDb.sys.columns (inv.StorageLocations.IsPickable, VERIFIED_RUNTIME) |
| 9 | `IsSellable` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsSellable của thực thể StorageLocations. | NOT NULL | `1 (true)` | Shop_InventoryDb.sys.columns (inv.StorageLocations.IsSellable, VERIFIED_RUNTIME) |
| 10 | `IsQuarantine` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsQuarantine của thực thể StorageLocations. | NOT NULL | `0 (false)` | Shop_InventoryDb.sys.columns (inv.StorageLocations.IsQuarantine, VERIFIED_RUNTIME) |
| 11 | `IsActive` | UpsertWarehouseRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_InventoryDb.sys.columns (inv.StorageLocations.IsActive, VERIFIED_RUNTIME) |
| 12 | `CreatedBy` | ReceiptPoRequest.CreatedBy | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.StorageLocations.CreatedBy, VERIFIED_RUNTIME) |
| 13 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.StorageLocations.CreatedAt, VERIFIED_RUNTIME) |
| 14 | `UpdatedBy` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.StorageLocations.UpdatedBy, VERIFIED_RUNTIME) |
| 15 | `UpdatedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.StorageLocations.UpdatedAt, VERIFIED_RUNTIME) |

## TBL-INVENTORY-WAREHOUSES — `inv.Warehouses`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_InventoryDb` / `inv` / `Warehouses` |
| Entity Name / Owner Service | `Warehouse` / `InventoryService` |
| Business Description | Danh mục kho hàng thuộc từng tổ chức, hỗ trợ cấu hình AllowNegativeStock. |
| Data Classification / Aggregate Root | Master Data / **Yes** |
| Primary Key / FKs / Indexes | `WarehouseId` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 3 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedBy, CreatedAt, UpdatedBy, UpdatedAt · Optimistic Lock (ROWVERSION) |
| Contains Sensitive Data / Retention | **Yes** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `13` |
| DDL / Migration Source Paths | `SQL/Table/13_V6_MasterData_Business_Enrichment.sql:L931`, `SQL/Table/InventoryDb_01_Tables.sql:L51` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (16 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `WarehouseId` | ReceiptPoRequest.WarehouseId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng Warehouses. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.Warehouses.WarehouseId, VERIFIED_RUNTIME) |
| 2 | `OrganizationId` | ReceiptPoRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | inv.Organizations.OrganizationId | - | IX | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (inv.Warehouses.OrganizationId, VERIFIED_RUNTIME) |
| 3 | `WarehouseCode` | UpsertWarehouseRequest.WarehouseCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ WarehouseCode của thực thể Warehouses. | NOT NULL | `WAR-001` | Shop_InventoryDb.sys.columns (inv.Warehouses.WarehouseCode, VERIFIED_RUNTIME) |
| 4 | `WarehouseName` | InventoryBalance.WarehouseName | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ WarehouseName của thực thể Warehouses. | NOT NULL | `Mẫu Warehouses` | Shop_InventoryDb.sys.columns (inv.Warehouses.WarehouseName, VERIFIED_RUNTIME) |
| 5 | `WarehouseType` | UpsertWarehouseRequest.WarehouseType | `string` | `VARCHAR(30)` | 30 | - | - | NO | ('STORE') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ WarehouseType của thực thể Warehouses. | NOT NULL | `sample_value` | Shop_InventoryDb.sys.columns (inv.Warehouses.WarehouseType, VERIFIED_RUNTIME) |
| 6 | `AddressLine` | UpsertWarehouseRequest.AddressLine | `string?` | `NVARCHAR(300)` | 300 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ AddressLine của thực thể Warehouses. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.Warehouses.AddressLine, VERIFIED_RUNTIME) |
| 7 | `ContactName` | UpsertWarehouseRequest.ContactName | `string?` | `NVARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ ContactName của thực thể Warehouses. | Optional | `Mẫu Warehouses` | Shop_InventoryDb.sys.columns (inv.Warehouses.ContactName, VERIFIED_RUNTIME) |
| 8 | `PhoneNumber` | UpsertWarehouseRequest.PhoneNumber | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ PhoneNumber của thực thể Warehouses. | Optional | `0900-000-001` | Shop_InventoryDb.sys.columns (inv.Warehouses.PhoneNumber, VERIFIED_RUNTIME) |
| 9 | `IsDefaultWarehouse` | UpsertWarehouseRequest.IsDefaultWarehouse | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IsDefaultWarehouse của thực thể Warehouses. | NOT NULL | `0 (false)` | Shop_InventoryDb.sys.columns (inv.Warehouses.IsDefaultWarehouse, VERIFIED_RUNTIME) |
| 10 | `IsActive` | UpsertWarehouseRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_InventoryDb.sys.columns (inv.Warehouses.IsActive, VERIFIED_RUNTIME) |
| 11 | `CreatedBy` | ReceiptPoRequest.CreatedBy | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.Warehouses.CreatedBy, VERIFIED_RUNTIME) |
| 12 | `CreatedAt` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (getdate()) | - | - | - | - | - | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.Warehouses.CreatedAt, VERIFIED_RUNTIME) |
| 13 | `UpdatedBy` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_InventoryDb.sys.columns (inv.Warehouses.UpdatedBy, VERIFIED_RUNTIME) |
| 14 | `UpdatedAt` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (inv.Warehouses.UpdatedAt, VERIFIED_RUNTIME) |
| 15 | `RowVer` | Dynamic / SP-mapped | `byte[]` | `ROWVERSION (BINARY(8))` | - | - | - | NO | - | - | - | - | - | ROWVERSION/CONCURRENCY_TOKEN | NO | Concurrency Token do SQL Server tự động sinh (Optimistic Concurrency Control). | NOT NULL | `0x00000000000007D1` | Shop_InventoryDb.sys.columns (inv.Warehouses.RowVer, VERIFIED_RUNTIME) |
| 16 | `AllowNegativeStock` | UpsertWarehouseRequest.AllowNegativeStock | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AllowNegativeStock của thực thể Warehouses. | NOT NULL | `0 (false)` | Shop_InventoryDb.sys.columns (inv.Warehouses.AllowNegativeStock, VERIFIED_RUNTIME) |

## TBL-INVENTORY-INBOXMESSAGES — `msg.InboxMessages`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_InventoryDb` / `msg` / `InboxMessages` |
| Entity Name / Owner Service | `InboxMessage` / `InventoryService` |
| Business Description | Bảng dữ liệu nghiệp vụ msg.InboxMessages thuộc InventoryService (Shop_InventoryDb). |
| Data Classification / Aggregate Root | Integration Data (Inbox) / **No** |
| Primary Key / FKs / Indexes | `InboxMessageId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 3 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `15` |
| DDL / Migration Source Paths | `SQL/Table/InventoryDb_01_Tables.sql:L557` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (11 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `InboxMessageId` | Dynamic / SP-mapped | `long` | `BIGINT` | - | - | - | NO | - | PK | - | - | IX | IDENTITY | NO | Khóa chính định danh duy nhất bản ghi của bảng InboxMessages. | NOT NULL; PK | `1` | Shop_InventoryDb.sys.columns (msg.InboxMessages.InboxMessageId, VERIFIED_RUNTIME) |
| 2 | `MessageId` | ReserveRequest.MessageId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | IX | - | NO | Định danh duy nhất thông điệp (UUID) dùng chống xử lý lặp (Idempotency Key / Outbox-Inbox). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (msg.InboxMessages.MessageId, VERIFIED_RUNTIME) |
| 3 | `EventName` | Dynamic / SP-mapped | `string` | `VARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ EventName của thực thể InboxMessages. | NOT NULL | `Mẫu InboxMessages` | Shop_InventoryDb.sys.columns (msg.InboxMessages.EventName, VERIFIED_RUNTIME) |
| 4 | `ConsumerName` | Dynamic / SP-mapped | `string` | `VARCHAR(200)` | 200 | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ ConsumerName của thực thể InboxMessages. | NOT NULL | `Mẫu InboxMessages` | Shop_InventoryDb.sys.columns (msg.InboxMessages.ConsumerName, VERIFIED_RUNTIME) |
| 5 | `CorrelationId` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Mã tương quan truy vết phân tán xuyên Microservices (X-Correlation-Id). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (msg.InboxMessages.CorrelationId, VERIFIED_RUNTIME) |
| 6 | `Payload` | Dynamic / SP-mapped | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Payload của thực thể InboxMessages. | Optional | `{"sample":true}` | Shop_InventoryDb.sys.columns (msg.InboxMessages.Payload, VERIFIED_RUNTIME) |
| 7 | `ReceivedOnUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (getdate()) | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ ReceivedOnUtc của thực thể InboxMessages. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (msg.InboxMessages.ReceivedOnUtc, VERIFIED_RUNTIME) |
| 8 | `ProcessedOnUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ProcessedOnUtc của thực thể InboxMessages. | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (msg.InboxMessages.ProcessedOnUtc, VERIFIED_RUNTIME) |
| 9 | `Status` | Dynamic / SP-mapped | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('Pending') | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ Status của thực thể InboxMessages. | NOT NULL | `ACTIVE` | Shop_InventoryDb.sys.columns (msg.InboxMessages.Status, VERIFIED_RUNTIME) |
| 10 | `RetryCount` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RetryCount của thực thể InboxMessages. | NOT NULL | `1` | Shop_InventoryDb.sys.columns (msg.InboxMessages.RetryCount, VERIFIED_RUNTIME) |
| 11 | `Error` | Dynamic / SP-mapped | `string?` | `NVARCHAR(2000)` | 2000 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Error của thực thể InboxMessages. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (msg.InboxMessages.Error, VERIFIED_RUNTIME) |

## TBL-INVENTORY-OUTBOXMESSAGES — `msg.OutboxMessages`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_InventoryDb` / `msg` / `OutboxMessages` |
| Entity Name / Owner Service | `OutboxMessage` / `InventoryService` |
| Business Description | Bảng dữ liệu nghiệp vụ msg.OutboxMessages thuộc InventoryService (Shop_InventoryDb). |
| Data Classification / Aggregate Root | Integration Data (Outbox) / **No** |
| Primary Key / FKs / Indexes | `OutboxMessageId` · FKs: 0 · UQs: 0 · CHECKs: 0 · Indexes: 3 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | OccurredOnUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `19` |
| DDL / Migration Source Paths | `SQL/Table/InventoryDb_01_Tables.sql:L533` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · 19 bản ghi Pending chưa có OutboxRelayWorker xử lý. |

### Chi tiết Toàn bộ Cột (14 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `OutboxMessageId` | Dynamic / SP-mapped | `long` | `BIGINT` | - | - | - | NO | - | PK | - | - | IX | IDENTITY | NO | Khóa chính định danh duy nhất bản ghi của bảng OutboxMessages. | NOT NULL; PK | `1` | Shop_InventoryDb.sys.columns (msg.OutboxMessages.OutboxMessageId, VERIFIED_RUNTIME) |
| 2 | `MessageId` | ReserveRequest.MessageId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | IX | - | NO | Định danh duy nhất thông điệp (UUID) dùng chống xử lý lặp (Idempotency Key / Outbox-Inbox). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (msg.OutboxMessages.MessageId, VERIFIED_RUNTIME) |
| 3 | `EventName` | Dynamic / SP-mapped | `string` | `VARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ EventName của thực thể OutboxMessages. | NOT NULL | `Mẫu OutboxMessages` | Shop_InventoryDb.sys.columns (msg.OutboxMessages.EventName, VERIFIED_RUNTIME) |
| 4 | `AggregateType` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AggregateType của thực thể OutboxMessages. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (msg.OutboxMessages.AggregateType, VERIFIED_RUNTIME) |
| 5 | `AggregateId` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AggregateId của thực thể OutboxMessages. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (msg.OutboxMessages.AggregateId, VERIFIED_RUNTIME) |
| 6 | `CorrelationId` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Mã tương quan truy vết phân tán xuyên Microservices (X-Correlation-Id). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (msg.OutboxMessages.CorrelationId, VERIFIED_RUNTIME) |
| 7 | `CausationId` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CausationId của thực thể OutboxMessages. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_InventoryDb.sys.columns (msg.OutboxMessages.CausationId, VERIFIED_RUNTIME) |
| 8 | `Payload` | Dynamic / SP-mapped | `string` | `NVARCHAR(MAX)` | MAX | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Payload của thực thể OutboxMessages. | NOT NULL | `{"sample":true}` | Shop_InventoryDb.sys.columns (msg.OutboxMessages.Payload, VERIFIED_RUNTIME) |
| 9 | `Headers` | Dynamic / SP-mapped | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Headers của thực thể OutboxMessages. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (msg.OutboxMessages.Headers, VERIFIED_RUNTIME) |
| 10 | `OccurredOnUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (getdate()) | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ OccurredOnUtc của thực thể OutboxMessages. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (msg.OutboxMessages.OccurredOnUtc, VERIFIED_RUNTIME) |
| 11 | `ProcessedOnUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ProcessedOnUtc của thực thể OutboxMessages. | Optional | `2026-11-28T08:00:00Z` | Shop_InventoryDb.sys.columns (msg.OutboxMessages.ProcessedOnUtc, VERIFIED_RUNTIME) |
| 12 | `Status` | Dynamic / SP-mapped | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('Pending') | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ Status của thực thể OutboxMessages. | NOT NULL | `ACTIVE` | Shop_InventoryDb.sys.columns (msg.OutboxMessages.Status, VERIFIED_RUNTIME) |
| 13 | `RetryCount` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RetryCount của thực thể OutboxMessages. | NOT NULL | `1` | Shop_InventoryDb.sys.columns (msg.OutboxMessages.RetryCount, VERIFIED_RUNTIME) |
| 14 | `Error` | Dynamic / SP-mapped | `string?` | `NVARCHAR(2000)` | 2000 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Error của thực thể OutboxMessages. | Optional | `sample_value` | Shop_InventoryDb.sys.columns (msg.OutboxMessages.Error, VERIFIED_RUNTIME) |
