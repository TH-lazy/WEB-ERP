# PurchaseService — 21-25. Cross-Service Integration, Events, Transactions & Concurrency

## 21. Cross-Service References
| Ref ID | Source | Source Entity | Field | Target | Target Entity | Sync Method | Consistency | Failure Handling |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| REL-XSVC-010 | InventoryService | inv.InventoryDocuments | BusinessDocNo (PO-...) | PurchaseService | pur.PurchaseOrders / pur.PurchaseOrderLines | Synchronous HTTP | Partial Failure Risk | Nếu PurchaseService nhận xong nhưng InventoryDb fail -> PO đã cộng ReceivedQty & mở SupplierDebt dù kho chưa nhập! |
| REL-XSVC-011 | PurchaseService | pur.PurchaseOrderLines | VariantRef, ProductRef | ProductService | cat.ProductVariants / cat.Products | Logical Reference + Snapshot | Eventual | Không phát hiện VariantRef không tồn tại ở tầng DB |
| REL-XSVC-012 | PurchaseService | pur.Suppliers / pur.PurchaseOrders / pur.SupplierDebts | OrganizationId | IdentityService | iam.Organizations | Logical Reference | Eventual | Không có FK vật lý xuyên DB |


## 22. API Data Dependencies
- **Outbound HTTP Clients đã đăng ký:** None (Không gọi HTTP outbound sang service khác).
- **Số HTTP Endpoints công bố:** 13 endpoints (qua `ApiGateway :5100`).

## 23. Events (Outbox / Inbox)
- **Messaging Summary:** None (Receives synchronous HTTP POST /api/purchaseorders/record-receipt from InventoryService)
_Không có đối tượng phát hiện (Not Applicable / None Verified)._


## 24. Transactions
- **Local Transaction:** Toàn bộ thao tác ghi đa bảng được bọc trong `BEGIN TRAN ... COMMIT TRAN` với `SET NOCOUNT ON; SET XACT_ABORT ON;` tại Stored Procedure.
- **Distributed Transaction:** Không sử dụng 2PC/DTC; sử dụng HTTP Saga / Outbox Event Bridge (chi tiết xem [DISTRIBUTED_TRANSACTIONS.md](../../integration/DISTRIBUTED_TRANSACTIONS.md)).

## 25. Concurrency
- **Optimistic Concurrency:** 0/6 bảng có cột `ROWVERSION`.
- **Pessimistic Concurrency:** Sử dụng `WITH (UPDLOCK, HOLDLOCK)` hoặc `WITH (UPDLOCK, READPAST, ROWLOCK)` trong các SP nhạy cảm về số dư/hàng đợi.
