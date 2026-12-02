# OrderService — 21-25. Cross-Service Integration, Events, Transactions & Concurrency

## 21. Cross-Service References
| Ref ID | Source | Source Entity | Field | Target | Target Entity | Sync Method | Consistency | Failure Handling |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| REL-XSVC-004 | OrderService | ord.SalesOrders | OrganizationId | IdentityService | iam.Organizations | Logical Reference | Eventual | Webhook IPN hiện enqueue OrderPaid với organizationId = Guid.Empty (PaymentAppService.cs:L209) |
| REL-XSVC-005 | OrderService | ord.SalesOrderLines | VariantRef, WarehouseRef | InventoryService | inv.InventoryBalances | Synchronous HTTP + Compensating Calls | Eventual (Saga) | Compensation trong catch{} dạng best-effort; nếu mạng lỗi có thể để lại tồn giữ chỗ mồ côi |
| REL-XSVC-006 | OrderService | ord.SalesOrderLines | UnitCostSnapshot | InventoryService | inv.InventoryBalances | Synchronous HTTP (Best-effort) | Eventual / Fallback 0.72 | Nếu lỗi hoặc chưa ship, UnitCostSnapshot = NULL (13/13 dòng hiện tại = NULL -> fallback 0.72*UnitPrice) |
| REL-XSVC-007 | OrderService | ord.SalesOrders | CustomerRef | CrmService | crm.Customers | Async HTTP Event Bridge (Outbox -> Inbox) | Eventual | Nếu CustomerRef không khớp CustomerCode/Phone/FullName -> bỏ qua không mở công nợ AR! |
| REL-XSVC-008 | OrderService | msg.OutboxMessages (OrderPaid / OrderReturned) | OrderNo, GrandTotal, PaidAmount, TaxAmount, CogsAmount | AccountingService | acc.JournalEntries / acc.JournalLines | HTTP Event Bridge + msg.InboxMessages | Eventual (At-most-once risk!) | OutboxRelayWorker nuốt exception AccountingService trong catch{} rồi vẫn đánh dấu Processed -> nguy cơ mất bút toán GL! |
| REL-XSVC-009 | OrderService | msg.OutboxMessages (OrderPaid / OrderReturned) | OrderNo, OrganizationId, MessageId | PlatformService | ntf.Notifications | HTTP Event Bridge + msg.InboxMessages | Eventual (Best-effort) | Lỗi HTTP bị nuốt trong catch{}; bỏ qua thông báo nếu PlatformService offline |
| REL-XSVC-016 | AccountingService | acc.JournalEntries | OrganizationId, ReferenceNo | IdentityService / OrderService | iam.Organizations / ord.SalesOrders | Async Event Bridge + Logical Ref | Eventual | Chưa có cơ chế đối soát tự động (Reconciliation job) giữa OrderDb và AccountingDb |


## 22. API Data Dependencies
- **Outbound HTTP Clients đã đăng ký:** `AccountingApi`, `CrmApi`, `InventoryApi`, `PlatformApi`.
- **Số HTTP Endpoints công bố:** 15 endpoints (qua `ApiGateway :5100`).

## 23. Events (Outbox / Inbox)
- **Messaging Summary:** Producer: msg.OutboxMessages (OrderPaid, OrderReturned) + HTTP Event Bridge; msg.InboxMessages table present (0 rows)
| Event ID | Event Name | Producer | Consumers | Transport | Idempotency |
| --- | --- | --- | --- | --- | --- |
| EVT-ORD-001 | OrderPaid | OrderService (PaymentAppService -> Shop_OrderDb.msg.OutboxMessages -> OutboxRelayWorker) | CrmService (/api/events/order-paid), AccountingService (/api/accounting/events/order-paid), PlatformService (/api/notifications/events), RabbitMQ (amq.topic nếu bật) | RabbitMQ exchange amq.topic routingKey='OrderPaid' + Direct HTTP Event Bridge | msg.InboxMessages (PK MessageId) tại Shop_CrmDb, Shop_AccountingDb, Shop_PlatformDb |
| EVT-ORD-002 | OrderReturned | OrderService (OrderAppService.CreateReturnAsync -> Shop_OrderDb.msg.OutboxMessages -> OutboxRelayWorker) | CrmService (/api/events/order-returned -> Loyalty Clawback), AccountingService (/api/accounting/events/order-returned -> Bút toán đảo doanh thu), PlatformService (/api/notifications/events) | RabbitMQ exchange amq.topic routingKey='OrderReturned' + Direct HTTP Event Bridge | msg.InboxMessages (PK MessageId) tại Shop_CrmDb, Shop_AccountingDb, Shop_PlatformDb |


## 24. Transactions
- **Local Transaction:** Toàn bộ thao tác ghi đa bảng được bọc trong `BEGIN TRAN ... COMMIT TRAN` với `SET NOCOUNT ON; SET XACT_ABORT ON;` tại Stored Procedure.
- **Distributed Transaction:** Không sử dụng 2PC/DTC; sử dụng HTTP Saga / Outbox Event Bridge (chi tiết xem [DISTRIBUTED_TRANSACTIONS.md](../../integration/DISTRIBUTED_TRANSACTIONS.md)).

## 25. Concurrency
- **Optimistic Concurrency:** 2/14 bảng có cột `ROWVERSION`.
- **Pessimistic Concurrency:** Sử dụng `WITH (UPDLOCK, HOLDLOCK)` hoặc `WITH (UPDLOCK, READPAST, ROWLOCK)` trong các SP nhạy cảm về số dư/hàng đợi.
