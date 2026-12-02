# ProductService — 18. Data Lifecycle (`Shop_CatalogDb`)

- **Luồng vòng đời chuẩn:** `Created → Active → Inactive (IsActive=0 / Status) → Archived (CHƯA TRIỂN KHAI) → Purged (CHƯA TRIỂN KHAI)`.
- **Hiện trạng xóa dữ liệu:** Không dùng cờ `IsDeleted`; các thực thể danh mục dùng vô hiệu hóa mềm `IsActive = 0`, chứng từ tài chính/audit giữ vĩnh viễn theo nguyên tắc bất biến.

| Table | Soft Delete / Deactivation | Audit Fields | Read/Write Pattern | Retention Policy |
| --- | --- | --- | --- | --- |
| cat.Attributes | IsActive Flag (Logical Deactivation) | CreatedAt, UpdatedAt | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| cat.AttributeValues | IsActive Flag (Logical Deactivation) | CreatedAt, UpdatedAt | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| cat.Brands | IsActive Flag (Logical Deactivation) | CreatedAt, UpdatedAt | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| cat.Categories | IsActive Flag (Logical Deactivation) | CreatedAt, UpdatedAt | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| cat.PriceSchedules | IsActive Flag (Logical Deactivation) | CreatedBy, CreatedAtUtc, UpdatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| cat.PricingFormulas | IsActive Flag (Logical Deactivation) | CreatedAtUtc, UpdatedAtUtc | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| cat.ProductAttributeMappings | None (Append-only or Hard/Status-based) | CreatedAt, UpdatedAt | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| cat.ProductImages | IsActive Flag (Logical Deactivation) | CreatedAt, UpdatedAt | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| cat.Products | IsActive Flag (Logical Deactivation) | CreatedAt, UpdatedAt | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| cat.ProductUnitConversions | IsActive Flag (Logical Deactivation) | CreatedAt, UpdatedAt | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| cat.ProductVariantAttributeMappings | None (Append-only or Hard/Status-based) | CreatedAt, UpdatedAt | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| cat.ProductVariantAttributeValues | None (Append-only or Hard/Status-based) | CreatedAt, UpdatedAt | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| cat.ProductVariantImages | IsActive Flag (Logical Deactivation) | CreatedAt, UpdatedAt | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| cat.ProductVariantPricing | None (Append-only or Hard/Status-based) | CreatedAt, UpdatedAt | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| cat.ProductVariants | IsActive Flag (Logical Deactivation) | CreatedAt, UpdatedAt | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| cat.Units | IsActive Flag (Logical Deactivation) | CreatedAt, UpdatedAt | Read-Heavy | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| dbo.sysdiagrams | None (Append-only or Hard/Status-based) | None | Read/Write OLTP | UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
