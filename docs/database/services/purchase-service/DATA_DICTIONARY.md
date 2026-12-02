# PurchaseService — 13. Data Dictionary Đầy đủ (`Shop_PurchaseDb`)

> Bao phủ **100%** đối tượng phát hiện: **6 bảng** và **71 cột** (`VERIFIED_RUNTIME`).

## TBL-PURCHASE-PURCHASEORDERLINES — `pur.PurchaseOrderLines`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_PurchaseDb` / `pur` / `PurchaseOrderLines` |
| Entity Name / Owner Service | `PurchaseOrderLine` / `PurchaseService` |
| Business Description | Chi tiết dòng hàng PO (OrderedQty vs ReceivedQty chống Over-Receiving). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `PoLineId` · FKs: 1 · UQs: 0 · CHECKs: 1 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `1` |
| DDL / Migration Source Paths | `SQL/Table/Purchase_Crm_01_Tables.sql:L106` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (12 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `PoLineId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng PurchaseOrderLines. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_PurchaseDb.sys.columns (pur.PurchaseOrderLines.PoLineId, VERIFIED_RUNTIME) |
| 2 | `PurchaseOrderId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | pur.PurchaseOrders.PurchaseOrderId | - | - | - | NO | Khóa ngoại tham chiếu tới pur.PurchaseOrders.PurchaseOrderId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_PurchaseDb.sys.columns (pur.PurchaseOrderLines.PurchaseOrderId, VERIFIED_RUNTIME) |
| 3 | `LineNumber` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LineNumber của thực thể PurchaseOrderLines. | NOT NULL | `1` | Shop_PurchaseDb.sys.columns (pur.PurchaseOrderLines.LineNumber, VERIFIED_RUNTIME) |
| 4 | `ProductRef` | CreatePoLineRequest.ProductRef | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (ProductRef, không có Foreign Key vật lý). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_PurchaseDb.sys.columns (pur.PurchaseOrderLines.ProductRef, VERIFIED_RUNTIME) |
| 5 | `VariantRef` | CreatePoLineRequest.VariantRef | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (VariantRef, không có Foreign Key vật lý). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_PurchaseDb.sys.columns (pur.PurchaseOrderLines.VariantRef, VERIFIED_RUNTIME) |
| 6 | `SkuCode` | CreatePoLineRequest.SkuCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SkuCode của thực thể PurchaseOrderLines. | NOT NULL | `PUR-001` | Shop_PurchaseDb.sys.columns (pur.PurchaseOrderLines.SkuCode, VERIFIED_RUNTIME) |
| 7 | `UnitCodeSnapshot` | CreatePoLineRequest.UnitCodeSnapshot | `string` | `VARCHAR(30)` | 30 | - | - | NO | ('PCS') | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `PUR-001` | Shop_PurchaseDb.sys.columns (pur.PurchaseOrderLines.UnitCodeSnapshot, VERIFIED_RUNTIME) |
| 8 | `OrderedQty` | CreatePoLineRequest.OrderedQty | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ OrderedQty của thực thể PurchaseOrderLines. | NOT NULL; CHECK ([OrderedQty]>(0)) | `10.000` | Shop_PurchaseDb.sys.columns (pur.PurchaseOrderLines.OrderedQty, VERIFIED_RUNTIME) |
| 9 | `ReceivedQty` | RecordPoReceiptLineRequest.ReceivedQty | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ReceivedQty của thực thể PurchaseOrderLines. | NOT NULL | `10.000` | Shop_PurchaseDb.sys.columns (pur.PurchaseOrderLines.ReceivedQty, VERIFIED_RUNTIME) |
| 10 | `RemainingQty` | Dynamic / SP-mapped | `decimal?` | `DECIMAL(19,3)` | - | 19 | 3 | YES | - | - | - | - | - | COMPUTED(([OrderedQty]-[ReceivedQty])) | NO | Cột tính toán tự động (Computed Column): ([OrderedQty]-[ReceivedQty]). | Optional | `10.000` | Shop_PurchaseDb.sys.columns (pur.PurchaseOrderLines.RemainingQty, VERIFIED_RUNTIME) |
| 11 | `UnitCost` | CreatePoLineRequest.UnitCost | `decimal` | `DECIMAL(18,4)` | - | 18 | 4 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ UnitCost của thực thể PurchaseOrderLines. | NOT NULL | `10.000` | Shop_PurchaseDb.sys.columns (pur.PurchaseOrderLines.UnitCost, VERIFIED_RUNTIME) |
| 12 | `ExtendedCost` | Dynamic / SP-mapped | `decimal?` | `DECIMAL(37,7)` | - | 37 | 7 | YES | - | - | - | - | - | COMPUTED(([OrderedQty]*[UnitCost])) | NO | Cột tính toán tự động (Computed Column): ([OrderedQty]*[UnitCost]). | Optional | `10.000` | Shop_PurchaseDb.sys.columns (pur.PurchaseOrderLines.ExtendedCost, VERIFIED_RUNTIME) |

## TBL-PURCHASE-PURCHASEORDERS — `pur.PurchaseOrders`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_PurchaseDb` / `pur` / `PurchaseOrders` |
| Entity Name / Owner Service | `PurchaseOrder` / `PurchaseService` |
| Business Description | Đơn mua hàng (PO Header) gắn OrganizationId và SupplierId. |
| Data Classification / Aggregate Root | Transaction Data / **Yes** |
| Primary Key / FKs / Indexes | `PurchaseOrderId` · FKs: 1 · UQs: 1 · CHECKs: 0 · Indexes: 3 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedBy, CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `1` |
| DDL / Migration Source Paths | `SQL/Table/Purchase_Crm_01_Tables.sql:L86` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (12 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `PurchaseOrderId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng PurchaseOrders. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_PurchaseDb.sys.columns (pur.PurchaseOrders.PurchaseOrderId, VERIFIED_RUNTIME) |
| 2 | `PoNo` | RecordPoReceiptRequest.PoNo | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ PoNo của thực thể PurchaseOrders. | NOT NULL; UNIQUE | `sample_value` | Shop_PurchaseDb.sys.columns (pur.PurchaseOrders.PoNo, VERIFIED_RUNTIME) |
| 3 | `OrganizationId` | CreateSupplierRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_PurchaseDb.sys.columns (pur.PurchaseOrders.OrganizationId, VERIFIED_RUNTIME) |
| 4 | `WarehouseRef` | CreatePurchaseOrderRequest.WarehouseRef | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (WarehouseRef, không có Foreign Key vật lý). | NOT NULL | `sample_value` | Shop_PurchaseDb.sys.columns (pur.PurchaseOrders.WarehouseRef, VERIFIED_RUNTIME) |
| 5 | `SupplierId` | CreatePurchaseOrderRequest.SupplierId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | pur.Suppliers.SupplierId | - | - | - | NO | Khóa ngoại tham chiếu tới pur.Suppliers.SupplierId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_PurchaseDb.sys.columns (pur.PurchaseOrders.SupplierId, VERIFIED_RUNTIME) |
| 6 | `PoStatus` | UpdatePoStatusRequest.PoStatus | `string` | `VARCHAR(30)` | 30 | - | - | NO | ('DRAFT') | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ PoStatus của thực thể PurchaseOrders. | NOT NULL | `ACTIVE` | Shop_PurchaseDb.sys.columns (pur.PurchaseOrders.PoStatus, VERIFIED_RUNTIME) |
| 7 | `OrderDate` | Dynamic / SP-mapped | `DateTime` | `DATE` | - | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ OrderDate của thực thể PurchaseOrders. | NOT NULL | `2026-11-28` | Shop_PurchaseDb.sys.columns (pur.PurchaseOrders.OrderDate, VERIFIED_RUNTIME) |
| 8 | `ExpectedDate` | CreatePurchaseOrderRequest.ExpectedDate | `DateTime?` | `DATE` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ExpectedDate của thực thể PurchaseOrders. | Optional | `2026-11-28` | Shop_PurchaseDb.sys.columns (pur.PurchaseOrders.ExpectedDate, VERIFIED_RUNTIME) |
| 9 | `TotalAmount` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TotalAmount của thực thể PurchaseOrders. | NOT NULL | `150000.00` | Shop_PurchaseDb.sys.columns (pur.PurchaseOrders.TotalAmount, VERIFIED_RUNTIME) |
| 10 | `Remarks` | CreatePurchaseOrderRequest.Remarks | `string?` | `NVARCHAR(1000)` | 1000 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Remarks của thực thể PurchaseOrders. | Optional | `sample_value` | Shop_PurchaseDb.sys.columns (pur.PurchaseOrders.Remarks, VERIFIED_RUNTIME) |
| 11 | `CreatedBy` | CreatePurchaseOrderRequest.CreatedBy | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_PurchaseDb.sys.columns (pur.PurchaseOrders.CreatedBy, VERIFIED_RUNTIME) |
| 12 | `CreatedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | IX | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_PurchaseDb.sys.columns (pur.PurchaseOrders.CreatedAtUtc, VERIFIED_RUNTIME) |

## TBL-PURCHASE-SUPPLIERCATEGORIES — `pur.SupplierCategories`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_PurchaseDb` / `pur` / `SupplierCategories` |
| Entity Name / Owner Service | `SupplierCategorie` / `PurchaseService` |
| Business Description | Phân loại nhóm nhà cung cấp kèm chính sách kiểm nhận đầu vào (DefaultInspectionPolicy). |
| Data Classification / Aggregate Root | Reference Data / **No** |
| Primary Key / FKs / Indexes | `CategoryId` · FKs: 0 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `6` |
| DDL / Migration Source Paths | `SQL/Table/13_V6_MasterData_Business_Enrichment.sql:L27`, `SQL/Table/13_V6_MasterData_Business_Enrichment.sql:L29`, `SQL/Table/Purchase_Crm_01_Tables.sql:L20` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (8 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `CategoryId` | CreateSupplierRequest.CategoryId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng SupplierCategories. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_PurchaseDb.sys.columns (pur.SupplierCategories.CategoryId, VERIFIED_RUNTIME) |
| 2 | `CategoryCode` | CreateSupplierCategoryRequest.CategoryCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ CategoryCode của thực thể SupplierCategories. | NOT NULL; UNIQUE | `SUP-001` | Shop_PurchaseDb.sys.columns (pur.SupplierCategories.CategoryCode, VERIFIED_RUNTIME) |
| 3 | `CategoryName` | CreateSupplierCategoryRequest.CategoryName | `string` | `NVARCHAR(150)` | 150 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CategoryName của thực thể SupplierCategories. | NOT NULL | `Mẫu SupplierCategories` | Shop_PurchaseDb.sys.columns (pur.SupplierCategories.CategoryName, VERIFIED_RUNTIME) |
| 4 | `Description` | CreateSupplierCategoryRequest.Description | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Description của thực thể SupplierCategories. | Optional | `127.0.0.1` | Shop_PurchaseDb.sys.columns (pur.SupplierCategories.Description, VERIFIED_RUNTIME) |
| 5 | `IsActive` | CreateSupplierCategoryRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_PurchaseDb.sys.columns (pur.SupplierCategories.IsActive, VERIFIED_RUNTIME) |
| 6 | `CreatedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_PurchaseDb.sys.columns (pur.SupplierCategories.CreatedAtUtc, VERIFIED_RUNTIME) |
| 7 | `DisplayOrder` | CreateSupplierCategoryRequest.DisplayOrder | `int` | `INT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DisplayOrder của thực thể SupplierCategories. | NOT NULL | `1` | Shop_PurchaseDb.sys.columns (pur.SupplierCategories.DisplayOrder, VERIFIED_RUNTIME) |
| 8 | `DefaultInspectionPolicy` | CreateSupplierCategoryRequest.DefaultInspectionPolicy | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DefaultInspectionPolicy của thực thể SupplierCategories. | Optional | `sample_value` | Shop_PurchaseDb.sys.columns (pur.SupplierCategories.DefaultInspectionPolicy, VERIFIED_RUNTIME) |

## TBL-PURCHASE-SUPPLIERDEBTPAYMENTS — `pur.SupplierDebtPayments`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_PurchaseDb` / `pur` / `SupplierDebtPayments` |
| Entity Name / Owner Service | `SupplierDebtPayment` / `PurchaseService` |
| Business Description | Lịch sử thanh toán công nợ phải trả cho nhà cung cấp. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `PaymentId` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `0` |
| DDL / Migration Source Paths | `SQL/Table/05_V5_Events_Cogs_SupplierAp_Rls.sql:L196` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (6 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `PaymentId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng SupplierDebtPayments. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_PurchaseDb.sys.columns (pur.SupplierDebtPayments.PaymentId, VERIFIED_RUNTIME) |
| 2 | `SupplierDebtId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | pur.SupplierDebts.SupplierDebtId | - | - | - | NO | Khóa ngoại tham chiếu tới pur.SupplierDebts.SupplierDebtId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_PurchaseDb.sys.columns (pur.SupplierDebtPayments.SupplierDebtId, VERIFIED_RUNTIME) |
| 3 | `PayAmount` | PaySupplierDebtRequest.PayAmount | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PayAmount của thực thể SupplierDebtPayments. | NOT NULL | `150000.00` | Shop_PurchaseDb.sys.columns (pur.SupplierDebtPayments.PayAmount, VERIFIED_RUNTIME) |
| 4 | `PaymentMethod` | PaySupplierDebtRequest.PaymentMethod | `string` | `VARCHAR(30)` | 30 | - | - | NO | ('BANK_TRANSFER') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PaymentMethod của thực thể SupplierDebtPayments. | NOT NULL | `sample_value` | Shop_PurchaseDb.sys.columns (pur.SupplierDebtPayments.PaymentMethod, VERIFIED_RUNTIME) |
| 5 | `ReferenceNo` | PaySupplierDebtRequest.ReferenceNo | `string?` | `VARCHAR(80)` | 80 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ReferenceNo của thực thể SupplierDebtPayments. | Optional | `sample_value` | Shop_PurchaseDb.sys.columns (pur.SupplierDebtPayments.ReferenceNo, VERIFIED_RUNTIME) |
| 6 | `PaidAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ PaidAtUtc của thực thể SupplierDebtPayments. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_PurchaseDb.sys.columns (pur.SupplierDebtPayments.PaidAtUtc, VERIFIED_RUNTIME) |

## TBL-PURCHASE-SUPPLIERDEBTS — `pur.SupplierDebts`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_PurchaseDb` / `pur` / `SupplierDebts` |
| Entity Name / Owner Service | `SupplierDebt` / `PurchaseService` |
| Business Description | Công nợ phải trả nhà cung cấp (Accounts Payable) tự động ghi nhận khi nhập kho PO. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `SupplierDebtId` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `2` |
| DDL / Migration Source Paths | `SQL/Table/05_V5_Events_Cogs_SupplierAp_Rls.sql:L178` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (10 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `SupplierDebtId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | (newid()) | PK | - | - | IX | DB_DEFAULT_GENERATED | NO | Khóa chính định danh duy nhất bản ghi của bảng SupplierDebts. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_PurchaseDb.sys.columns (pur.SupplierDebts.SupplierDebtId, VERIFIED_RUNTIME) |
| 2 | `OrganizationId` | CreateSupplierRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_PurchaseDb.sys.columns (pur.SupplierDebts.OrganizationId, VERIFIED_RUNTIME) |
| 3 | `SupplierId` | CreatePurchaseOrderRequest.SupplierId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | pur.Suppliers.SupplierId | - | - | - | NO | Khóa ngoại tham chiếu tới pur.Suppliers.SupplierId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_PurchaseDb.sys.columns (pur.SupplierDebts.SupplierId, VERIFIED_RUNTIME) |
| 4 | `PoNo` | RecordPoReceiptRequest.PoNo | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PoNo của thực thể SupplierDebts. | NOT NULL | `sample_value` | Shop_PurchaseDb.sys.columns (pur.SupplierDebts.PoNo, VERIFIED_RUNTIME) |
| 5 | `OriginalAmount` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ OriginalAmount của thực thể SupplierDebts. | NOT NULL | `150000.00` | Shop_PurchaseDb.sys.columns (pur.SupplierDebts.OriginalAmount, VERIFIED_RUNTIME) |
| 6 | `PaidAmount` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PaidAmount của thực thể SupplierDebts. | NOT NULL | `150000.00` | Shop_PurchaseDb.sys.columns (pur.SupplierDebts.PaidAmount, VERIFIED_RUNTIME) |
| 7 | `DueDate` | Dynamic / SP-mapped | `DateTime` | `DATE` | - | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DueDate của thực thể SupplierDebts. | NOT NULL | `2026-11-28` | Shop_PurchaseDb.sys.columns (pur.SupplierDebts.DueDate, VERIFIED_RUNTIME) |
| 8 | `Status` | Dynamic / SP-mapped | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('OPEN') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Status của thực thể SupplierDebts. | NOT NULL | `ACTIVE` | Shop_PurchaseDb.sys.columns (pur.SupplierDebts.Status, VERIFIED_RUNTIME) |
| 9 | `Notes` | Dynamic / SP-mapped | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Notes của thực thể SupplierDebts. | Optional | `sample_value` | Shop_PurchaseDb.sys.columns (pur.SupplierDebts.Notes, VERIFIED_RUNTIME) |
| 10 | `CreatedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_PurchaseDb.sys.columns (pur.SupplierDebts.CreatedAtUtc, VERIFIED_RUNTIME) |

## TBL-PURCHASE-SUPPLIERS — `pur.Suppliers`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_PurchaseDb` / `pur` / `Suppliers` |
| Entity Name / Owner Service | `Supplier` / `PurchaseService` |
| Business Description | Hồ sơ nhà cung cấp (mã NCC, MST, điều khoản công nợ, hạn mức, SLA rating, lead time, MOQ, tài khoản ngân hàng). |
| Data Classification / Aggregate Root | Master Data / **Yes** |
| Primary Key / FKs / Indexes | `SupplierId` · FKs: 1 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · IsActive Flag (Logical Deactivation) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **Yes** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read-Heavy · `11` |
| DDL / Migration Source Paths | `SQL/Table/13_V6_MasterData_Business_Enrichment.sql:L33`, `SQL/Table/13_V6_MasterData_Business_Enrichment.sql:L35`, `SQL/Table/13_V6_MasterData_Business_Enrichment.sql:L37`, `SQL/Table/13_V6_MasterData_Business_Enrichment.sql:L39`, `SQL/Table/13_V6_MasterData_Business_Enrichment.sql:L41` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (23 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `SupplierId` | CreatePurchaseOrderRequest.SupplierId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng Suppliers. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_PurchaseDb.sys.columns (pur.Suppliers.SupplierId, VERIFIED_RUNTIME) |
| 2 | `SupplierCode` | CreateSupplierRequest.SupplierCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ SupplierCode của thực thể Suppliers. | NOT NULL; UNIQUE | `SUP-001` | Shop_PurchaseDb.sys.columns (pur.Suppliers.SupplierCode, VERIFIED_RUNTIME) |
| 3 | `SupplierName` | CreateSupplierRequest.SupplierName | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SupplierName của thực thể Suppliers. | NOT NULL | `Mẫu Suppliers` | Shop_PurchaseDb.sys.columns (pur.Suppliers.SupplierName, VERIFIED_RUNTIME) |
| 4 | `TaxCode` | CreateSupplierRequest.TaxCode | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ TaxCode của thực thể Suppliers. | Optional | `SUP-001` | Shop_PurchaseDb.sys.columns (pur.Suppliers.TaxCode, VERIFIED_RUNTIME) |
| 5 | `ContactName` | CreateSupplierRequest.ContactName | `string?` | `NVARCHAR(150)` | 150 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ ContactName của thực thể Suppliers. | Optional | `Mẫu Suppliers` | Shop_PurchaseDb.sys.columns (pur.Suppliers.ContactName, VERIFIED_RUNTIME) |
| 6 | `PhoneNumber` | CreateSupplierRequest.PhoneNumber | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ PhoneNumber của thực thể Suppliers. | Optional | `0900-000-001` | Shop_PurchaseDb.sys.columns (pur.Suppliers.PhoneNumber, VERIFIED_RUNTIME) |
| 7 | `Email` | CreateSupplierRequest.Email | `string?` | `VARCHAR(200)` | 200 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ Email của thực thể Suppliers. | Optional | `user.sample@example.local` | Shop_PurchaseDb.sys.columns (pur.Suppliers.Email, VERIFIED_RUNTIME) |
| 8 | `AddressLine` | CreateSupplierRequest.AddressLine | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ AddressLine của thực thể Suppliers. | Optional | `sample_value` | Shop_PurchaseDb.sys.columns (pur.Suppliers.AddressLine, VERIFIED_RUNTIME) |
| 9 | `PaymentTermDays` | CreateSupplierRequest.PaymentTermDays | `int` | `INT` | - | - | - | NO | ((30)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PaymentTermDays của thực thể Suppliers. | NOT NULL | `1` | Shop_PurchaseDb.sys.columns (pur.Suppliers.PaymentTermDays, VERIFIED_RUNTIME) |
| 10 | `CreditLimit` | CreateSupplierRequest.CreditLimit | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CreditLimit của thực thể Suppliers. | NOT NULL | `150000.00` | Shop_PurchaseDb.sys.columns (pur.Suppliers.CreditLimit, VERIFIED_RUNTIME) |
| 11 | `IsActive` | CreateSupplierCategoryRequest.IsActive | `bool` | `BIT` | - | - | - | NO | ((1)) | - | - | - | - | - | NO | Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate). | NOT NULL | `1 (true)` | Shop_PurchaseDb.sys.columns (pur.Suppliers.IsActive, VERIFIED_RUNTIME) |
| 12 | `CreatedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_PurchaseDb.sys.columns (pur.Suppliers.CreatedAtUtc, VERIFIED_RUNTIME) |
| 13 | `CategoryId` | CreateSupplierRequest.CategoryId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | pur.SupplierCategories.CategoryId | - | - | - | NO | Khóa ngoại tham chiếu tới pur.SupplierCategories.CategoryId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_PurchaseDb.sys.columns (pur.Suppliers.CategoryId, VERIFIED_RUNTIME) |
| 14 | `OrganizationId` | CreateSupplierRequest.OrganizationId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | Optional | `70000000-0000-0000-0000-000000000001` | Shop_PurchaseDb.sys.columns (pur.Suppliers.OrganizationId, VERIFIED_RUNTIME) |
| 15 | `Rating` | CreateSupplierRequest.Rating | `decimal` | `DECIMAL(3,1)` | - | 3 | 1 | NO | ((4.8)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Rating của thực thể Suppliers. | NOT NULL | `10.000` | Shop_PurchaseDb.sys.columns (pur.Suppliers.Rating, VERIFIED_RUNTIME) |
| 16 | `BillingEmail` | CreateSupplierRequest.BillingEmail | `string?` | `VARCHAR(200)` | 200 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ BillingEmail của thực thể Suppliers. | Optional | `user.sample@example.local` | Shop_PurchaseDb.sys.columns (pur.Suppliers.BillingEmail, VERIFIED_RUNTIME) |
| 17 | `LeadTimeDays` | CreateSupplierRequest.LeadTimeDays | `int` | `INT` | - | - | - | NO | ((3)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LeadTimeDays của thực thể Suppliers. | NOT NULL | `1` | Shop_PurchaseDb.sys.columns (pur.Suppliers.LeadTimeDays, VERIFIED_RUNTIME) |
| 18 | `MinOrderValue` | CreateSupplierRequest.MinOrderValue | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ MinOrderValue của thực thể Suppliers. | NOT NULL | `150000.00` | Shop_PurchaseDb.sys.columns (pur.Suppliers.MinOrderValue, VERIFIED_RUNTIME) |
| 19 | `DefaultPaymentMethod` | CreateSupplierRequest.DefaultPaymentMethod | `string` | `VARCHAR(30)` | 30 | - | - | NO | ('BANK_TRANSFER') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DefaultPaymentMethod của thực thể Suppliers. | NOT NULL | `sample_value` | Shop_PurchaseDb.sys.columns (pur.Suppliers.DefaultPaymentMethod, VERIFIED_RUNTIME) |
| 20 | `CooperationStatus` | CreateSupplierRequest.CooperationStatus | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('ACTIVE') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CooperationStatus của thực thể Suppliers. | NOT NULL | `ACTIVE` | Shop_PurchaseDb.sys.columns (pur.Suppliers.CooperationStatus, VERIFIED_RUNTIME) |
| 21 | `BankAccountNo` | CreateSupplierRequest.BankAccountNo | `string?` | `VARCHAR(60)` | 60 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ BankAccountNo của thực thể Suppliers. | Optional | `sample_value` | Shop_PurchaseDb.sys.columns (pur.Suppliers.BankAccountNo, VERIFIED_RUNTIME) |
| 22 | `BankName` | CreateSupplierRequest.BankName | `string?` | `NVARCHAR(150)` | 150 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ BankName của thực thể Suppliers. | Optional | `Mẫu Suppliers` | Shop_PurchaseDb.sys.columns (pur.Suppliers.BankName, VERIFIED_RUNTIME) |
| 23 | `WarrantyPolicyNotes` | CreateSupplierRequest.WarrantyPolicyNotes | `string?` | `NVARCHAR(1000)` | 1000 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ WarrantyPolicyNotes của thực thể Suppliers. | Optional | `sample_value` | Shop_PurchaseDb.sys.columns (pur.Suppliers.WarrantyPolicyNotes, VERIFIED_RUNTIME) |
