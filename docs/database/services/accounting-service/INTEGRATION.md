# AccountingService — 21-25. Cross-Service Integration, Events, Transactions & Concurrency

## 21. Cross-Service References
| Ref ID | Source | Source Entity | Field | Target | Target Entity | Sync Method | Consistency | Failure Handling |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| REL-XSVC-008 | OrderService | msg.OutboxMessages (OrderPaid / OrderReturned) | OrderNo, GrandTotal, PaidAmount, TaxAmount, CogsAmount | AccountingService | acc.JournalEntries / acc.JournalLines | HTTP Event Bridge + msg.InboxMessages | Eventual (At-most-once risk!) | OutboxRelayWorker nuốt exception AccountingService trong catch{} rồi vẫn đánh dấu Processed -> nguy cơ mất bút toán GL! |
| REL-XSVC-016 | AccountingService | acc.JournalEntries | OrganizationId, ReferenceNo | IdentityService / OrderService | iam.Organizations / ord.SalesOrders | Async Event Bridge + Logical Ref | Eventual | Chưa có cơ chế đối soát tự động (Reconciliation job) giữa OrderDb và AccountingDb |


## 22. API Data Dependencies
- **Outbound HTTP Clients đã đăng ký:** None (Không gọi HTTP outbound sang service khác).
- **Số HTTP Endpoints công bố:** 7 endpoints (qua `ApiGateway :5100`).

## 23. Events (Outbox / Inbox)
- **Messaging Summary:** Consumer: HTTP Event Bridge (/api/accounting/events/order-paid, /api/accounting/events/order-returned) with msg.InboxMessages deduplication
| Event ID | Event Name | Producer | Consumers | Transport | Idempotency |
| --- | --- | --- | --- | --- | --- |
| EVT-ORD-001 | OrderPaid | OrderService (PaymentAppService -> Shop_OrderDb.msg.OutboxMessages -> OutboxRelayWorker) | CrmService (/api/events/order-paid), AccountingService (/api/accounting/events/order-paid), PlatformService (/api/notifications/events), RabbitMQ (amq.topic nếu bật) | RabbitMQ exchange amq.topic routingKey='OrderPaid' + Direct HTTP Event Bridge | msg.InboxMessages (PK MessageId) tại Shop_CrmDb, Shop_AccountingDb, Shop_PlatformDb |
| EVT-ORD-002 | OrderReturned | OrderService (OrderAppService.CreateReturnAsync -> Shop_OrderDb.msg.OutboxMessages -> OutboxRelayWorker) | CrmService (/api/events/order-returned -> Loyalty Clawback), AccountingService (/api/accounting/events/order-returned -> Bút toán đảo doanh thu), PlatformService (/api/notifications/events) | RabbitMQ exchange amq.topic routingKey='OrderReturned' + Direct HTTP Event Bridge | msg.InboxMessages (PK MessageId) tại Shop_CrmDb, Shop_AccountingDb, Shop_PlatformDb |


## 24. Transactions
- **Local Transaction:** Toàn bộ thao tác ghi đa bảng được bọc trong `BEGIN TRAN ... COMMIT TRAN` với `SET NOCOUNT ON; SET XACT_ABORT ON;` tại Stored Procedure.
- **Distributed Transaction:** Không sử dụng 2PC/DTC; sử dụng HTTP Saga / Outbox Event Bridge (chi tiết xem [DISTRIBUTED_TRANSACTIONS.md](../../integration/DISTRIBUTED_TRANSACTIONS.md)).

## 25. Concurrency
- **Optimistic Concurrency:** 0/4 bảng có cột `ROWVERSION`.
- **Pessimistic Concurrency:** Sử dụng `WITH (UPDLOCK, HOLDLOCK)` hoặc `WITH (UPDLOCK, READPAST, ROWLOCK)` trong các SP nhạy cảm về số dư/hàng đợi.
