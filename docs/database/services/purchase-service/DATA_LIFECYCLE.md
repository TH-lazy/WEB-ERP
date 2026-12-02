# PurchaseService — 18. Data Lifecycle (`Shop_PurchaseDb`)

- **Luồng vòng đời chuẩn:** `Created → Active → Inactive (IsActive=0 / Status) → Archived (CHƯA TRIỂN KHAI) → Purged (CHƯA TRIỂN KHAI)`.
- **Hiện trạng xóa dữ liệu:** Không dùng cờ `IsDeleted`; các thực thể danh mục dùng vô hiệu hóa mềm `IsActive = 0`, chứng từ tài chính/audit giữ vĩnh viễn theo nguyên tắc bất biến.

| Table | Soft Delete / Deactivation | Audit Fields | Read/Write Pattern | Retention Policy |
| --- | --- | --- | --- | --- |
| pur.PurchaseOrderLines | None (Append-only or Hard/Status-based) | None | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| pur.PurchaseOrders | None (Append-only or Hard/Status-based) | CreatedBy, CreatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| pur.SupplierCategories | IsActive Flag (Logical Deactivation) | CreatedAtUtc | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| pur.SupplierDebtPayments | None (Append-only or Hard/Status-based) | None | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| pur.SupplierDebts | None (Append-only or Hard/Status-based) | CreatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| pur.Suppliers | IsActive Flag (Logical Deactivation) | CreatedAtUtc | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
