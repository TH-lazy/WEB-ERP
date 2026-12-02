# InventoryService — 21-25. Cross-Service Integration, Events, Transactions & Concurrency

## 21. Cross-Service References
| Ref ID | Source | Source Entity | Field | Target | Target Entity | Sync Method | Consistency | Failure Handling |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| REL-XSVC-002 | InventoryService | inv.InventoryBalances / inv.InventoryDocuments / inv.Warehouses | OrganizationId | IdentityService | iam.Organizations | Local Replica (Seed only) | Eventual (No live sync) | Không có sự kiện đồng bộ khi Identity tạo Organization mới -> rủi ro FK miss tại InventoryDb |
| REL-XSVC-003 | InventoryService | inv.InventoryBalances / inv.CatalogVariantSnapshots | VariantRef / ProductRef | ProductService | cat.ProductVariants / cat.Products | Snapshot / Manual API Sync + Seed | Eventual (Manual/Seed) | Nếu Product đổi tên/SKU ở CatalogDb không tự đồng bộ sang InventoryDb (chưa có Catalog Outbox) |
| REL-XSVC-005 | OrderService | ord.SalesOrderLines | VariantRef, WarehouseRef | InventoryService | inv.InventoryBalances | Synchronous HTTP + Compensating Calls | Eventual (Saga) | Compensation trong catch{} dạng best-effort; nếu mạng lỗi có thể để lại tồn giữ chỗ mồ côi |
| REL-XSVC-006 | OrderService | ord.SalesOrderLines | UnitCostSnapshot | InventoryService | inv.InventoryBalances | Synchronous HTTP (Best-effort) | Eventual / Fallback 0.72 | Nếu lỗi hoặc chưa ship, UnitCostSnapshot = NULL (13/13 dòng hiện tại = NULL -> fallback 0.72*UnitPrice) |
| REL-XSVC-010 | InventoryService | inv.InventoryDocuments | BusinessDocNo (PO-...) | PurchaseService | pur.PurchaseOrders / pur.PurchaseOrderLines | Synchronous HTTP | Partial Failure Risk | Nếu PurchaseService nhận xong nhưng InventoryDb fail -> PO đã cộng ReceivedQty & mở SupplierDebt dù kho chưa nhập! |


## 22. API Data Dependencies
- **Outbound HTTP Clients đã đăng ký:** `PurchaseApi`.
- **Số HTTP Endpoints công bố:** 26 endpoints (qua `ApiGateway :5100`).

## 23. Events (Outbox / Inbox)
- **Messaging Summary:** Has msg.OutboxMessages (19 Pending rows at runtime!) & msg.InboxMessages (15 rows), but NO Outbox Relay BackgroundWorker registered in InventoryService!
| Event ID | Event Name | Producer | Consumers | Transport | Idempotency |
| --- | --- | --- | --- | --- | --- |
| EVT-INV-001 | InventoryStockMovementEvents (Orphaned Outbox) | InventoryService SPs (ghi vào Shop_InventoryDb.msg.OutboxMessages — 19 bản ghi đang Pending tại runtime!) | NONE — Không có BackgroundService / OutboxRelayWorker nào trong InventoryService đọc bảng này! | UNCONSUMED (Stuck in Shop_InventoryDb.msg.OutboxMessages) | MessageId UNIQUE trong msg.OutboxMessages |


## 24. Transactions
- **Local Transaction:** Toàn bộ thao tác ghi đa bảng được bọc trong `BEGIN TRAN ... COMMIT TRAN` với `SET NOCOUNT ON; SET XACT_ABORT ON;` tại Stored Procedure.
- **Distributed Transaction:** Không sử dụng 2PC/DTC; sử dụng HTTP Saga / Outbox Event Bridge (chi tiết xem [DISTRIBUTED_TRANSACTIONS.md](../../integration/DISTRIBUTED_TRANSACTIONS.md)).

## 25. Concurrency
- **Optimistic Concurrency:** 3/25 bảng có cột `ROWVERSION`.
- **Pessimistic Concurrency:** Sử dụng `WITH (UPDLOCK, HOLDLOCK)` hoặc `WITH (UPDLOCK, READPAST, ROWLOCK)` trong các SP nhạy cảm về số dư/hàng đợi.
