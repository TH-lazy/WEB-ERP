# InventoryService — 18. Data Lifecycle (`Shop_InventoryDb`)

- **Luồng vòng đời chuẩn:** `Created → Active → Inactive (IsActive=0 / Status) → Archived (CHƯA TRIỂN KHAI) → Purged (CHƯA TRIỂN KHAI)`.
- **Hiện trạng xóa dữ liệu:** Không dùng cờ `IsDeleted`; các thực thể danh mục dùng vô hiệu hóa mềm `IsActive = 0`, chứng từ tài chính/audit giữ vĩnh viễn theo nguyên tắc bất biến.

| Table | Soft Delete / Deactivation | Audit Fields | Read/Write Pattern | Retention Policy |
| --- | --- | --- | --- | --- |
| dbo.sysdiagrams | None (Append-only or Hard/Status-based) | None | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| inv.CatalogVariantSnapshots | IsActive Flag (Logical Deactivation) | CreatedAt, UpdatedAt | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| inv.DocumentStatusLkp | None (Append-only or Hard/Status-based) | None | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| inv.DocumentTypeLkp | IsActive Flag (Logical Deactivation) | None | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| inv.InventoryBalances | None (Append-only or Hard/Status-based) | CreatedBy, CreatedAt, UpdatedBy, UpdatedAt | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| inv.InventoryDocumentLines | None (Append-only or Hard/Status-based) | CreatedAt | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| inv.InventoryDocuments | None (Append-only or Hard/Status-based) | CreatedBy, CreatedAt, UpdatedBy, UpdatedAt | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| inv.InventoryLots | None (Append-only or Hard/Status-based) | CreatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| inv.InventoryReasonCodes | IsActive Flag (Logical Deactivation) | CreatedAt | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| inv.InventoryReservationHeaders | None (Append-only or Hard/Status-based) | CreatedBy, CreatedAt, UpdatedBy, UpdatedAt | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| inv.InventoryReservationLines | None (Append-only or Hard/Status-based) | CreatedAt, UpdatedAt | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| inv.InventoryTxnLines | None (Append-only or Hard/Status-based) | CreatedAt | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| inv.InventoryTxns | None (Append-only or Hard/Status-based) | CreatedBy, CreatedAt | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| inv.Organizations | IsActive Flag (Logical Deactivation) | CreatedBy, CreatedAt, UpdatedBy, UpdatedAt | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| inv.ProductUnitConversionSnapshots | IsActive Flag (Logical Deactivation) | CreatedAt, UpdatedAt | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| inv.ReservationStatusLkp | None (Append-only or Hard/Status-based) | None | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| inv.SerialItems | None (Append-only or Hard/Status-based) | CreatedAtUtc, UpdatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| inv.StockAdjustments | None (Append-only or Hard/Status-based) | CreatedBy, CreatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| inv.StocktakeHeaders | None (Append-only or Hard/Status-based) | CreatedBy, CreatedAt, UpdatedAt | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| inv.StocktakeLines | None (Append-only or Hard/Status-based) | CreatedAt | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| inv.StockTransfers | None (Append-only or Hard/Status-based) | CreatedBy, CreatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| inv.StorageLocations | IsActive Flag (Logical Deactivation) | CreatedBy, CreatedAt, UpdatedBy, UpdatedAt | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| inv.Warehouses | IsActive Flag (Logical Deactivation) | CreatedBy, CreatedAt, UpdatedBy, UpdatedAt | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| msg.InboxMessages | None (Append-only or Hard/Status-based) | None | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| msg.OutboxMessages | None (Append-only or Hard/Status-based) | OccurredOnUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
