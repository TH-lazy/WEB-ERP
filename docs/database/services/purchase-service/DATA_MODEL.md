# PurchaseService — Data Model, Master Data & Reference Data

## 9. Conceptual Data Model
- **Bounded Context:** Procure-to-Pay (P2P), Suppliers, Purchase Orders & Accounts Payable (AP)
- **Aggregate Roots chính:** `pur.PurchaseOrders`, `pur.Suppliers`.
- Toàn bộ thực thể thuộc miền `PurchaseService` được cô lập hoàn toàn trong `Shop_PurchaseDb`, chỉ giao tiếp với các miền khác qua mã tham chiếu logic (`OrganizationId`, `VariantRef`, `ProductRef`, `OrderNo`...) hoặc sự kiện Outbox/Inbox.

## 10. Logical Data Model
- Chuẩn hóa **3NF** cho các thực thể cốt lõi kết hợp **denormalized snapshot columns** tại các bảng giao dịch/bản sao để tránh truy vấn xuyên database (VD: `ProductNameSnapshot`, `UnitCostSnapshot`, `CatalogVariantSnapshots`).
- Tổng số quan hệ khóa ngoại vật lý nội bộ: **5** (chi tiết trong [CONSTRAINTS.md](./CONSTRAINTS.md)).

## 11. Physical Data Model
- Lưu trữ trên SQL Server với Clustered Primary Key (`UNIQUEIDENTIFIER` hoặc `BIGINT IDENTITY`), sử dụng `DATETIME2(0)` chuẩn UTC, `DECIMAL(18,2..4)` cho số liệu tài chính/kho, và `ROWVERSION` cho kiểm soát xung đột đồng thời.
- Các đối tượng lập trình vật lý:
  - **Stored Procedures (13):** `pur.usp_PurchaseOrder_Create`, `pur.usp_PurchaseOrder_GetById`, `pur.usp_PurchaseOrder_GetPaged`, `pur.usp_PurchaseOrder_RecordReceipt`, `pur.usp_PurchaseOrder_UpdateStatus`, `pur.usp_Supplier_Create`, `pur.usp_Supplier_GetAll`, `pur.usp_Supplier_Update`, `pur.usp_SupplierCategory_Create`, `pur.usp_SupplierCategory_GetAll`, `pur.usp_SupplierCategory_Update`, `pur.usp_SupplierDebt_GetPaged`, `pur.usp_SupplierDebt_Pay`
  - **Table-Valued Parameters (2):** `pur.tt_PoReceiptLine`, `pur.tt_PurchaseOrderLine`
  - **Views (0):** None
  - **Functions (0):** None
  - **Triggers (0):** None

## 19. Master Data
| Table | Mô tả nghiệp vụ | Tenant Isolation | Approx Rows |
| --- | --- | --- | --- |
| pur.Suppliers | Hồ sơ nhà cung cấp (mã NCC, MST, điều khoản công nợ, hạn mức, SLA rating, lead time, MOQ, tài khoản ngân hàng). | OrganizationId Column (App/SP Filter) | 11 |


## 20. Reference Data
| Table | Mô tả nghiệp vụ | Soft Delete / Active | Approx Rows |
| --- | --- | --- | --- |
| pur.SupplierCategories | Phân loại nhóm nhà cung cấp kèm chính sách kiểm nhận đầu vào (DefaultInspectionPolicy). | IsActive Flag (Logical Deactivation) | 6 |
