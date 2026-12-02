# OrderService — Service & Database Overview (`SVC-ORDER`)

## 1. Service Overview
- **Service ID:** `SVC-ORDER` | **Tên Service:** `OrderService` | **Port:** `:5103`
- **Project Path:** `API/ORDER_SERVICE/OrderService/OrderService.csproj`
- **Technology Stack:** .NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4
- **Background Workers:** OrderExpirationWorker (60s poll -> auto-cancel expired RESERVED orders & release stock), OutboxRelayWorker (15s poll -> RabbitMQ + HTTP Event Bridge to CrmService, AccountingService, PlatformService)
- **Source Metrics:** 11 file C# · 10 Models/DTOs · 15 HTTP Endpoints · 23 Stored Procedures được gọi.

## 2. Business Responsibility
Quản lý toàn bộ vòng đời đơn bán hàng (POS/Web/B2B), phân bổ chiết khấu (Proration), giữ chỗ/xuất kho/hoàn kho Saga qua InventoryService, thu tiền/Webhook IPN (HMAC-SHA256)/hoàn tiền, hóa đơn bán hàng, trả hàng và phát sự kiện OrderPaid/OrderReturned qua Outbox.

## 3. Bounded Context
**Order-to-Cash (O2C), Sales Orders, Payments, Refunds, Shipments, Returns & Invoices** — Quyền sở hữu: **Owner (Source of Truth for Sales & Payments)**.

## 4. Database Overview
- **Database ID:** `DB-ORDER` | **Database Name:** `Shop_OrderDb`
- **DBMS:** Microsoft SQL Server `15.0.2000.5` (Express Edition (64-bit))
- **Compatibility Level:** `150` | **Collation:** `SQL_Latin1_General_CP1_CI_AS` | **Recovery Model:** `SIMPLE`
- **Dung lượng cấp phát (Runtime):** Data `8.00 MB` · Log `8.00 MB`
- **Tổng số đối tượng:** 3 Schemas · **14 Tables** · **182 Columns** · 14 PKs · 16 FKs · 10 UQs · 8 CHECKs · 56 DEFAULTs · **30 Indexes** · **23 SPs** · 0 Views · 0 Functions · 0 Triggers · 3 TVPs · 0 RLS Policies.

## 5. Database Provider
Microsoft.Data.SqlClient 6.1.4 + Dapper 2.1.66 (Zero Inline T-SQL / 100% Stored Procedures)

## 6. DbContext
- **Class:** `OrderDbContext (Dapper SqlConnection Factory)`
- **Source Path:** `API/ORDER_SERVICE/OrderService/Data/OrderDbContext.cs`
- **Cơ chế:** Không dùng EF Core; triển khai Connection Factory (`CreateConnection() => new SqlConnection(_connectionString)`) kết hợp Dapper `CommandType.StoredProcedure`.

## 7. Schema Inventory
| Schema | Vai trò | Số bảng |
| --- | --- | --- |
| dbo | Schema thuộc Shop_OrderDb | 0 |
| msg | Schema thuộc Shop_OrderDb | 2 |
| ord | Schema thuộc Shop_OrderDb | 12 |


## 8. Table Inventory
| Table ID | Table | Phân loại | AR | Primary Key | Cols | FKs | Idx | Approx Rows | Tenant Isolation | Concurrency | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| TBL-ORDER-INBOXMESSAGES | msg.InboxMessages | Integration Data (Inbox) | No | InboxMessageId | 8 | 0 | 2 | 0 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-ORDER-OUTBOXMESSAGES | msg.OutboxMessages | Integration Data (Outbox) | No | OutboxMessageId | 11 | 0 | 2 | 1 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-ORDER-ORDERPROMOTIONS | ord.OrderPromotions | Transaction Data | No | OrderPromotionId | 7 | 1 | 1 | 2 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-ORDER-ORDERSTATUSHISTORIES | ord.OrderStatusHistories | Audit / Historical Data | No | HistoryId | 7 | 1 | 1 | 11 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-ORDER-PAYMENTREFUNDS | ord.PaymentRefunds | Transaction Data | No | RefundId | 13 | 2 | 2 | 0 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-ORDER-PAYMENTS | ord.Payments | Transaction Data | Yes | PaymentId | 22 | 1 | 3 | 6 | Shared / Child-via-FK / Global | Optimistic Lock (ROWVERSION) | VERIFIED_RUNTIME |
| TBL-ORDER-PAYMENTWEBHOOKLOGS | ord.PaymentWebhookLogs | Integration / Audit Data | No | WebhookLogId | 10 | 0 | 2 | 0 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-ORDER-SALESINVOICES | ord.SalesInvoices | Transaction Data | No | InvoiceId | 13 | 2 | 2 | 1 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-ORDER-SALESORDERLINES | ord.SalesOrderLines | Transaction Data | No | OrderLineId | 23 | 1 | 2 | 13 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-ORDER-SALESORDERS | ord.SalesOrders | Transaction Data | Yes | OrderId | 29 | 1 | 7 | 8 | OrganizationId Column (App/SP Filter) | Optimistic Lock (ROWVERSION) | VERIFIED_RUNTIME |
| TBL-ORDER-SALESRETURNLINES | ord.SalesReturnLines | Transaction Data | No | ReturnLineId | 10 | 2 | 1 | 1 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-ORDER-SALESRETURNS | ord.SalesReturns | Transaction Data | No | ReturnId | 9 | 2 | 2 | 1 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-ORDER-SHIPMENTLINES | ord.ShipmentLines | Transaction Data | No | ShipmentLineId | 7 | 2 | 1 | 1 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-ORDER-SHIPMENTS | ord.Shipments | Transaction Data | No | ShipmentId | 13 | 1 | 2 | 1 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
