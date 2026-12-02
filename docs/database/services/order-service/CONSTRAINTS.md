# OrderService — 14. Constraint Specification (`Shop_OrderDb`)

> Tổng số ràng buộc đã xác minh: **104** (PK: 14, FK: 16, UNIQUE: 10, CHECK: 8, DEFAULT: 56).

| Constraint Name | Type | Table | Columns | Referenced Table | Referenced Columns | Delete Behavior | Update Behavior | Rule | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| PK_ord_InboxMessages | PK | msg.InboxMessages | InboxMessageId | - | - | - | - | PK (InboxMessageId) [CLUSTERED] | Shop_OrderDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UQ_ord_Inbox_Idemp | UNIQUE | msg.InboxMessages | MessageId, ConsumerName | - | - | - | - | UNIQUE (MessageId, ConsumerName) [NONCLUSTERED] | Shop_OrderDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_ord_OutboxMessages | PK | msg.OutboxMessages | OutboxMessageId | - | - | - | - | PK (OutboxMessageId) [CLUSTERED] | Shop_OrderDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UQ_ord_Outbox_MsgId | UNIQUE | msg.OutboxMessages | MessageId | - | - | - | - | UNIQUE (MessageId) [NONCLUSTERED] | Shop_OrderDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_ord_OrderPromotions | PK | ord.OrderPromotions | OrderPromotionId | - | - | - | - | PK (OrderPromotionId) [CLUSTERED] | Shop_OrderDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_ord_OrderStatusHistories | PK | ord.OrderStatusHistories | HistoryId | - | - | - | - | PK (HistoryId) [CLUSTERED] | Shop_OrderDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_ord_PaymentRefunds | PK | ord.PaymentRefunds | RefundId | - | - | - | - | PK (RefundId) [CLUSTERED] | Shop_OrderDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UQ_ord_Refunds_Idemp | UNIQUE | ord.PaymentRefunds | IdempotencyKey | - | - | - | - | UNIQUE (IdempotencyKey) [NONCLUSTERED] | Shop_OrderDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_ord_Payments | PK | ord.Payments | PaymentId | - | - | - | - | PK (PaymentId) [CLUSTERED] | Shop_OrderDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UQ_ord_Payments_Idemp | UNIQUE | ord.Payments | IdempotencyKey | - | - | - | - | UNIQUE (IdempotencyKey) [NONCLUSTERED] | Shop_OrderDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_ord_WebhookLogs | PK | ord.PaymentWebhookLogs | WebhookLogId | - | - | - | - | PK (WebhookLogId) [CLUSTERED] | Shop_OrderDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UQ_ord_Webhook_ProviderEvent | UNIQUE | ord.PaymentWebhookLogs | ProviderName, ProviderEventId | - | - | - | - | UNIQUE (ProviderName, ProviderEventId) [NONCLUSTERED] | Shop_OrderDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_ord_SalesInvoices | PK | ord.SalesInvoices | InvoiceId | - | - | - | - | PK (InvoiceId) [CLUSTERED] | Shop_OrderDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UQ_ord_SalesInvoices_No | UNIQUE | ord.SalesInvoices | InvoiceNo | - | - | - | - | UNIQUE (InvoiceNo) [NONCLUSTERED] | Shop_OrderDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_ord_SalesOrderLines | PK | ord.SalesOrderLines | OrderLineId | - | - | - | - | PK (OrderLineId) [CLUSTERED] | Shop_OrderDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_ord_SalesOrders | PK | ord.SalesOrders | OrderId | - | - | - | - | PK (OrderId) [CLUSTERED] | Shop_OrderDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UQ_ord_SalesOrders_Idemp | UNIQUE | ord.SalesOrders | IdempotencyKey | - | - | - | - | UNIQUE (IdempotencyKey) [NONCLUSTERED] | Shop_OrderDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UQ_ord_SalesOrders_No | UNIQUE | ord.SalesOrders | OrderNo | - | - | - | - | UNIQUE (OrderNo) [NONCLUSTERED] | Shop_OrderDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_ord_SalesReturnLines | PK | ord.SalesReturnLines | ReturnLineId | - | - | - | - | PK (ReturnLineId) [CLUSTERED] | Shop_OrderDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_ord_SalesReturns | PK | ord.SalesReturns | ReturnId | - | - | - | - | PK (ReturnId) [CLUSTERED] | Shop_OrderDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UQ_ord_SalesReturns_No | UNIQUE | ord.SalesReturns | ReturnNo | - | - | - | - | UNIQUE (ReturnNo) [NONCLUSTERED] | Shop_OrderDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_ord_ShipmentLines | PK | ord.ShipmentLines | ShipmentLineId | - | - | - | - | PK (ShipmentLineId) [CLUSTERED] | Shop_OrderDb.sys.key_constraints (VERIFIED_RUNTIME) |
| PK_ord_Shipments | PK | ord.Shipments | ShipmentId | - | - | - | - | PK (ShipmentId) [CLUSTERED] | Shop_OrderDb.sys.key_constraints (VERIFIED_RUNTIME) |
| UQ_ord_Shipments_No | UNIQUE | ord.Shipments | ShipmentNo | - | - | - | - | UNIQUE (ShipmentNo) [NONCLUSTERED] | Shop_OrderDb.sys.key_constraints (VERIFIED_RUNTIME) |
| FK_ord_Promos_Order | FK | ord.OrderPromotions | OrderId | ord.SalesOrders | OrderId | NO_ACTION | NO_ACTION | FOREIGN KEY (OrderId) REFERENCES ord.SalesOrders(OrderId) ON DELETE NO_ACTION | Shop_OrderDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ord_StatusHist_Order | FK | ord.OrderStatusHistories | OrderId | ord.SalesOrders | OrderId | NO_ACTION | NO_ACTION | FOREIGN KEY (OrderId) REFERENCES ord.SalesOrders(OrderId) ON DELETE NO_ACTION | Shop_OrderDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ord_Refunds_Order | FK | ord.PaymentRefunds | OrderId | ord.SalesOrders | OrderId | NO_ACTION | NO_ACTION | FOREIGN KEY (OrderId) REFERENCES ord.SalesOrders(OrderId) ON DELETE NO_ACTION | Shop_OrderDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ord_Refunds_Payment | FK | ord.PaymentRefunds | PaymentId | ord.Payments | PaymentId | NO_ACTION | NO_ACTION | FOREIGN KEY (PaymentId) REFERENCES ord.Payments(PaymentId) ON DELETE NO_ACTION | Shop_OrderDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ord_Payments_Order | FK | ord.Payments | OrderId | ord.SalesOrders | OrderId | NO_ACTION | NO_ACTION | FOREIGN KEY (OrderId) REFERENCES ord.SalesOrders(OrderId) ON DELETE NO_ACTION | Shop_OrderDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ord_Invoices_Order | FK | ord.SalesInvoices | OrderId | ord.SalesOrders | OrderId | NO_ACTION | NO_ACTION | FOREIGN KEY (OrderId) REFERENCES ord.SalesOrders(OrderId) ON DELETE NO_ACTION | Shop_OrderDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ord_Invoices_Parent | FK | ord.SalesInvoices | ParentInvoiceId | ord.SalesInvoices | InvoiceId | NO_ACTION | NO_ACTION | FOREIGN KEY (ParentInvoiceId) REFERENCES ord.SalesInvoices(InvoiceId) ON DELETE NO_ACTION | Shop_OrderDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ord_OrderLines_Order | FK | ord.SalesOrderLines | OrderId | ord.SalesOrders | OrderId | NO_ACTION | NO_ACTION | FOREIGN KEY (OrderId) REFERENCES ord.SalesOrders(OrderId) ON DELETE NO_ACTION | Shop_OrderDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ord_SalesOrders_Exchange | FK | ord.SalesOrders | OriginalOrderId | ord.SalesOrders | OrderId | NO_ACTION | NO_ACTION | FOREIGN KEY (OriginalOrderId) REFERENCES ord.SalesOrders(OrderId) ON DELETE NO_ACTION | Shop_OrderDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ord_RetLines_OrdLine | FK | ord.SalesReturnLines | OrderLineId | ord.SalesOrderLines | OrderLineId | NO_ACTION | NO_ACTION | FOREIGN KEY (OrderLineId) REFERENCES ord.SalesOrderLines(OrderLineId) ON DELETE NO_ACTION | Shop_OrderDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ord_RetLines_Ret | FK | ord.SalesReturnLines | ReturnId | ord.SalesReturns | ReturnId | NO_ACTION | NO_ACTION | FOREIGN KEY (ReturnId) REFERENCES ord.SalesReturns(ReturnId) ON DELETE NO_ACTION | Shop_OrderDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ord_Returns_Exchange | FK | ord.SalesReturns | ExchangeOrderId | ord.SalesOrders | OrderId | NO_ACTION | NO_ACTION | FOREIGN KEY (ExchangeOrderId) REFERENCES ord.SalesOrders(OrderId) ON DELETE NO_ACTION | Shop_OrderDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ord_Returns_Order | FK | ord.SalesReturns | OrderId | ord.SalesOrders | OrderId | NO_ACTION | NO_ACTION | FOREIGN KEY (OrderId) REFERENCES ord.SalesOrders(OrderId) ON DELETE NO_ACTION | Shop_OrderDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ord_ShipLines_OrderLine | FK | ord.ShipmentLines | OrderLineId | ord.SalesOrderLines | OrderLineId | NO_ACTION | NO_ACTION | FOREIGN KEY (OrderLineId) REFERENCES ord.SalesOrderLines(OrderLineId) ON DELETE NO_ACTION | Shop_OrderDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ord_ShipLines_Ship | FK | ord.ShipmentLines | ShipmentId | ord.Shipments | ShipmentId | NO_ACTION | NO_ACTION | FOREIGN KEY (ShipmentId) REFERENCES ord.Shipments(ShipmentId) ON DELETE NO_ACTION | Shop_OrderDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| FK_ord_Shipments_Order | FK | ord.Shipments | OrderId | ord.SalesOrders | OrderId | NO_ACTION | NO_ACTION | FOREIGN KEY (OrderId) REFERENCES ord.SalesOrders(OrderId) ON DELETE NO_ACTION | Shop_OrderDb.sys.foreign_keys (VERIFIED_RUNTIME) |
| CK_ord_Refunds_Amount | CHECK | ord.PaymentRefunds | RefundAmount | - | - | - | - | ([RefundAmount]>(0)) | Shop_OrderDb.sys.check_constraints (VERIFIED_RUNTIME) |
| CK_ord_Payments_Expected | CHECK | ord.Payments | ExpectedAmount | - | - | - | - | ([ExpectedAmount]>(0)) | Shop_OrderDb.sys.check_constraints (VERIFIED_RUNTIME) |
| CK_ord_Payments_RefundBound | CHECK | ord.Payments | (table-level) | - | - | - | - | ([RefundedAmount]>=(0) AND [RefundedAmount]<=[ActualReceivedAmount]) | Shop_OrderDb.sys.check_constraints (VERIFIED_RUNTIME) |
| CK_ord_OrderLines_Qty | CHECK | ord.SalesOrderLines | Qty | - | - | - | - | ([Qty]>(0)) | Shop_OrderDb.sys.check_constraints (VERIFIED_RUNTIME) |
| CK_ord_OrderLines_QtyBounds | CHECK | ord.SalesOrderLines | (table-level) | - | - | - | - | ([ShippedQty]>=(0) AND [CancelledQty]>=(0) AND [ReturnedQty]>=(0) AND ([ShippedQty]+[CancelledQty])<=[Qty] AND [ReturnedQty]<=[ShippedQty]) | Shop_OrderDb.sys.check_constraints (VERIFIED_RUNTIME) |
| CK_ord_SalesOrders_NonNeg | CHECK | ord.SalesOrders | (table-level) | - | - | - | - | ([SubTotal]>=(0) AND [GrandTotal]>=(0) AND [PaidAmount]>=(0) AND [RefundedAmount]>=(0)) | Shop_OrderDb.sys.check_constraints (VERIFIED_RUNTIME) |
| CK_ord_RetLines_Qty | CHECK | ord.SalesReturnLines | ReturnQty | - | - | - | - | ([ReturnQty]>(0)) | Shop_OrderDb.sys.check_constraints (VERIFIED_RUNTIME) |
| CK_ord_ShipLines_Qty | CHECK | ord.ShipmentLines | ShippedQty | - | - | - | - | ([ShippedQty]>(0)) | Shop_OrderDb.sys.check_constraints (VERIFIED_RUNTIME) |
| DF__InboxMess__Recei__1AD3FDA4 | DEFAULT | msg.InboxMessages | ReceivedOnUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__InboxMess__Statu__1BC821DD | DEFAULT | msg.InboxMessages | Status | - | - | - | - | DEFAULT ('Processed') | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__OutboxMes__Occur__151B244E | DEFAULT | msg.OutboxMessages | OccurredOnUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__OutboxMes__Statu__160F4887 | DEFAULT | msg.OutboxMessages | Status | - | - | - | - | DEFAULT ('Pending') | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__OutboxMes__Retry__17036CC0 | DEFAULT | msg.OutboxMessages | RetryCount | - | - | - | - | DEFAULT ((0)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__OrderProm__Disco__4AB81AF0 | DEFAULT | ord.OrderPromotions | DiscountScope | - | - | - | - | DEFAULT ('ORDER') | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__OrderProm__Disco__4BAC3F29 | DEFAULT | ord.OrderPromotions | DiscountAmount | - | - | - | - | DEFAULT ((0)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__OrderProm__Appli__4CA06362 | DEFAULT | ord.OrderPromotions | AppliedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__OrderStat__Chang__46E78A0C | DEFAULT | ord.OrderStatusHistories | ChangedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PaymentRe__Refun__73BA3083 | DEFAULT | ord.PaymentRefunds | RefundStatus | - | - | - | - | DEFAULT ('PENDING') | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PaymentRe__Creat__74AE54BC | DEFAULT | ord.PaymentRefunds | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Payments__Paymen__5CD6CB2B | DEFAULT | ord.Payments | PaymentStatus | - | - | - | - | DEFAULT ('PENDING') | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Payments__Curren__5DCAEF64 | DEFAULT | ord.Payments | CurrencyCode | - | - | - | - | DEFAULT ('VND') | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Payments__Actual__5FB337D6 | DEFAULT | ord.Payments | ActualReceivedAmount | - | - | - | - | DEFAULT ((0)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Payments__Gatewa__60A75C0F | DEFAULT | ord.Payments | GatewayFee | - | - | - | - | DEFAULT ((0)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Payments__Refund__619B8048 | DEFAULT | ord.Payments | RefundedAmount | - | - | - | - | DEFAULT ((0)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Payments__Create__628FA481 | DEFAULT | ord.Payments | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PaymentWe__Signa__787EE5A0 | DEFAULT | ord.PaymentWebhookLogs | SignatureValid | - | - | - | - | DEFAULT ((0)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PaymentWe__Proce__797309D9 | DEFAULT | ord.PaymentWebhookLogs | ProcessedStatus | - | - | - | - | DEFAULT ('RECEIVED') | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__PaymentWe__Recei__7A672E12 | DEFAULT | ord.PaymentWebhookLogs | ReceivedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesInvo__Invoi__0E6E26BF | DEFAULT | ord.SalesInvoices | InvoiceType | - | - | - | - | DEFAULT ('ORIGINAL') | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesInvo__Invoi__0F624AF8 | DEFAULT | ord.SalesInvoices | InvoiceStatus | - | - | - | - | DEFAULT ('ISSUED') | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesInvo__PaidA__10566F31 | DEFAULT | ord.SalesInvoices | PaidAmount | - | - | - | - | DEFAULT ((0)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesInvo__Issue__114A936A | DEFAULT | ord.SalesInvoices | IssuedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesOrde__UnitC__398D8EEE | DEFAULT | ord.SalesOrderLines | UnitCodeSnapshot | - | - | - | - | DEFAULT ('PCS') | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesOrde__Shipp__3B75D760 | DEFAULT | ord.SalesOrderLines | ShippedQty | - | - | - | - | DEFAULT ((0)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesOrde__Cance__3C69FB99 | DEFAULT | ord.SalesOrderLines | CancelledQty | - | - | - | - | DEFAULT ((0)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesOrde__Retur__3D5E1FD2 | DEFAULT | ord.SalesOrderLines | ReturnedQty | - | - | - | - | DEFAULT ((0)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesOrde__LineD__3E52440B | DEFAULT | ord.SalesOrderLines | LineDiscount | - | - | - | - | DEFAULT ((0)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesOrde__Alloc__3F466844 | DEFAULT | ord.SalesOrderLines | AllocatedOrderDiscount | - | - | - | - | DEFAULT ((0)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesOrde__TaxRa__403A8C7D | DEFAULT | ord.SalesOrderLines | TaxRate | - | - | - | - | DEFAULT ((10)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesOrde__TaxAm__412EB0B6 | DEFAULT | ord.SalesOrderLines | TaxAmount | - | - | - | - | DEFAULT ((0)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesOrde__Creat__4222D4EF | DEFAULT | ord.SalesOrderLines | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesOrde__Chann__276EDEB3 | DEFAULT | ord.SalesOrders | Channel | - | - | - | - | DEFAULT ('POS') | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesOrde__Order__286302EC | DEFAULT | ord.SalesOrders | OrderStatus | - | - | - | - | DEFAULT ('PENDING_RESERVE') | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesOrde__Payme__29572725 | DEFAULT | ord.SalesOrders | PaymentStatus | - | - | - | - | DEFAULT ('UNPAID') | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesOrde__Curre__2A4B4B5E | DEFAULT | ord.SalesOrders | CurrencyCode | - | - | - | - | DEFAULT ('VND') | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesOrde__Excha__2B3F6F97 | DEFAULT | ord.SalesOrders | ExchangeRate | - | - | - | - | DEFAULT ((1)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesOrde__SubTo__2C3393D0 | DEFAULT | ord.SalesOrders | SubTotal | - | - | - | - | DEFAULT ((0)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesOrde__LineD__2D27B809 | DEFAULT | ord.SalesOrders | LineDiscountTotal | - | - | - | - | DEFAULT ((0)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesOrde__Order__2E1BDC42 | DEFAULT | ord.SalesOrders | OrderDiscountAmount | - | - | - | - | DEFAULT ((0)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesOrde__Shipp__2F10007B | DEFAULT | ord.SalesOrders | ShippingFee | - | - | - | - | DEFAULT ((0)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesOrde__TaxAm__300424B4 | DEFAULT | ord.SalesOrders | TaxAmount | - | - | - | - | DEFAULT ((0)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesOrde__Grand__30F848ED | DEFAULT | ord.SalesOrders | GrandTotal | - | - | - | - | DEFAULT ((0)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesOrde__PaidA__31EC6D26 | DEFAULT | ord.SalesOrders | PaidAmount | - | - | - | - | DEFAULT ((0)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesOrde__Refun__32E0915F | DEFAULT | ord.SalesOrders | RefundedAmount | - | - | - | - | DEFAULT ((0)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesOrde__Creat__33D4B598 | DEFAULT | ord.SalesOrders | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesOrde__Updat__34C8D9D1 | DEFAULT | ord.SalesOrders | UpdatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesRetu__Refun__07C12930 | DEFAULT | ord.SalesReturnLines | RefundLineAmount | - | - | - | - | DEFAULT ((0)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesRetu__Resto__08B54D69 | DEFAULT | ord.SalesReturnLines | RestockType | - | - | - | - | DEFAULT ('SELLABLE') | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesRetu__Retur__00200768 | DEFAULT | ord.SalesReturns | ReturnStatus | - | - | - | - | DEFAULT ('APPROVED') | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesRetu__Refun__01142BA1 | DEFAULT | ord.SalesReturns | RefundAmount | - | - | - | - | DEFAULT ((0)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__SalesRetu__Creat__02084FDA | DEFAULT | ord.SalesReturns | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Shipments__Shipm__5165187F | DEFAULT | ord.Shipments | ShipmentStatus | - | - | - | - | DEFAULT ('PACKING') | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Shipments__CodAm__52593CB8 | DEFAULT | ord.Shipments | CodAmount | - | - | - | - | DEFAULT ((0)) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
| DF__Shipments__Creat__534D60F1 | DEFAULT | ord.Shipments | CreatedAtUtc | - | - | - | - | DEFAULT (sysutcdatetime()) | Shop_OrderDb.sys.default_constraints (VERIFIED_RUNTIME) |
