# InventoryService — Data Model, Master Data & Reference Data

## 9. Conceptual Data Model
- **Bounded Context:** Warehouse Inventory, Stock Ledger, Reservation, MWAC Valuation, Serial/IMEI & FEFO Lots
- **Aggregate Roots chính:** `inv.InventoryBalances`, `inv.InventoryDocuments`, `inv.Organizations`, `inv.Warehouses`.
- Toàn bộ thực thể thuộc miền `InventoryService` được cô lập hoàn toàn trong `Shop_InventoryDb`, chỉ giao tiếp với các miền khác qua mã tham chiếu logic (`OrganizationId`, `VariantRef`, `ProductRef`, `OrderNo`...) hoặc sự kiện Outbox/Inbox.

## 10. Logical Data Model
- Chuẩn hóa **3NF** cho các thực thể cốt lõi kết hợp **denormalized snapshot columns** tại các bảng giao dịch/bản sao để tránh truy vấn xuyên database (VD: `ProductNameSnapshot`, `UnitCostSnapshot`, `CatalogVariantSnapshots`).
- Tổng số quan hệ khóa ngoại vật lý nội bộ: **43** (chi tiết trong [CONSTRAINTS.md](./CONSTRAINTS.md)).

## 11. Physical Data Model
- Lưu trữ trên SQL Server với Clustered Primary Key (`UNIQUEIDENTIFIER` hoặc `BIGINT IDENTITY`), sử dụng `DATETIME2(0)` chuẩn UTC, `DECIMAL(18,2..4)` cho số liệu tài chính/kho, và `ROWVERSION` cho kiểm soát xung đột đồng thời.
- Các đối tượng lập trình vật lý:
  - **Stored Procedures (38):** `dbo.sp_alterdiagram`, `dbo.sp_creatediagram`, `dbo.sp_dropdiagram`, `dbo.sp_helpdiagramdefinition`, `dbo.sp_helpdiagrams`, `dbo.sp_renamediagram`, `dbo.sp_upgraddiagrams`, `inv.usp_CatalogSnapshot_Upsert`, `inv.usp_InventoryBalance_Ensure`, `inv.usp_InventoryBalance_GetAll`, `inv.usp_InventoryBalance_GetAvgCost`, `inv.usp_InventoryBalance_GetByWarehouse`, `inv.usp_InventoryBalance_GetByWarehouseAndVariant`, `inv.usp_InventoryBalance_GetPaged`, `inv.usp_InventoryDocument_GetPaged`, `inv.usp_InventoryDocument_GetRecent`, `inv.usp_InventoryTxn_Post`, `inv.usp_Issue`, `inv.usp_Lot_AllocateFefo`, `inv.usp_Lot_GetFefoCandidates`, `inv.usp_ManualIN_Create`, `inv.usp_ReceiptPO_Create`, `inv.usp_Release`, `inv.usp_Report_InventoryValuation`, `inv.usp_ReservationLine_Commit` ...
  - **Table-Valued Parameters (2):** `inv.tt_ManualInLine`, `inv.tt_ReceiptLine`
  - **Views (2):** `inv.vwInventorySnapshot`, `inv.vwOpenReservations`
  - **Functions (1):** `dbo.fn_diagramobjects`
  - **Triggers (0):** None

## 19. Master Data
| Table | Mô tả nghiệp vụ | Tenant Isolation | Approx Rows |
| --- | --- | --- | --- |
| inv.Organizations | Bản sao cục bộ (Replica, 11 dòng) danh sách tổ chức từ Shop_IdentityDb. | OrganizationId Column (App/SP Filter) | 11 |
| inv.StorageLocations | Vị trí/kệ lưu trữ chi tiết bên trong từng kho hàng. | Shared / Child-via-FK / Global | 16 |
| inv.Warehouses | Danh mục kho hàng thuộc từng tổ chức, hỗ trợ cấu hình AllowNegativeStock. | OrganizationId Column (App/SP Filter) | 13 |


## 20. Reference Data
| Table | Mô tả nghiệp vụ | Soft Delete / Active | Approx Rows |
| --- | --- | --- | --- |
| inv.DocumentStatusLkp | Bảng dữ liệu nghiệp vụ inv.DocumentStatusLkp thuộc InventoryService (Shop_InventoryDb). | None (Append-only or Hard/Status-based) | 4 |
| inv.DocumentTypeLkp | Bảng dữ liệu nghiệp vụ inv.DocumentTypeLkp thuộc InventoryService (Shop_InventoryDb). | IsActive Flag (Logical Deactivation) | 5 |
| inv.InventoryReasonCodes | Bảng dữ liệu nghiệp vụ inv.InventoryReasonCodes thuộc InventoryService (Shop_InventoryDb). | IsActive Flag (Logical Deactivation) | 12 |
| inv.ReservationStatusLkp | Bảng dữ liệu nghiệp vụ inv.ReservationStatusLkp thuộc InventoryService (Shop_InventoryDb). | None (Append-only or Hard/Status-based) | 6 |
