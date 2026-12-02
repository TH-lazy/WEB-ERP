# OrderService — Data Model, Master Data & Reference Data

## 9. Conceptual Data Model
- **Bounded Context:** Order-to-Cash (O2C), Sales Orders, Payments, Refunds, Shipments, Returns & Invoices
- **Aggregate Roots chính:** `ord.Payments`, `ord.SalesOrders`.
- Toàn bộ thực thể thuộc miền `OrderService` được cô lập hoàn toàn trong `Shop_OrderDb`, chỉ giao tiếp với các miền khác qua mã tham chiếu logic (`OrganizationId`, `VariantRef`, `ProductRef`, `OrderNo`...) hoặc sự kiện Outbox/Inbox.

## 10. Logical Data Model
- Chuẩn hóa **3NF** cho các thực thể cốt lõi kết hợp **denormalized snapshot columns** tại các bảng giao dịch/bản sao để tránh truy vấn xuyên database (VD: `ProductNameSnapshot`, `UnitCostSnapshot`, `CatalogVariantSnapshots`).
- Tổng số quan hệ khóa ngoại vật lý nội bộ: **16** (chi tiết trong [CONSTRAINTS.md](./CONSTRAINTS.md)).

## 11. Physical Data Model
- Lưu trữ trên SQL Server với Clustered Primary Key (`UNIQUEIDENTIFIER` hoặc `BIGINT IDENTITY`), sử dụng `DATETIME2(0)` chuẩn UTC, `DECIMAL(18,2..4)` cho số liệu tài chính/kho, và `ROWVERSION` cho kiểm soát xung đột đồng thời.
- Các đối tượng lập trình vật lý:
  - **Stored Procedures (23):** `msg.usp_Outbox_GetPendingBatch`, `msg.usp_Outbox_MarkProcessed`, `ord.usp_DeliveryOrder_GetPaged`, `ord.usp_Invoice_GetPaged`, `ord.usp_Invoice_IssueForOrder`, `ord.usp_Order_Cancel`, `ord.usp_Order_Create`, `ord.usp_Order_GetAll`, `ord.usp_Order_GetById`, `ord.usp_Order_GetByIdempotencyKey`, `ord.usp_Order_GetExpiredReserved`, `ord.usp_Order_GetForCancel`, `ord.usp_Order_GetForShip`, `ord.usp_Order_GetPaged`, `ord.usp_Order_Return_Create`, `ord.usp_Order_SetLineUnitCost`, `ord.usp_Order_Ship_Create`, `ord.usp_Outbox_EnqueueEvent`, `ord.usp_Payment_CreateRefund`, `ord.usp_Payment_HandleWebhook`, `ord.usp_Payment_Record`, `ord.usp_Report_DailyClosing`, `ord.usp_Report_SalesAndCogs`
  - **Table-Valued Parameters (3):** `ord.tt_SalesOrderLine`, `ord.tt_SalesReturnLine`, `ord.tt_ShipmentLine`
  - **Views (0):** None
  - **Functions (0):** None
  - **Triggers (0):** None

## 19. Master Data
_Không có đối tượng phát hiện (Not Applicable / None Verified)._


## 20. Reference Data
_Không có đối tượng phát hiện (Not Applicable / None Verified)._
