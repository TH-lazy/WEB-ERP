# OrderService — 12. Entity Relationship Diagram (ERD)

> Sơ đồ dưới đây chỉ biểu diễn **Khóa ngoại vật lý (Physical Foreign Keys)** nội bộ của `Shop_OrderDb`. Các tham chiếu logic xuyên service KHÔNG được vẽ thành FK vật lý (xem mục 21 tại [INTEGRATION.md](./INTEGRATION.md)).

```mermaid
erDiagram
    msg_InboxMessages {
        bigint InboxMessageId PK
        uniqueidentifier MessageId
        varchar EventName
        varchar ConsumerName
        nvarchar Payload
        varchar Status
    }
    msg_OutboxMessages {
        bigint OutboxMessageId PK
        uniqueidentifier MessageId
        varchar EventName
        varchar AggregateType
        varchar AggregateId
        varchar Status
    }
    ord_OrderPromotions {
        uniqueidentifier OrderPromotionId PK
        uniqueidentifier OrderId FK
        varchar PromotionCode
        nvarchar PromotionName
        varchar DiscountScope
    }
    ord_OrderStatusHistories {
        bigint HistoryId PK
        uniqueidentifier OrderId FK
        varchar FromStatus
        varchar ToStatus
        nvarchar Reason
    }
    ord_PaymentRefunds {
        uniqueidentifier RefundId PK
        uniqueidentifier PaymentId FK
        uniqueidentifier OrderId FK
        uniqueidentifier ReturnId
        uniqueidentifier IdempotencyKey
    }
    ord_Payments {
        uniqueidentifier PaymentId PK
        uniqueidentifier OrderId FK
        uniqueidentifier IdempotencyKey
        varchar PaymentMethod
        varchar ProviderName
        timestamp RowVersion
    }
    ord_PaymentWebhookLogs {
        bigint WebhookLogId PK
        varchar ProviderName
        varchar ProviderEventId
        varchar OrderNo
        bit SignatureValid
    }
    ord_SalesInvoices {
        uniqueidentifier InvoiceId PK
        varchar InvoiceNo
        uniqueidentifier OrderId FK
        uniqueidentifier ParentInvoiceId FK
        varchar InvoiceType
    }
    ord_SalesOrderLines {
        uniqueidentifier OrderLineId PK
        uniqueidentifier OrderId FK
        int LineNumber
        varchar WarehouseRef
        uniqueidentifier ProductRef
    }
    ord_SalesOrders {
        uniqueidentifier OrderId PK
        varchar OrderNo
        uniqueidentifier IdempotencyKey
        uniqueidentifier OriginalOrderId FK
        varchar Channel
        uniqueidentifier OrganizationId
        varchar OrderStatus
        timestamp RowVersion
    }
    ord_SalesReturnLines {
        uniqueidentifier ReturnLineId PK
        uniqueidentifier ReturnId FK
        uniqueidentifier OrderLineId FK
        varchar WarehouseRef
        uniqueidentifier VariantRef
    }
    ord_SalesReturns {
        uniqueidentifier ReturnId PK
        varchar ReturnNo
        uniqueidentifier OrderId FK
        uniqueidentifier ExchangeOrderId FK
        varchar ReturnStatus
    }
    ord_ShipmentLines {
        uniqueidentifier ShipmentLineId PK
        uniqueidentifier ShipmentId FK
        uniqueidentifier OrderLineId FK
        uniqueidentifier VariantRef
        varchar SkuCode
    }
    ord_Shipments {
        uniqueidentifier ShipmentId PK
        varchar ShipmentNo
        uniqueidentifier OrderId FK
        varchar WarehouseRef
        varchar CarrierCode
    }
    ord_SalesOrders ||--}| ord_OrderPromotions : "OrderId"
    ord_SalesOrders ||--}| ord_OrderStatusHistories : "OrderId"
    ord_SalesOrders ||--}| ord_PaymentRefunds : "OrderId"
    ord_Payments ||--}| ord_PaymentRefunds : "PaymentId"
    ord_SalesOrders ||--}| ord_Payments : "OrderId"
    ord_SalesOrders ||--}| ord_SalesInvoices : "OrderId"
    ord_SalesInvoices ||--o{ ord_SalesInvoices : "ParentInvoiceId"
    ord_SalesOrders ||--}| ord_SalesOrderLines : "OrderId"
    ord_SalesOrders ||--o{ ord_SalesOrders : "OriginalOrderId"
    ord_SalesOrderLines ||--}| ord_SalesReturnLines : "OrderLineId"
    ord_SalesReturns ||--}| ord_SalesReturnLines : "ReturnId"
    ord_SalesOrders ||--o{ ord_SalesReturns : "ExchangeOrderId"
    ord_SalesOrders ||--}| ord_SalesReturns : "OrderId"
    ord_SalesOrderLines ||--}| ord_ShipmentLines : "OrderLineId"
    ord_Shipments ||--}| ord_ShipmentLines : "ShipmentId"
    ord_SalesOrders ||--}| ord_Shipments : "OrderId"
```

## Danh sách Quan hệ Khóa ngoại Vật lý (16 quan hệ)

| Source Table | Source Columns | Target Table | Target Columns | Cardinality | Optional | Kind | Delete Behavior |
| --- | --- | --- | --- | --- | --- | --- | --- |
| ord.OrderPromotions | OrderId | ord.SalesOrders | OrderId | 1..N : 1 | No | Physical FK | NO_ACTION |
| ord.OrderStatusHistories | OrderId | ord.SalesOrders | OrderId | 1..N : 1 | No | Physical FK | NO_ACTION |
| ord.PaymentRefunds | OrderId | ord.SalesOrders | OrderId | 1..N : 1 | No | Physical FK | NO_ACTION |
| ord.PaymentRefunds | PaymentId | ord.Payments | PaymentId | 1..N : 1 | No | Physical FK | NO_ACTION |
| ord.Payments | OrderId | ord.SalesOrders | OrderId | 1..N : 1 | No | Physical FK | NO_ACTION |
| ord.SalesInvoices | OrderId | ord.SalesOrders | OrderId | 1..N : 1 | No | Physical FK | NO_ACTION |
| ord.SalesInvoices | ParentInvoiceId | ord.SalesInvoices | InvoiceId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
| ord.SalesOrderLines | OrderId | ord.SalesOrders | OrderId | 1..N : 1 | No | Physical FK | NO_ACTION |
| ord.SalesOrders | OriginalOrderId | ord.SalesOrders | OrderId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
| ord.SalesReturnLines | OrderLineId | ord.SalesOrderLines | OrderLineId | 1..N : 1 | No | Physical FK | NO_ACTION |
| ord.SalesReturnLines | ReturnId | ord.SalesReturns | ReturnId | 1..N : 1 | No | Physical FK | NO_ACTION |
| ord.SalesReturns | ExchangeOrderId | ord.SalesOrders | OrderId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
| ord.SalesReturns | OrderId | ord.SalesOrders | OrderId | 1..N : 1 | No | Physical FK | NO_ACTION |
| ord.ShipmentLines | OrderLineId | ord.SalesOrderLines | OrderLineId | 1..N : 1 | No | Physical FK | NO_ACTION |
| ord.ShipmentLines | ShipmentId | ord.Shipments | ShipmentId | 1..N : 1 | No | Physical FK | NO_ACTION |
| ord.Shipments | OrderId | ord.SalesOrders | OrderId | 1..N : 1 | No | Physical FK | NO_ACTION |
