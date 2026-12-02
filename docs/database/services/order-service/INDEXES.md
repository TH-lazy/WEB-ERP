# OrderService — 15. Index Specification (`Shop_OrderDb`)

> Tổng số Index đã xác minh: **30** (`VERIFIED_RUNTIME`).
> *Lưu ý phân tích hiệu năng:* Không có thống kê workload production / execution plan tại môi trường local; mọi nhận định tối ưu được đánh dấu là `Static Analysis / Performance Risk Candidate`.

| Index Name | Table | Key Columns | Included Columns | Sort Order | Unique | Filter | Query Purpose | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| PK_ord_InboxMessages | msg.InboxMessages | InboxMessageId | - | InboxMessageId ASC | YES | - | Primary Key Clustered/Lookup | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| UQ_ord_Inbox_Idemp | msg.InboxMessages | MessageId, ConsumerName | - | MessageId ASC, ConsumerName ASC | YES | - | Unique Constraint Enforcement | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_ord_OutboxMessages | msg.OutboxMessages | OutboxMessageId | - | OutboxMessageId ASC | YES | - | Primary Key Clustered/Lookup | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| UQ_ord_Outbox_MsgId | msg.OutboxMessages | MessageId | - | MessageId ASC | YES | - | Unique Constraint Enforcement | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_ord_OrderPromotions | ord.OrderPromotions | OrderPromotionId | - | OrderPromotionId ASC | YES | - | Primary Key Clustered/Lookup | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_ord_OrderStatusHistories | ord.OrderStatusHistories | HistoryId | - | HistoryId ASC | YES | - | Primary Key Clustered/Lookup | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_ord_PaymentRefunds | ord.PaymentRefunds | RefundId | - | RefundId ASC | YES | - | Primary Key Clustered/Lookup | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| UQ_ord_Refunds_Idemp | ord.PaymentRefunds | IdempotencyKey | - | IdempotencyKey ASC | YES | - | Unique Constraint Enforcement | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_ord_Payments | ord.Payments | PaymentId | - | PaymentId ASC | YES | - | Primary Key Clustered/Lookup | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| UQ_ord_Payments_Idemp | ord.Payments | IdempotencyKey | - | IdempotencyKey ASC | YES | - | Unique Constraint Enforcement | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_ord_Payments_OrderCreated | ord.Payments | OrderId, CreatedAtUtc | PaymentMethod, PaymentStatus, ActualReceivedAmount, RefundedAmount | OrderId ASC, CreatedAtUtc DESC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_ord_WebhookLogs | ord.PaymentWebhookLogs | WebhookLogId | - | WebhookLogId ASC | YES | - | Primary Key Clustered/Lookup | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| UQ_ord_Webhook_ProviderEvent | ord.PaymentWebhookLogs | ProviderName, ProviderEventId | - | ProviderName ASC, ProviderEventId ASC | YES | - | Unique Constraint Enforcement | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_ord_SalesInvoices | ord.SalesInvoices | InvoiceId | - | InvoiceId ASC | YES | - | Primary Key Clustered/Lookup | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| UQ_ord_SalesInvoices_No | ord.SalesInvoices | InvoiceNo | - | InvoiceNo ASC | YES | - | Unique Constraint Enforcement | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_ord_SalesOrderLines | ord.SalesOrderLines | OrderLineId | - | OrderLineId ASC | YES | - | Primary Key Clustered/Lookup | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_ord_OrderLines_Order | ord.SalesOrderLines | OrderId, LineNumber | - | OrderId ASC, LineNumber ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_ord_SalesOrders | ord.SalesOrders | OrderId | - | OrderId ASC | YES | - | Primary Key Clustered/Lookup | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| UQ_ord_SalesOrders_Idemp | ord.SalesOrders | IdempotencyKey | - | IdempotencyKey ASC | YES | - | Unique Constraint Enforcement | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| UQ_ord_SalesOrders_No | ord.SalesOrders | OrderNo | - | OrderNo ASC | YES | - | Unique Constraint Enforcement | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_ord_SalesOrders_Status_Exp | ord.SalesOrders | OrderStatus, ExpiresAtUtc | - | OrderStatus ASC, ExpiresAtUtc ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_ord_SalesOrders_Created | ord.SalesOrders | CreatedAtUtc | - | CreatedAtUtc DESC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_ord_SalesOrders_Keyset | ord.SalesOrders | CreatedAtUtc, OrderId | OrderNo, Channel, OrderStatus, PaymentStatus, GrandTotal, CustomerName | CreatedAtUtc DESC, OrderId ASC | NO | - | Query Acceleration / FK & Filter Lookup | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| IX_ord_SalesOrders_Phone | ord.SalesOrders | CustomerPhone | - | CustomerPhone ASC | NO | ([CustomerPhone] IS NOT NULL) | Filtered Unique / Partial Index | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_ord_SalesReturnLines | ord.SalesReturnLines | ReturnLineId | - | ReturnLineId ASC | YES | - | Primary Key Clustered/Lookup | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_ord_SalesReturns | ord.SalesReturns | ReturnId | - | ReturnId ASC | YES | - | Primary Key Clustered/Lookup | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| UQ_ord_SalesReturns_No | ord.SalesReturns | ReturnNo | - | ReturnNo ASC | YES | - | Unique Constraint Enforcement | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_ord_ShipmentLines | ord.ShipmentLines | ShipmentLineId | - | ShipmentLineId ASC | YES | - | Primary Key Clustered/Lookup | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| PK_ord_Shipments | ord.Shipments | ShipmentId | - | ShipmentId ASC | YES | - | Primary Key Clustered/Lookup | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
| UQ_ord_Shipments_No | ord.Shipments | ShipmentNo | - | ShipmentNo ASC | YES | - | Unique Constraint Enforcement | Shop_OrderDb.sys.indexes (VERIFIED_RUNTIME) |
