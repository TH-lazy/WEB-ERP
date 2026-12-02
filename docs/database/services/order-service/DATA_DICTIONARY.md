# OrderService — 13. Data Dictionary Đầy đủ (`Shop_OrderDb`)

> Bao phủ **100%** đối tượng phát hiện: **14 bảng** và **182 cột** (`VERIFIED_RUNTIME`).

## TBL-ORDER-INBOXMESSAGES — `msg.InboxMessages`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_OrderDb` / `msg` / `InboxMessages` |
| Entity Name / Owner Service | `InboxMessage` / `OrderService` |
| Business Description | Bảng dữ liệu nghiệp vụ msg.InboxMessages thuộc OrderService (Shop_OrderDb). |
| Data Classification / Aggregate Root | Integration Data (Inbox) / **No** |
| Primary Key / FKs / Indexes | `InboxMessageId` · FKs: 0 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `0` |
| DDL / Migration Source Paths | `SQL/Table/OrderDb_01_Tables.sql:L349` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (8 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `InboxMessageId` | Dynamic / SP-mapped | `long` | `BIGINT` | - | - | - | NO | - | PK | - | - | IX | IDENTITY | NO | Khóa chính định danh duy nhất bản ghi của bảng InboxMessages. | NOT NULL; PK | `1` | Shop_OrderDb.sys.columns (msg.InboxMessages.InboxMessageId, VERIFIED_RUNTIME) |
| 2 | `MessageId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | UQ | IX | - | NO | Định danh duy nhất thông điệp (UUID) dùng chống xử lý lặp (Idempotency Key / Outbox-Inbox). | NOT NULL; UNIQUE | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (msg.InboxMessages.MessageId, VERIFIED_RUNTIME) |
| 3 | `EventName` | Dynamic / SP-mapped | `string` | `VARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ EventName của thực thể InboxMessages. | NOT NULL | `Mẫu InboxMessages` | Shop_OrderDb.sys.columns (msg.InboxMessages.EventName, VERIFIED_RUNTIME) |
| 4 | `ConsumerName` | Dynamic / SP-mapped | `string` | `VARCHAR(200)` | 200 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ ConsumerName của thực thể InboxMessages. | NOT NULL; UNIQUE | `Mẫu InboxMessages` | Shop_OrderDb.sys.columns (msg.InboxMessages.ConsumerName, VERIFIED_RUNTIME) |
| 5 | `Payload` | Dynamic / SP-mapped | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Payload của thực thể InboxMessages. | Optional | `{"sample":true}` | Shop_OrderDb.sys.columns (msg.InboxMessages.Payload, VERIFIED_RUNTIME) |
| 6 | `ReceivedOnUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ ReceivedOnUtc của thực thể InboxMessages. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_OrderDb.sys.columns (msg.InboxMessages.ReceivedOnUtc, VERIFIED_RUNTIME) |
| 7 | `ProcessedOnUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ProcessedOnUtc của thực thể InboxMessages. | Optional | `2026-11-28T08:00:00Z` | Shop_OrderDb.sys.columns (msg.InboxMessages.ProcessedOnUtc, VERIFIED_RUNTIME) |
| 8 | `Status` | PaymentWebhookRequest.Status | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('Processed') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Status của thực thể InboxMessages. | NOT NULL | `ACTIVE` | Shop_OrderDb.sys.columns (msg.InboxMessages.Status, VERIFIED_RUNTIME) |

## TBL-ORDER-OUTBOXMESSAGES — `msg.OutboxMessages`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_OrderDb` / `msg` / `OutboxMessages` |
| Entity Name / Owner Service | `OutboxMessage` / `OrderService` |
| Business Description | Bảng dữ liệu nghiệp vụ msg.OutboxMessages thuộc OrderService (Shop_OrderDb). |
| Data Classification / Aggregate Root | Integration Data (Outbox) / **No** |
| Primary Key / FKs / Indexes | `OutboxMessageId` · FKs: 0 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | OccurredOnUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `1` |
| DDL / Migration Source Paths | `SQL/Table/OrderDb_01_Tables.sql:L330` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (11 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `OutboxMessageId` | Dynamic / SP-mapped | `long` | `BIGINT` | - | - | - | NO | - | PK | - | - | IX | IDENTITY | NO | Khóa chính định danh duy nhất bản ghi của bảng OutboxMessages. | NOT NULL; PK | `1` | Shop_OrderDb.sys.columns (msg.OutboxMessages.OutboxMessageId, VERIFIED_RUNTIME) |
| 2 | `MessageId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | UQ | IX | - | NO | Định danh duy nhất thông điệp (UUID) dùng chống xử lý lặp (Idempotency Key / Outbox-Inbox). | NOT NULL; UNIQUE | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (msg.OutboxMessages.MessageId, VERIFIED_RUNTIME) |
| 3 | `EventName` | Dynamic / SP-mapped | `string` | `VARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ EventName của thực thể OutboxMessages. | NOT NULL | `Mẫu OutboxMessages` | Shop_OrderDb.sys.columns (msg.OutboxMessages.EventName, VERIFIED_RUNTIME) |
| 4 | `AggregateType` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AggregateType của thực thể OutboxMessages. | Optional | `sample_value` | Shop_OrderDb.sys.columns (msg.OutboxMessages.AggregateType, VERIFIED_RUNTIME) |
| 5 | `AggregateId` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AggregateId của thực thể OutboxMessages. | Optional | `sample_value` | Shop_OrderDb.sys.columns (msg.OutboxMessages.AggregateId, VERIFIED_RUNTIME) |
| 6 | `Payload` | Dynamic / SP-mapped | `string` | `NVARCHAR(MAX)` | MAX | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Payload của thực thể OutboxMessages. | NOT NULL | `{"sample":true}` | Shop_OrderDb.sys.columns (msg.OutboxMessages.Payload, VERIFIED_RUNTIME) |
| 7 | `OccurredOnUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ OccurredOnUtc của thực thể OutboxMessages. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_OrderDb.sys.columns (msg.OutboxMessages.OccurredOnUtc, VERIFIED_RUNTIME) |
| 8 | `ProcessedOnUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ProcessedOnUtc của thực thể OutboxMessages. | Optional | `2026-11-28T08:00:00Z` | Shop_OrderDb.sys.columns (msg.OutboxMessages.ProcessedOnUtc, VERIFIED_RUNTIME) |
| 9 | `Status` | PaymentWebhookRequest.Status | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('Pending') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Status của thực thể OutboxMessages. | NOT NULL | `ACTIVE` | Shop_OrderDb.sys.columns (msg.OutboxMessages.Status, VERIFIED_RUNTIME) |
| 10 | `RetryCount` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RetryCount của thực thể OutboxMessages. | NOT NULL | `1` | Shop_OrderDb.sys.columns (msg.OutboxMessages.RetryCount, VERIFIED_RUNTIME) |
| 11 | `Error` | Dynamic / SP-mapped | `string?` | `NVARCHAR(2000)` | 2000 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Error của thực thể OutboxMessages. | Optional | `sample_value` | Shop_OrderDb.sys.columns (msg.OutboxMessages.Error, VERIFIED_RUNTIME) |

## TBL-ORDER-ORDERPROMOTIONS — `ord.OrderPromotions`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_OrderDb` / `ord` / `OrderPromotions` |
| Entity Name / Owner Service | `OrderPromotion` / `OrderService` |
| Business Description | Chi tiết mã khuyến mãi/voucher đã áp dụng trên đơn hàng. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `OrderPromotionId` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `2` |
| DDL / Migration Source Paths | `SQL/Table/OrderDb_01_Tables.sql:L129` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (7 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `OrderPromotionId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng OrderPromotions. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.OrderPromotions.OrderPromotionId, VERIFIED_RUNTIME) |
| 2 | `OrderId` | RecordPaymentRequest.OrderId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | ord.SalesOrders.OrderId | - | - | - | NO | Khóa ngoại tham chiếu tới ord.SalesOrders.OrderId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.OrderPromotions.OrderId, VERIFIED_RUNTIME) |
| 3 | `PromotionCode` | CreateOrderRequest.PromotionCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PromotionCode của thực thể OrderPromotions. | NOT NULL | `ORD-001` | Shop_OrderDb.sys.columns (ord.OrderPromotions.PromotionCode, VERIFIED_RUNTIME) |
| 4 | `PromotionName` | Dynamic / SP-mapped | `string?` | `NVARCHAR(200)` | 200 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PromotionName của thực thể OrderPromotions. | Optional | `Mẫu OrderPromotions` | Shop_OrderDb.sys.columns (ord.OrderPromotions.PromotionName, VERIFIED_RUNTIME) |
| 5 | `DiscountScope` | Dynamic / SP-mapped | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('ORDER') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DiscountScope của thực thể OrderPromotions. | NOT NULL | `sample_value` | Shop_OrderDb.sys.columns (ord.OrderPromotions.DiscountScope, VERIFIED_RUNTIME) |
| 6 | `DiscountAmount` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DiscountAmount của thực thể OrderPromotions. | NOT NULL | `150000.00` | Shop_OrderDb.sys.columns (ord.OrderPromotions.DiscountAmount, VERIFIED_RUNTIME) |
| 7 | `AppliedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ AppliedAtUtc của thực thể OrderPromotions. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_OrderDb.sys.columns (ord.OrderPromotions.AppliedAtUtc, VERIFIED_RUNTIME) |

## TBL-ORDER-ORDERSTATUSHISTORIES — `ord.OrderStatusHistories`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_OrderDb` / `ord` / `OrderStatusHistories` |
| Entity Name / Owner Service | `OrderStatusHistorie` / `OrderService` |
| Business Description | Lịch sử chuyển đổi trạng thái đơn hàng phục vụ truy vết vòng đời. |
| Data Classification / Aggregate Root | Audit / Historical Data / **No** |
| Primary Key / FKs / Indexes | `HistoryId` · FKs: 1 · UQs: 0 · CHECKs: 0 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `11` |
| DDL / Migration Source Paths | `SQL/Table/OrderDb_01_Tables.sql:L114` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (7 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `HistoryId` | Dynamic / SP-mapped | `long` | `BIGINT` | - | - | - | NO | - | PK | - | - | IX | IDENTITY | NO | Khóa chính định danh duy nhất bản ghi của bảng OrderStatusHistories. | NOT NULL; PK | `1` | Shop_OrderDb.sys.columns (ord.OrderStatusHistories.HistoryId, VERIFIED_RUNTIME) |
| 2 | `OrderId` | RecordPaymentRequest.OrderId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | ord.SalesOrders.OrderId | - | - | - | NO | Khóa ngoại tham chiếu tới ord.SalesOrders.OrderId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.OrderStatusHistories.OrderId, VERIFIED_RUNTIME) |
| 3 | `FromStatus` | Dynamic / SP-mapped | `string?` | `VARCHAR(30)` | 30 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ FromStatus của thực thể OrderStatusHistories. | Optional | `ACTIVE` | Shop_OrderDb.sys.columns (ord.OrderStatusHistories.FromStatus, VERIFIED_RUNTIME) |
| 4 | `ToStatus` | Dynamic / SP-mapped | `string` | `VARCHAR(30)` | 30 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ToStatus của thực thể OrderStatusHistories. | NOT NULL | `ACTIVE` | Shop_OrderDb.sys.columns (ord.OrderStatusHistories.ToStatus, VERIFIED_RUNTIME) |
| 5 | `Reason` | CancelOrderRequest.Reason | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Reason của thực thể OrderStatusHistories. | Optional | `sample_value` | Shop_OrderDb.sys.columns (ord.OrderStatusHistories.Reason, VERIFIED_RUNTIME) |
| 6 | `ChangedBy` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ChangedBy của thực thể OrderStatusHistories. | Optional | `sample_value` | Shop_OrderDb.sys.columns (ord.OrderStatusHistories.ChangedBy, VERIFIED_RUNTIME) |
| 7 | `ChangedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ ChangedAtUtc của thực thể OrderStatusHistories. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_OrderDb.sys.columns (ord.OrderStatusHistories.ChangedAtUtc, VERIFIED_RUNTIME) |

## TBL-ORDER-PAYMENTREFUNDS — `ord.PaymentRefunds`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_OrderDb` / `ord` / `PaymentRefunds` |
| Entity Name / Owner Service | `PaymentRefund` / `OrderService` |
| Business Description | Ghi nhận giao dịch hoàn tiền gắn với Payment gốc kèm IdempotencyKey. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `RefundId` · FKs: 2 · UQs: 1 · CHECKs: 1 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedBy, CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `0` |
| DDL / Migration Source Paths | `SQL/Table/OrderDb_01_Tables.sql:L226` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (13 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `RefundId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng PaymentRefunds. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.PaymentRefunds.RefundId, VERIFIED_RUNTIME) |
| 2 | `PaymentId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | ord.Payments.PaymentId | - | - | - | NO | Khóa ngoại tham chiếu tới ord.Payments.PaymentId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.PaymentRefunds.PaymentId, VERIFIED_RUNTIME) |
| 3 | `OrderId` | RecordPaymentRequest.OrderId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | ord.SalesOrders.OrderId | - | - | - | NO | Khóa ngoại tham chiếu tới ord.SalesOrders.OrderId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.PaymentRefunds.OrderId, VERIFIED_RUNTIME) |
| 4 | `ReturnId` | CreateRefundRequest.ReturnId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ReturnId của thực thể PaymentRefunds. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.PaymentRefunds.ReturnId, VERIFIED_RUNTIME) |
| 5 | `IdempotencyKey` | CreateOrderRequest.IdempotencyKey | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | UQ | IX | - | NO | Khóa chống ghi trùng giao dịch khi client retry (Idempotency UUID). | NOT NULL; UNIQUE | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.PaymentRefunds.IdempotencyKey, VERIFIED_RUNTIME) |
| 6 | `RefundAmount` | CreateRefundRequest.RefundAmount | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RefundAmount của thực thể PaymentRefunds. | NOT NULL; CHECK ([RefundAmount]>(0)) | `150000.00` | Shop_OrderDb.sys.columns (ord.PaymentRefunds.RefundAmount, VERIFIED_RUNTIME) |
| 7 | `RefundStatus` | Dynamic / SP-mapped | `string` | `VARCHAR(30)` | 30 | - | - | NO | ('PENDING') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RefundStatus của thực thể PaymentRefunds. | NOT NULL | `ACTIVE` | Shop_OrderDb.sys.columns (ord.PaymentRefunds.RefundStatus, VERIFIED_RUNTIME) |
| 8 | `ProviderRefundId` | CreateRefundRequest.ProviderRefundId | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ProviderRefundId của thực thể PaymentRefunds. | Optional | `sample_value` | Shop_OrderDb.sys.columns (ord.PaymentRefunds.ProviderRefundId, VERIFIED_RUNTIME) |
| 9 | `Reason` | CancelOrderRequest.Reason | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Reason của thực thể PaymentRefunds. | Optional | `sample_value` | Shop_OrderDb.sys.columns (ord.PaymentRefunds.Reason, VERIFIED_RUNTIME) |
| 10 | `RawResponse` | Dynamic / SP-mapped | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RawResponse của thực thể PaymentRefunds. | Optional | `sample_value` | Shop_OrderDb.sys.columns (ord.PaymentRefunds.RawResponse, VERIFIED_RUNTIME) |
| 11 | `ProcessedAtUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ProcessedAtUtc của thực thể PaymentRefunds. | Optional | `2026-11-28T08:00:00Z` | Shop_OrderDb.sys.columns (ord.PaymentRefunds.ProcessedAtUtc, VERIFIED_RUNTIME) |
| 12 | `CreatedBy` | CreateOrderRequest.CreatedBy | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_OrderDb.sys.columns (ord.PaymentRefunds.CreatedBy, VERIFIED_RUNTIME) |
| 13 | `CreatedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_OrderDb.sys.columns (ord.PaymentRefunds.CreatedAtUtc, VERIFIED_RUNTIME) |

## TBL-ORDER-PAYMENTS — `ord.Payments`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_OrderDb` / `ord` / `Payments` |
| Entity Name / Owner Service | `Payment` / `OrderService` |
| Business Description | Ghi nhận giao dịch thanh toán (Tiền mặt, Chuyển khoản, Cổng thanh toán) với IdempotencyKey và RowVersion. |
| Data Classification / Aggregate Root | Transaction Data / **Yes** |
| Primary Key / FKs / Indexes | `PaymentId` · FKs: 1 · UQs: 1 · CHECKs: 2 · Indexes: 3 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedBy, CreatedAtUtc · Optimistic Lock (ROWVERSION) |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `6` |
| DDL / Migration Source Paths | `SQL/Table/OrderDb_01_Tables.sql:L188` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (22 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `PaymentId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng Payments. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.Payments.PaymentId, VERIFIED_RUNTIME) |
| 2 | `OrderId` | RecordPaymentRequest.OrderId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | ord.SalesOrders.OrderId | - | IX | - | NO | Khóa ngoại tham chiếu tới ord.SalesOrders.OrderId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.Payments.OrderId, VERIFIED_RUNTIME) |
| 3 | `IdempotencyKey` | CreateOrderRequest.IdempotencyKey | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | UQ | IX | - | NO | Khóa chống ghi trùng giao dịch khi client retry (Idempotency UUID). | NOT NULL; UNIQUE | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.Payments.IdempotencyKey, VERIFIED_RUNTIME) |
| 4 | `PaymentMethod` | RecordPaymentRequest.PaymentMethod | `string` | `VARCHAR(30)` | 30 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PaymentMethod của thực thể Payments. | NOT NULL | `sample_value` | Shop_OrderDb.sys.columns (ord.Payments.PaymentMethod, VERIFIED_RUNTIME) |
| 5 | `ProviderName` | RecordPaymentRequest.ProviderName | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ProviderName của thực thể Payments. | Optional | `Mẫu Payments` | Shop_OrderDb.sys.columns (ord.Payments.ProviderName, VERIFIED_RUNTIME) |
| 6 | `ProviderTxnId` | RecordPaymentRequest.ProviderTxnId | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ProviderTxnId của thực thể Payments. | Optional | `sample_value` | Shop_OrderDb.sys.columns (ord.Payments.ProviderTxnId, VERIFIED_RUNTIME) |
| 7 | `PaymentStatus` | Dynamic / SP-mapped | `string` | `VARCHAR(30)` | 30 | - | - | NO | ('PENDING') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PaymentStatus của thực thể Payments. | NOT NULL | `ACTIVE` | Shop_OrderDb.sys.columns (ord.Payments.PaymentStatus, VERIFIED_RUNTIME) |
| 8 | `CurrencyCode` | CreateOrderRequest.CurrencyCode | `string` | `VARCHAR(10)` | 10 | - | - | NO | ('VND') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CurrencyCode của thực thể Payments. | NOT NULL | `PAY-001` | Shop_OrderDb.sys.columns (ord.Payments.CurrencyCode, VERIFIED_RUNTIME) |
| 9 | `ExpectedAmount` | RecordPaymentRequest.ExpectedAmount | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ExpectedAmount của thực thể Payments. | NOT NULL; CHECK ([ExpectedAmount]>(0)) | `150000.00` | Shop_OrderDb.sys.columns (ord.Payments.ExpectedAmount, VERIFIED_RUNTIME) |
| 10 | `ActualReceivedAmount` | RecordPaymentRequest.ActualReceivedAmount | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ActualReceivedAmount của thực thể Payments. | NOT NULL; CHECK ([RefundedAmount]>=(0) AND [RefundedAmount]<=[ActualReceivedAmount]) | `150000.00` | Shop_OrderDb.sys.columns (ord.Payments.ActualReceivedAmount, VERIFIED_RUNTIME) |
| 11 | `TenderedAmount` | RecordPaymentRequest.TenderedAmount | `decimal?` | `DECIMAL(18,2)` | - | 18 | 2 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TenderedAmount của thực thể Payments. | Optional | `150000.00` | Shop_OrderDb.sys.columns (ord.Payments.TenderedAmount, VERIFIED_RUNTIME) |
| 12 | `ChangeAmount` | Dynamic / SP-mapped | `decimal?` | `DECIMAL(18,2)` | - | 18 | 2 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ChangeAmount của thực thể Payments. | Optional | `150000.00` | Shop_OrderDb.sys.columns (ord.Payments.ChangeAmount, VERIFIED_RUNTIME) |
| 13 | `GatewayFee` | RecordPaymentRequest.GatewayFee | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ GatewayFee của thực thể Payments. | NOT NULL | `150000.00` | Shop_OrderDb.sys.columns (ord.Payments.GatewayFee, VERIFIED_RUNTIME) |
| 14 | `RefundedAmount` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RefundedAmount của thực thể Payments. | NOT NULL; CHECK ([RefundedAmount]>=(0) AND [RefundedAmount]<=[ActualReceivedAmount]) | `150000.00` | Shop_OrderDb.sys.columns (ord.Payments.RefundedAmount, VERIFIED_RUNTIME) |
| 15 | `SettlementBatchId` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SettlementBatchId của thực thể Payments. | Optional | `sample_value` | Shop_OrderDb.sys.columns (ord.Payments.SettlementBatchId, VERIFIED_RUNTIME) |
| 16 | `ExpiresAtUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ExpiresAtUtc của thực thể Payments. | Optional | `2026-11-28T08:00:00Z` | Shop_OrderDb.sys.columns (ord.Payments.ExpiresAtUtc, VERIFIED_RUNTIME) |
| 17 | `AuthorizedAtUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AuthorizedAtUtc của thực thể Payments. | Optional | `2026-11-28T08:00:00Z` | Shop_OrderDb.sys.columns (ord.Payments.AuthorizedAtUtc, VERIFIED_RUNTIME) |
| 18 | `CapturedAtUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CapturedAtUtc của thực thể Payments. | Optional | `2026-11-28T08:00:00Z` | Shop_OrderDb.sys.columns (ord.Payments.CapturedAtUtc, VERIFIED_RUNTIME) |
| 19 | `RawResponse` | Dynamic / SP-mapped | `string?` | `NVARCHAR(MAX)` | MAX | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RawResponse của thực thể Payments. | Optional | `sample_value` | Shop_OrderDb.sys.columns (ord.Payments.RawResponse, VERIFIED_RUNTIME) |
| 20 | `CreatedBy` | CreateOrderRequest.CreatedBy | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_OrderDb.sys.columns (ord.Payments.CreatedBy, VERIFIED_RUNTIME) |
| 21 | `CreatedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | IX | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_OrderDb.sys.columns (ord.Payments.CreatedAtUtc, VERIFIED_RUNTIME) |
| 22 | `RowVersion` | Dynamic / SP-mapped | `byte[]` | `ROWVERSION (BINARY(8))` | - | - | - | NO | - | - | - | - | - | ROWVERSION/CONCURRENCY_TOKEN | NO | Concurrency Token do SQL Server tự động sinh (Optimistic Concurrency Control). | NOT NULL | `0x00000000000007D1` | Shop_OrderDb.sys.columns (ord.Payments.RowVersion, VERIFIED_RUNTIME) |

## TBL-ORDER-PAYMENTWEBHOOKLOGS — `ord.PaymentWebhookLogs`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_OrderDb` / `ord` / `PaymentWebhookLogs` |
| Entity Name / Owner Service | `PaymentWebhookLog` / `OrderService` |
| Business Description | Nhật ký IPN Webhook cổng thanh toán dùng chống trùng ProviderEventId (Idempotency). |
| Data Classification / Aggregate Root | Integration / Audit Data / **No** |
| Primary Key / FKs / Indexes | `WebhookLogId` · FKs: 0 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `0` |
| DDL / Migration Source Paths | `SQL/Table/OrderDb_01_Tables.sql:L247` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (10 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `WebhookLogId` | Dynamic / SP-mapped | `long` | `BIGINT` | - | - | - | NO | - | PK | - | - | IX | IDENTITY | NO | Khóa chính định danh duy nhất bản ghi của bảng PaymentWebhookLogs. | NOT NULL; PK | `1` | Shop_OrderDb.sys.columns (ord.PaymentWebhookLogs.WebhookLogId, VERIFIED_RUNTIME) |
| 2 | `ProviderName` | RecordPaymentRequest.ProviderName | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ ProviderName của thực thể PaymentWebhookLogs. | NOT NULL; UNIQUE | `Mẫu PaymentWebhookLogs` | Shop_OrderDb.sys.columns (ord.PaymentWebhookLogs.ProviderName, VERIFIED_RUNTIME) |
| 3 | `ProviderEventId` | PaymentWebhookRequest.ProviderEventId | `string` | `VARCHAR(120)` | 120 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ ProviderEventId của thực thể PaymentWebhookLogs. | NOT NULL; UNIQUE | `sample_value` | Shop_OrderDb.sys.columns (ord.PaymentWebhookLogs.ProviderEventId, VERIFIED_RUNTIME) |
| 4 | `OrderNo` | PaymentWebhookRequest.OrderNo | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ OrderNo của thực thể PaymentWebhookLogs. | Optional | `sample_value` | Shop_OrderDb.sys.columns (ord.PaymentWebhookLogs.OrderNo, VERIFIED_RUNTIME) |
| 5 | `SignatureValid` | Dynamic / SP-mapped | `bool` | `BIT` | - | - | - | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SignatureValid của thực thể PaymentWebhookLogs. | NOT NULL | `0 (false)` | Shop_OrderDb.sys.columns (ord.PaymentWebhookLogs.SignatureValid, VERIFIED_RUNTIME) |
| 6 | `ProcessedStatus` | Dynamic / SP-mapped | `string` | `VARCHAR(30)` | 30 | - | - | NO | ('RECEIVED') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ProcessedStatus của thực thể PaymentWebhookLogs. | NOT NULL | `ACTIVE` | Shop_OrderDb.sys.columns (ord.PaymentWebhookLogs.ProcessedStatus, VERIFIED_RUNTIME) |
| 7 | `RawPayload` | PaymentWebhookRequest.RawPayload | `string` | `NVARCHAR(MAX)` | MAX | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RawPayload của thực thể PaymentWebhookLogs. | NOT NULL | `{"sample":true}` | Shop_OrderDb.sys.columns (ord.PaymentWebhookLogs.RawPayload, VERIFIED_RUNTIME) |
| 8 | `ErrorMessage` | Dynamic / SP-mapped | `string?` | `NVARCHAR(1000)` | 1000 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ErrorMessage của thực thể PaymentWebhookLogs. | Optional | `sample_value` | Shop_OrderDb.sys.columns (ord.PaymentWebhookLogs.ErrorMessage, VERIFIED_RUNTIME) |
| 9 | `ReceivedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ ReceivedAtUtc của thực thể PaymentWebhookLogs. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_OrderDb.sys.columns (ord.PaymentWebhookLogs.ReceivedAtUtc, VERIFIED_RUNTIME) |
| 10 | `ProcessedAtUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ProcessedAtUtc của thực thể PaymentWebhookLogs. | Optional | `2026-11-28T08:00:00Z` | Shop_OrderDb.sys.columns (ord.PaymentWebhookLogs.ProcessedAtUtc, VERIFIED_RUNTIME) |

## TBL-ORDER-SALESINVOICES — `ord.SalesInvoices`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_OrderDb` / `ord` / `SalesInvoices` |
| Entity Name / Owner Service | `SalesInvoice` / `OrderService` |
| Business Description | Hóa đơn bán hàng / hóa đơn GTGT phát hành cho đơn hàng. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `InvoiceId` · FKs: 2 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedBy · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **Yes** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `1` |
| DDL / Migration Source Paths | `SQL/Table/OrderDb_01_Tables.sql:L305` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (13 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `InvoiceId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng SalesInvoices. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.SalesInvoices.InvoiceId, VERIFIED_RUNTIME) |
| 2 | `InvoiceNo` | Dynamic / SP-mapped | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ InvoiceNo của thực thể SalesInvoices. | NOT NULL; UNIQUE | `sample_value` | Shop_OrderDb.sys.columns (ord.SalesInvoices.InvoiceNo, VERIFIED_RUNTIME) |
| 3 | `OrderId` | RecordPaymentRequest.OrderId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | ord.SalesOrders.OrderId | - | - | - | NO | Khóa ngoại tham chiếu tới ord.SalesOrders.OrderId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.SalesInvoices.OrderId, VERIFIED_RUNTIME) |
| 4 | `ParentInvoiceId` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | ord.SalesInvoices.InvoiceId | - | - | - | NO | Khóa ngoại tham chiếu tới ord.SalesInvoices.InvoiceId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.SalesInvoices.ParentInvoiceId, VERIFIED_RUNTIME) |
| 5 | `InvoiceType` | Dynamic / SP-mapped | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('ORIGINAL') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ InvoiceType của thực thể SalesInvoices. | NOT NULL | `sample_value` | Shop_OrderDb.sys.columns (ord.SalesInvoices.InvoiceType, VERIFIED_RUNTIME) |
| 6 | `InvoiceStatus` | Dynamic / SP-mapped | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('ISSUED') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ InvoiceStatus của thực thể SalesInvoices. | NOT NULL | `ACTIVE` | Shop_OrderDb.sys.columns (ord.SalesInvoices.InvoiceStatus, VERIFIED_RUNTIME) |
| 7 | `EInvoiceNumber` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ EInvoiceNumber của thực thể SalesInvoices. | Optional | `sample_value` | Shop_OrderDb.sys.columns (ord.SalesInvoices.EInvoiceNumber, VERIFIED_RUNTIME) |
| 8 | `TaxAuthorityCode` | Dynamic / SP-mapped | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TaxAuthorityCode của thực thể SalesInvoices. | Optional | `SAL-001` | Shop_OrderDb.sys.columns (ord.SalesInvoices.TaxAuthorityCode, VERIFIED_RUNTIME) |
| 9 | `BuyerTaxCode` | Dynamic / SP-mapped | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ BuyerTaxCode của thực thể SalesInvoices. | Optional | `SAL-001` | Shop_OrderDb.sys.columns (ord.SalesInvoices.BuyerTaxCode, VERIFIED_RUNTIME) |
| 10 | `TotalAmount` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TotalAmount của thực thể SalesInvoices. | NOT NULL | `150000.00` | Shop_OrderDb.sys.columns (ord.SalesInvoices.TotalAmount, VERIFIED_RUNTIME) |
| 11 | `PaidAmount` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PaidAmount của thực thể SalesInvoices. | NOT NULL | `150000.00` | Shop_OrderDb.sys.columns (ord.SalesInvoices.PaidAmount, VERIFIED_RUNTIME) |
| 12 | `IssuedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thuộc tính nghiệp vụ IssuedAtUtc của thực thể SalesInvoices. | NOT NULL | `2026-11-28T08:00:00Z` | Shop_OrderDb.sys.columns (ord.SalesInvoices.IssuedAtUtc, VERIFIED_RUNTIME) |
| 13 | `CreatedBy` | CreateOrderRequest.CreatedBy | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_OrderDb.sys.columns (ord.SalesInvoices.CreatedBy, VERIFIED_RUNTIME) |

## TBL-ORDER-SALESORDERLINES — `ord.SalesOrderLines`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_OrderDb` / `ord` / `SalesOrderLines` |
| Entity Name / Owner Service | `SalesOrderLine` / `OrderService` |
| Business Description | Chi tiết dòng sản phẩm đơn bán hàng, gồm giá bán, chiết khấu phân bổ (Proration), thuế và UnitCostSnapshot (Exact COGS từ InventoryService). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `OrderLineId` · FKs: 1 · UQs: 0 · CHECKs: 2 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `13` |
| DDL / Migration Source Paths | `SQL/Table/04_V4_Workflows_Serial_Fefo_Reports.sql:L751`, `SQL/Table/OrderDb_01_Tables.sql:L81` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · 13/13 dòng tại runtime có UnitCostSnapshot IS NULL (fallback 0.72). |

### Chi tiết Toàn bộ Cột (23 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `OrderLineId` | ShipOrderLineRequest.OrderLineId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng SalesOrderLines. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.SalesOrderLines.OrderLineId, VERIFIED_RUNTIME) |
| 2 | `OrderId` | RecordPaymentRequest.OrderId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | ord.SalesOrders.OrderId | - | IX | - | NO | Khóa ngoại tham chiếu tới ord.SalesOrders.OrderId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.SalesOrderLines.OrderId, VERIFIED_RUNTIME) |
| 3 | `LineNumber` | Dynamic / SP-mapped | `int` | `INT` | - | - | - | NO | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ LineNumber của thực thể SalesOrderLines. | NOT NULL | `1` | Shop_OrderDb.sys.columns (ord.SalesOrderLines.LineNumber, VERIFIED_RUNTIME) |
| 4 | `WarehouseRef` | CreateOrderLineRequest.WarehouseRef | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (WarehouseRef, không có Foreign Key vật lý). | NOT NULL | `sample_value` | Shop_OrderDb.sys.columns (ord.SalesOrderLines.WarehouseRef, VERIFIED_RUNTIME) |
| 5 | `ProductRef` | CreateOrderLineRequest.ProductRef | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (ProductRef, không có Foreign Key vật lý). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.SalesOrderLines.ProductRef, VERIFIED_RUNTIME) |
| 6 | `VariantRef` | CreateOrderLineRequest.VariantRef | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (VariantRef, không có Foreign Key vật lý). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.SalesOrderLines.VariantRef, VERIFIED_RUNTIME) |
| 7 | `SkuCode` | CreateOrderLineRequest.SkuCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SkuCode của thực thể SalesOrderLines. | NOT NULL | `SAL-001` | Shop_OrderDb.sys.columns (ord.SalesOrderLines.SkuCode, VERIFIED_RUNTIME) |
| 8 | `ProductNameSnapshot` | CreateOrderLineRequest.ProductNameSnapshot | `string` | `NVARCHAR(200)` | 200 | - | - | NO | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `Mẫu SalesOrderLines` | Shop_OrderDb.sys.columns (ord.SalesOrderLines.ProductNameSnapshot, VERIFIED_RUNTIME) |
| 9 | `UnitCodeSnapshot` | CreateOrderLineRequest.UnitCodeSnapshot | `string` | `VARCHAR(30)` | 30 | - | - | NO | ('PCS') | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | NOT NULL | `SAL-001` | Shop_OrderDb.sys.columns (ord.SalesOrderLines.UnitCodeSnapshot, VERIFIED_RUNTIME) |
| 10 | `Qty` | CreateOrderLineRequest.Qty | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Qty của thực thể SalesOrderLines. | NOT NULL; CHECK ([Qty]>(0)); CHECK ([ShippedQty]>=(0) AND [CancelledQty]>=(0) AND [ReturnedQty]>=(0) AND ([ShippedQty]+[CancelledQty])<=[Qty] AND [ReturnedQty]<=[ShippedQty]) | `10.000` | Shop_OrderDb.sys.columns (ord.SalesOrderLines.Qty, VERIFIED_RUNTIME) |
| 11 | `ShippedQty` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ShippedQty của thực thể SalesOrderLines. | NOT NULL; CHECK ([ShippedQty]>=(0) AND [CancelledQty]>=(0) AND [ReturnedQty]>=(0) AND ([ShippedQty]+[CancelledQty])<=[Qty] AND [ReturnedQty]<=[ShippedQty]) | `10.000` | Shop_OrderDb.sys.columns (ord.SalesOrderLines.ShippedQty, VERIFIED_RUNTIME) |
| 12 | `CancelledQty` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CancelledQty của thực thể SalesOrderLines. | NOT NULL; CHECK ([ShippedQty]>=(0) AND [CancelledQty]>=(0) AND [ReturnedQty]>=(0) AND ([ShippedQty]+[CancelledQty])<=[Qty] AND [ReturnedQty]<=[ShippedQty]) | `10.000` | Shop_OrderDb.sys.columns (ord.SalesOrderLines.CancelledQty, VERIFIED_RUNTIME) |
| 13 | `ReturnedQty` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ReturnedQty của thực thể SalesOrderLines. | NOT NULL; CHECK ([ShippedQty]>=(0) AND [CancelledQty]>=(0) AND [ReturnedQty]>=(0) AND ([ShippedQty]+[CancelledQty])<=[Qty] AND [ReturnedQty]<=[ShippedQty]) | `10.000` | Shop_OrderDb.sys.columns (ord.SalesOrderLines.ReturnedQty, VERIFIED_RUNTIME) |
| 14 | `OriginalUnitPrice` | CreateOrderLineRequest.OriginalUnitPrice | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ OriginalUnitPrice của thực thể SalesOrderLines. | NOT NULL | `150000.00` | Shop_OrderDb.sys.columns (ord.SalesOrderLines.OriginalUnitPrice, VERIFIED_RUNTIME) |
| 15 | `UnitPrice` | CreateOrderLineRequest.UnitPrice | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ UnitPrice của thực thể SalesOrderLines. | NOT NULL | `150000.00` | Shop_OrderDb.sys.columns (ord.SalesOrderLines.UnitPrice, VERIFIED_RUNTIME) |
| 16 | `LineDiscount` | CreateOrderLineRequest.LineDiscount | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LineDiscount của thực thể SalesOrderLines. | NOT NULL | `150000.00` | Shop_OrderDb.sys.columns (ord.SalesOrderLines.LineDiscount, VERIFIED_RUNTIME) |
| 17 | `AllocatedOrderDiscount` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ AllocatedOrderDiscount của thực thể SalesOrderLines. | NOT NULL | `150000.00` | Shop_OrderDb.sys.columns (ord.SalesOrderLines.AllocatedOrderDiscount, VERIFIED_RUNTIME) |
| 18 | `TaxRate` | CreateOrderLineRequest.TaxRate | `decimal` | `DECIMAL(5,2)` | - | 5 | 2 | NO | ((10)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TaxRate của thực thể SalesOrderLines. | NOT NULL | `150000.00` | Shop_OrderDb.sys.columns (ord.SalesOrderLines.TaxRate, VERIFIED_RUNTIME) |
| 19 | `TaxAmount` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TaxAmount của thực thể SalesOrderLines. | NOT NULL | `150000.00` | Shop_OrderDb.sys.columns (ord.SalesOrderLines.TaxAmount, VERIFIED_RUNTIME) |
| 20 | `LineTotal` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LineTotal của thực thể SalesOrderLines. | NOT NULL | `150000.00` | Shop_OrderDb.sys.columns (ord.SalesOrderLines.LineTotal, VERIFIED_RUNTIME) |
| 21 | `ReserveMessageId` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ReserveMessageId của thực thể SalesOrderLines. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.SalesOrderLines.ReserveMessageId, VERIFIED_RUNTIME) |
| 22 | `CreatedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_OrderDb.sys.columns (ord.SalesOrderLines.CreatedAtUtc, VERIFIED_RUNTIME) |
| 23 | `UnitCostSnapshot` | Dynamic / SP-mapped | `decimal?` | `DECIMAL(18,4)` | - | 18 | 4 | YES | - | - | - | - | - | - | NO | Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service. | Optional | `10.000` | Shop_OrderDb.sys.columns (ord.SalesOrderLines.UnitCostSnapshot, VERIFIED_RUNTIME) |

## TBL-ORDER-SALESORDERS — `ord.SalesOrders`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_OrderDb` / `ord` / `SalesOrders` |
| Entity Name / Owner Service | `SalesOrder` / `OrderService` |
| Business Description | Aggregate Root đơn bán hàng (POS/WEB/B2B), lưu tổng tiền, chiết khấu, VAT, trạng thái đơn, trạng thái thanh toán, hạn giữ chỗ (ExpiresAtUtc), IdempotencyKey và RowVersion. |
| Data Classification / Aggregate Root | Transaction Data / **Yes** |
| Primary Key / FKs / Indexes | `OrderId` · FKs: 1 · UQs: 2 · CHECKs: 1 · Indexes: 7 |
| Tenant Isolation / Soft Delete | OrganizationId Column (App/SP Filter) · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedBy, CreatedAtUtc, UpdatedAtUtc · Optimistic Lock (ROWVERSION) |
| Contains Sensitive Data / Retention | **Yes** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `8` |
| DDL / Migration Source Paths | `SQL/Table/OrderDb_01_Tables.sql:L38` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (29 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `OrderId` | RecordPaymentRequest.OrderId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng SalesOrders. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.SalesOrders.OrderId, VERIFIED_RUNTIME) |
| 2 | `OrderNo` | PaymentWebhookRequest.OrderNo | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ OrderNo của thực thể SalesOrders. | NOT NULL; UNIQUE | `sample_value` | Shop_OrderDb.sys.columns (ord.SalesOrders.OrderNo, VERIFIED_RUNTIME) |
| 3 | `IdempotencyKey` | CreateOrderRequest.IdempotencyKey | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | UQ | IX | - | NO | Khóa chống ghi trùng giao dịch khi client retry (Idempotency UUID). | NOT NULL; UNIQUE | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.SalesOrders.IdempotencyKey, VERIFIED_RUNTIME) |
| 4 | `OriginalOrderId` | CreateOrderRequest.OriginalOrderId | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | ord.SalesOrders.OrderId | - | - | - | NO | Khóa ngoại tham chiếu tới ord.SalesOrders.OrderId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.SalesOrders.OriginalOrderId, VERIFIED_RUNTIME) |
| 5 | `Channel` | CreateOrderRequest.Channel | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('POS') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Channel của thực thể SalesOrders. | NOT NULL | `sample_value` | Shop_OrderDb.sys.columns (ord.SalesOrders.Channel, VERIFIED_RUNTIME) |
| 6 | `OrganizationId` | CreateOrderRequest.OrganizationId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.SalesOrders.OrganizationId, VERIFIED_RUNTIME) |
| 7 | `WarehouseRef` | CreateOrderLineRequest.WarehouseRef | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (WarehouseRef, không có Foreign Key vật lý). | NOT NULL | `sample_value` | Shop_OrderDb.sys.columns (ord.SalesOrders.WarehouseRef, VERIFIED_RUNTIME) |
| 8 | `CustomerRef` | CreateOrderRequest.CustomerRef | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (CustomerRef, không có Foreign Key vật lý). | Optional | `sample_value` | Shop_OrderDb.sys.columns (ord.SalesOrders.CustomerRef, VERIFIED_RUNTIME) |
| 9 | `CustomerName` | CreateOrderRequest.CustomerName | `string?` | `NVARCHAR(200)` | 200 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ CustomerName của thực thể SalesOrders. | Optional | `Mẫu SalesOrders` | Shop_OrderDb.sys.columns (ord.SalesOrders.CustomerName, VERIFIED_RUNTIME) |
| 10 | `CustomerPhone` | CreateOrderRequest.CustomerPhone | `string?` | `VARCHAR(30)` | 30 | - | - | YES | - | - | - | - | IX | - | YES | Thuộc tính nghiệp vụ CustomerPhone của thực thể SalesOrders. | Optional | `0900-000-001` | Shop_OrderDb.sys.columns (ord.SalesOrders.CustomerPhone, VERIFIED_RUNTIME) |
| 11 | `ShippingAddress` | CreateOrderRequest.ShippingAddress | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | YES | Thuộc tính nghiệp vụ ShippingAddress của thực thể SalesOrders. | Optional | `127.0.0.1` | Shop_OrderDb.sys.columns (ord.SalesOrders.ShippingAddress, VERIFIED_RUNTIME) |
| 12 | `OrderStatus` | Dynamic / SP-mapped | `string` | `VARCHAR(30)` | 30 | - | - | NO | ('PENDING_RESERVE') | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ OrderStatus của thực thể SalesOrders. | NOT NULL | `ACTIVE` | Shop_OrderDb.sys.columns (ord.SalesOrders.OrderStatus, VERIFIED_RUNTIME) |
| 13 | `PaymentStatus` | Dynamic / SP-mapped | `string` | `VARCHAR(30)` | 30 | - | - | NO | ('UNPAID') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PaymentStatus của thực thể SalesOrders. | NOT NULL | `ACTIVE` | Shop_OrderDb.sys.columns (ord.SalesOrders.PaymentStatus, VERIFIED_RUNTIME) |
| 14 | `CurrencyCode` | CreateOrderRequest.CurrencyCode | `string` | `VARCHAR(10)` | 10 | - | - | NO | ('VND') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CurrencyCode của thực thể SalesOrders. | NOT NULL | `SAL-001` | Shop_OrderDb.sys.columns (ord.SalesOrders.CurrencyCode, VERIFIED_RUNTIME) |
| 15 | `ExchangeRate` | CreateOrderRequest.ExchangeRate | `decimal` | `DECIMAL(18,6)` | - | 18 | 6 | NO | ((1)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ExchangeRate của thực thể SalesOrders. | NOT NULL | `10.000` | Shop_OrderDb.sys.columns (ord.SalesOrders.ExchangeRate, VERIFIED_RUNTIME) |
| 16 | `SubTotal` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SubTotal của thực thể SalesOrders. | NOT NULL; CHECK ([SubTotal]>=(0) AND [GrandTotal]>=(0) AND [PaidAmount]>=(0) AND [RefundedAmount]>=(0)) | `150000.00` | Shop_OrderDb.sys.columns (ord.SalesOrders.SubTotal, VERIFIED_RUNTIME) |
| 17 | `LineDiscountTotal` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ LineDiscountTotal của thực thể SalesOrders. | NOT NULL | `150000.00` | Shop_OrderDb.sys.columns (ord.SalesOrders.LineDiscountTotal, VERIFIED_RUNTIME) |
| 18 | `OrderDiscountAmount` | CreateOrderRequest.OrderDiscountAmount | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ OrderDiscountAmount của thực thể SalesOrders. | NOT NULL | `150000.00` | Shop_OrderDb.sys.columns (ord.SalesOrders.OrderDiscountAmount, VERIFIED_RUNTIME) |
| 19 | `ShippingFee` | CreateOrderRequest.ShippingFee | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ShippingFee của thực thể SalesOrders. | NOT NULL | `150000.00` | Shop_OrderDb.sys.columns (ord.SalesOrders.ShippingFee, VERIFIED_RUNTIME) |
| 20 | `TaxAmount` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TaxAmount của thực thể SalesOrders. | NOT NULL | `150000.00` | Shop_OrderDb.sys.columns (ord.SalesOrders.TaxAmount, VERIFIED_RUNTIME) |
| 21 | `GrandTotal` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ GrandTotal của thực thể SalesOrders. | NOT NULL; CHECK ([SubTotal]>=(0) AND [GrandTotal]>=(0) AND [PaidAmount]>=(0) AND [RefundedAmount]>=(0)) | `150000.00` | Shop_OrderDb.sys.columns (ord.SalesOrders.GrandTotal, VERIFIED_RUNTIME) |
| 22 | `PaidAmount` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ PaidAmount của thực thể SalesOrders. | NOT NULL; CHECK ([SubTotal]>=(0) AND [GrandTotal]>=(0) AND [PaidAmount]>=(0) AND [RefundedAmount]>=(0)) | `150000.00` | Shop_OrderDb.sys.columns (ord.SalesOrders.PaidAmount, VERIFIED_RUNTIME) |
| 23 | `RefundedAmount` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RefundedAmount của thực thể SalesOrders. | NOT NULL; CHECK ([SubTotal]>=(0) AND [GrandTotal]>=(0) AND [PaidAmount]>=(0) AND [RefundedAmount]>=(0)) | `150000.00` | Shop_OrderDb.sys.columns (ord.SalesOrders.RefundedAmount, VERIFIED_RUNTIME) |
| 24 | `ExpiresAtUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | IX | - | NO | Thuộc tính nghiệp vụ ExpiresAtUtc của thực thể SalesOrders. | Optional | `2026-11-28T08:00:00Z` | Shop_OrderDb.sys.columns (ord.SalesOrders.ExpiresAtUtc, VERIFIED_RUNTIME) |
| 25 | `Notes` | CreateOrderRequest.Notes | `string?` | `NVARCHAR(1000)` | 1000 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Notes của thực thể SalesOrders. | Optional | `sample_value` | Shop_OrderDb.sys.columns (ord.SalesOrders.Notes, VERIFIED_RUNTIME) |
| 26 | `CreatedBy` | CreateOrderRequest.CreatedBy | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_OrderDb.sys.columns (ord.SalesOrders.CreatedBy, VERIFIED_RUNTIME) |
| 27 | `CreatedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | IX | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_OrderDb.sys.columns (ord.SalesOrders.CreatedAtUtc, VERIFIED_RUNTIME) |
| 28 | `UpdatedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm cập nhật bản ghi gần nhất (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_OrderDb.sys.columns (ord.SalesOrders.UpdatedAtUtc, VERIFIED_RUNTIME) |
| 29 | `RowVersion` | Dynamic / SP-mapped | `byte[]` | `ROWVERSION (BINARY(8))` | - | - | - | NO | - | - | - | - | - | ROWVERSION/CONCURRENCY_TOKEN | NO | Concurrency Token do SQL Server tự động sinh (Optimistic Concurrency Control). | NOT NULL | `0x00000000000007D1` | Shop_OrderDb.sys.columns (ord.SalesOrders.RowVersion, VERIFIED_RUNTIME) |

## TBL-ORDER-SALESRETURNLINES — `ord.SalesReturnLines`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_OrderDb` / `ord` / `SalesReturnLines` |
| Entity Name / Owner Service | `SalesReturnLine` / `OrderService` |
| Business Description | Chi tiết dòng trả hàng (SELLABLE hoặc DAMAGED). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `ReturnLineId` · FKs: 2 · UQs: 0 · CHECKs: 1 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `1` |
| DDL / Migration Source Paths | `SQL/Table/OrderDb_01_Tables.sql:L287` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (10 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `ReturnLineId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng SalesReturnLines. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.SalesReturnLines.ReturnLineId, VERIFIED_RUNTIME) |
| 2 | `ReturnId` | CreateRefundRequest.ReturnId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | ord.SalesReturns.ReturnId | - | - | - | NO | Khóa ngoại tham chiếu tới ord.SalesReturns.ReturnId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.SalesReturnLines.ReturnId, VERIFIED_RUNTIME) |
| 3 | `OrderLineId` | ShipOrderLineRequest.OrderLineId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | ord.SalesOrderLines.OrderLineId | - | - | - | NO | Khóa ngoại tham chiếu tới ord.SalesOrderLines.OrderLineId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.SalesReturnLines.OrderLineId, VERIFIED_RUNTIME) |
| 4 | `WarehouseRef` | CreateOrderLineRequest.WarehouseRef | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (WarehouseRef, không có Foreign Key vật lý). | NOT NULL | `sample_value` | Shop_OrderDb.sys.columns (ord.SalesReturnLines.WarehouseRef, VERIFIED_RUNTIME) |
| 5 | `VariantRef` | CreateOrderLineRequest.VariantRef | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (VariantRef, không có Foreign Key vật lý). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.SalesReturnLines.VariantRef, VERIFIED_RUNTIME) |
| 6 | `SkuCode` | CreateOrderLineRequest.SkuCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SkuCode của thực thể SalesReturnLines. | NOT NULL | `SAL-001` | Shop_OrderDb.sys.columns (ord.SalesReturnLines.SkuCode, VERIFIED_RUNTIME) |
| 7 | `ReturnQty` | ReturnLineRequest.ReturnQty | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ReturnQty của thực thể SalesReturnLines. | NOT NULL; CHECK ([ReturnQty]>(0)) | `10.000` | Shop_OrderDb.sys.columns (ord.SalesReturnLines.ReturnQty, VERIFIED_RUNTIME) |
| 8 | `RefundLineAmount` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RefundLineAmount của thực thể SalesReturnLines. | NOT NULL | `150000.00` | Shop_OrderDb.sys.columns (ord.SalesReturnLines.RefundLineAmount, VERIFIED_RUNTIME) |
| 9 | `RestockType` | ReturnLineRequest.RestockType | `string` | `VARCHAR(20)` | 20 | - | - | NO | ('SELLABLE') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RestockType của thực thể SalesReturnLines. | NOT NULL | `sample_value` | Shop_OrderDb.sys.columns (ord.SalesReturnLines.RestockType, VERIFIED_RUNTIME) |
| 10 | `ItemCondition` | ReturnLineRequest.ItemCondition | `string?` | `NVARCHAR(200)` | 200 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ItemCondition của thực thể SalesReturnLines. | Optional | `sample_value` | Shop_OrderDb.sys.columns (ord.SalesReturnLines.ItemCondition, VERIFIED_RUNTIME) |

## TBL-ORDER-SALESRETURNS — `ord.SalesReturns`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_OrderDb` / `ord` / `SalesReturns` |
| Entity Name / Owner Service | `SalesReturn` / `OrderService` |
| Business Description | Phiếu trả hàng sau bán (RMA). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `ReturnId` · FKs: 2 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedBy, CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `1` |
| DDL / Migration Source Paths | `SQL/Table/OrderDb_01_Tables.sql:L270` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (9 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `ReturnId` | CreateRefundRequest.ReturnId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng SalesReturns. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.SalesReturns.ReturnId, VERIFIED_RUNTIME) |
| 2 | `ReturnNo` | Dynamic / SP-mapped | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ ReturnNo của thực thể SalesReturns. | NOT NULL; UNIQUE | `sample_value` | Shop_OrderDb.sys.columns (ord.SalesReturns.ReturnNo, VERIFIED_RUNTIME) |
| 3 | `OrderId` | RecordPaymentRequest.OrderId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | ord.SalesOrders.OrderId | - | - | - | NO | Khóa ngoại tham chiếu tới ord.SalesOrders.OrderId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.SalesReturns.OrderId, VERIFIED_RUNTIME) |
| 4 | `ExchangeOrderId` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | ord.SalesOrders.OrderId | - | - | - | NO | Khóa ngoại tham chiếu tới ord.SalesOrders.OrderId. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.SalesReturns.ExchangeOrderId, VERIFIED_RUNTIME) |
| 5 | `ReturnStatus` | Dynamic / SP-mapped | `string` | `VARCHAR(30)` | 30 | - | - | NO | ('APPROVED') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ReturnStatus của thực thể SalesReturns. | NOT NULL | `ACTIVE` | Shop_OrderDb.sys.columns (ord.SalesReturns.ReturnStatus, VERIFIED_RUNTIME) |
| 6 | `RefundAmount` | CreateRefundRequest.RefundAmount | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ RefundAmount của thực thể SalesReturns. | NOT NULL | `150000.00` | Shop_OrderDb.sys.columns (ord.SalesReturns.RefundAmount, VERIFIED_RUNTIME) |
| 7 | `Reason` | CancelOrderRequest.Reason | `string?` | `NVARCHAR(500)` | 500 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ Reason của thực thể SalesReturns. | Optional | `sample_value` | Shop_OrderDb.sys.columns (ord.SalesReturns.Reason, VERIFIED_RUNTIME) |
| 8 | `CreatedBy` | CreateOrderRequest.CreatedBy | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_OrderDb.sys.columns (ord.SalesReturns.CreatedBy, VERIFIED_RUNTIME) |
| 9 | `CreatedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_OrderDb.sys.columns (ord.SalesReturns.CreatedAtUtc, VERIFIED_RUNTIME) |

## TBL-ORDER-SHIPMENTLINES — `ord.ShipmentLines`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_OrderDb` / `ord` / `ShipmentLines` |
| Entity Name / Owner Service | `ShipmentLine` / `OrderService` |
| Business Description | Chi tiết dòng giao hàng gắn IssueMessageId đồng bộ với InventoryService. |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `ShipmentLineId` · FKs: 2 · UQs: 0 · CHECKs: 1 · Indexes: 1 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | None · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `1` |
| DDL / Migration Source Paths | `SQL/Table/OrderDb_01_Tables.sql:L169` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (7 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `ShipmentLineId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng ShipmentLines. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.ShipmentLines.ShipmentLineId, VERIFIED_RUNTIME) |
| 2 | `ShipmentId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | ord.Shipments.ShipmentId | - | - | - | NO | Khóa ngoại tham chiếu tới ord.Shipments.ShipmentId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.ShipmentLines.ShipmentId, VERIFIED_RUNTIME) |
| 3 | `OrderLineId` | ShipOrderLineRequest.OrderLineId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | ord.SalesOrderLines.OrderLineId | - | - | - | NO | Khóa ngoại tham chiếu tới ord.SalesOrderLines.OrderLineId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.ShipmentLines.OrderLineId, VERIFIED_RUNTIME) |
| 4 | `VariantRef` | CreateOrderLineRequest.VariantRef | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (VariantRef, không có Foreign Key vật lý). | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.ShipmentLines.VariantRef, VERIFIED_RUNTIME) |
| 5 | `SkuCode` | CreateOrderLineRequest.SkuCode | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ SkuCode của thực thể ShipmentLines. | NOT NULL | `SHI-001` | Shop_OrderDb.sys.columns (ord.ShipmentLines.SkuCode, VERIFIED_RUNTIME) |
| 6 | `ShippedQty` | Dynamic / SP-mapped | `decimal` | `DECIMAL(18,3)` | - | 18 | 3 | NO | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ShippedQty của thực thể ShipmentLines. | NOT NULL; CHECK ([ShippedQty]>(0)) | `10.000` | Shop_OrderDb.sys.columns (ord.ShipmentLines.ShippedQty, VERIFIED_RUNTIME) |
| 7 | `IssueMessageId` | Dynamic / SP-mapped | `Guid?` | `UNIQUEIDENTIFIER` | - | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ IssueMessageId của thực thể ShipmentLines. | Optional | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.ShipmentLines.IssueMessageId, VERIFIED_RUNTIME) |

## TBL-ORDER-SHIPMENTS — `ord.Shipments`

| Thuộc tính | Giá trị |
|---|---|
| Database / Schema / Table | `Shop_OrderDb` / `ord` / `Shipments` |
| Entity Name / Owner Service | `Shipment` / `OrderService` |
| Business Description | Phiếu giao hàng/xuất kho bán hàng (hỗ trợ giao hàng nhiều đợt — Partial Shipment). |
| Data Classification / Aggregate Root | Transaction Data / **No** |
| Primary Key / FKs / Indexes | `ShipmentId` · FKs: 1 · UQs: 1 · CHECKs: 0 · Indexes: 2 |
| Tenant Isolation / Soft Delete | Shared / Child-via-FK / Global · None (Append-only or Hard/Status-based) |
| Audit Fields / Concurrency Control | CreatedBy, CreatedAtUtc · Pessimistic/SP-level or None |
| Contains Sensitive Data / Retention | **No** · UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker) |
| Read/Write Pattern / Approx Rows | Read/Write OLTP · `1` |
| DDL / Migration Source Paths | `SQL/Table/OrderDb_01_Tables.sql:L148` |
| Verification Status / Known Issues | `VERIFIED_RUNTIME` · None verified |

### Chi tiết Toàn bộ Cột (13 cột)

| Ord | Column Name | Entity Property | CLR Type | DB Type | Len | Prec | Scale | Null | Default | PK | FK | UQ | Idx | Generated | Sens | Description | Validation | Example | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | `ShipmentId` | Dynamic / SP-mapped | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | PK | - | - | IX | - | NO | Khóa chính định danh duy nhất bản ghi của bảng Shipments. | NOT NULL; PK | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.Shipments.ShipmentId, VERIFIED_RUNTIME) |
| 2 | `ShipmentNo` | Dynamic / SP-mapped | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | UQ | IX | - | NO | Thuộc tính nghiệp vụ ShipmentNo của thực thể Shipments. | NOT NULL; UNIQUE | `127.0.0.1` | Shop_OrderDb.sys.columns (ord.Shipments.ShipmentNo, VERIFIED_RUNTIME) |
| 3 | `OrderId` | RecordPaymentRequest.OrderId | `Guid` | `UNIQUEIDENTIFIER` | - | - | - | NO | - | - | ord.SalesOrders.OrderId | - | - | - | NO | Khóa ngoại tham chiếu tới ord.SalesOrders.OrderId. | NOT NULL | `70000000-0000-0000-0000-000000000001` | Shop_OrderDb.sys.columns (ord.Shipments.OrderId, VERIFIED_RUNTIME) |
| 4 | `WarehouseRef` | CreateOrderLineRequest.WarehouseRef | `string` | `VARCHAR(50)` | 50 | - | - | NO | - | - | - | - | - | - | NO | Mã tham chiếu logic xuyên Microservice (WarehouseRef, không có Foreign Key vật lý). | NOT NULL | `sample_value` | Shop_OrderDb.sys.columns (ord.Shipments.WarehouseRef, VERIFIED_RUNTIME) |
| 5 | `CarrierCode` | ShipOrderRequest.CarrierCode | `string?` | `VARCHAR(50)` | 50 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CarrierCode của thực thể Shipments. | Optional | `SHI-001` | Shop_OrderDb.sys.columns (ord.Shipments.CarrierCode, VERIFIED_RUNTIME) |
| 6 | `TrackingNo` | ShipOrderRequest.TrackingNo | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ TrackingNo của thực thể Shipments. | Optional | `sample_value` | Shop_OrderDb.sys.columns (ord.Shipments.TrackingNo, VERIFIED_RUNTIME) |
| 7 | `ShipmentStatus` | Dynamic / SP-mapped | `string` | `VARCHAR(30)` | 30 | - | - | NO | ('PACKING') | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ShipmentStatus của thực thể Shipments. | NOT NULL | `ACTIVE` | Shop_OrderDb.sys.columns (ord.Shipments.ShipmentStatus, VERIFIED_RUNTIME) |
| 8 | `CodAmount` | ShipOrderRequest.CodAmount | `decimal` | `DECIMAL(18,2)` | - | 18 | 2 | NO | ((0)) | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CodAmount của thực thể Shipments. | NOT NULL | `150000.00` | Shop_OrderDb.sys.columns (ord.Shipments.CodAmount, VERIFIED_RUNTIME) |
| 9 | `CodStatus` | Dynamic / SP-mapped | `string?` | `VARCHAR(30)` | 30 | - | - | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ CodStatus của thực thể Shipments. | Optional | `ACTIVE` | Shop_OrderDb.sys.columns (ord.Shipments.CodStatus, VERIFIED_RUNTIME) |
| 10 | `ShippedAtUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ ShippedAtUtc của thực thể Shipments. | Optional | `2026-11-28T08:00:00Z` | Shop_OrderDb.sys.columns (ord.Shipments.ShippedAtUtc, VERIFIED_RUNTIME) |
| 11 | `DeliveredAtUtc` | Dynamic / SP-mapped | `DateTime?` | `DATETIME2(0)` | - | - | 0 | YES | - | - | - | - | - | - | NO | Thuộc tính nghiệp vụ DeliveredAtUtc của thực thể Shipments. | Optional | `2026-11-28T08:00:00Z` | Shop_OrderDb.sys.columns (ord.Shipments.DeliveredAtUtc, VERIFIED_RUNTIME) |
| 12 | `CreatedBy` | CreateOrderRequest.CreatedBy | `string?` | `VARCHAR(100)` | 100 | - | - | YES | - | - | - | - | - | - | NO | Định danh tài khoản thực hiện thao tác (Audit Actor). | Optional | `sample_value` | Shop_OrderDb.sys.columns (ord.Shipments.CreatedBy, VERIFIED_RUNTIME) |
| 13 | `CreatedAtUtc` | Dynamic / SP-mapped | `DateTime` | `DATETIME2(0)` | - | - | 0 | NO | (sysutcdatetime()) | - | - | - | - | DB_DEFAULT_GENERATED | NO | Thời điểm tạo bản ghi (UTC). | NOT NULL | `2026-11-28T08:00:00Z` | Shop_OrderDb.sys.columns (ord.Shipments.CreatedAtUtc, VERIFIED_RUNTIME) |
