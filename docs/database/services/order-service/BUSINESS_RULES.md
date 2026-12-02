# OrderService — 16. Business Rules & 17. State Machine

## 16. Business Rules Đang Được Thực thi (`ENFORCED`)

| Rule ID | Rule Name | Description | Trigger | Validation | Enforcement Layer | Related Tables | Expected Result | Test Case | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| BR-ORD-001 | Idempotent Order Creation, Deadlock-Free Lock Order & Voucher Proration | Chống tạo đơn lặp qua IdempotencyKey; sắp xếp dòng hàng theo (WarehouseRef, VariantRef) tăng dần trước khi gọi Reserve để tránh Deadlock; phân bổ chiết khấu cấp đơn xuống từng dòng (dồn dư vào dòng cuối). | POST /api/orders | OrderAppService.CreateAsync + OrderDomainRules.ComputeLinesWithProration + SP ord.usp_Order_Create | Application + Database Unique Index + SP | ord.SalesOrders, ord.SalesOrderLines | Tổng NetLineTotal + ShippingFee khớp 100% GrandTotal; replay trả đơn cũ | TEST-ORD-001 | OrderAppService.cs:L52-L149; OrderDomainRules.cs:L38-L82 |
| BR-ORD-002 | Order State Machine & Optimistic Concurrency (RowVersion) | Mọi chuyển trạng thái đơn hàng phải tuân thủ đồ thị AllowedOrderTransitions (VD không hủy đơn đã COMPLETED); thao tác Cancel kiểm tra RowVersion và ném THROW 50009 khi xung đột đồng thời. | POST /api/orders/{id}/cancel, ship, return | OrderDomainRules.CanTransitionOrder + SP kiểm tra @RowVersion | Application + Database SP | ord.SalesOrders | Ngăn hủy đơn song song với xuất kho/thanh toán (400/409 Conflict) | TEST-ORD-002 | OrderDomainRules.cs:L17-L32; SQL/Func/07_Sales.sql:L262 |
| BR-ORD-003 | Shipment & Return Quantity Caps | Tổng số lượng giao không vượt quá (Qty - ShippedQty - CancelledQty); tổng số lượng trả không vượt quá số lượng đã giao (THROW 50004). | POST /api/orders/{id}/ship & /return | OrderAppService.ShipAsync + SP ord.usp_Shipment_Create / ord.usp_SalesReturn_Create | Application + Database SP | ord.SalesOrderLines, ord.ShipmentLines, ord.SalesReturnLines | Chặn giao vượt đơn hoặc trả vượt số đã giao | TEST-ORD-003 | OrderAppService.cs:L230-L233; SQL/Func/07_Sales.sql:L360,L429 |
| BR-ORD-004 | Payment/Refund Idempotency, Refund Cap & Webhook HMAC Replay Protection | Thanh toán/Hoàn tiền bắt buộc IdempotencyKey; tổng hoàn tiền <= tổng đã thu (THROW 50005); Webhook IPN xác thực HMAC-SHA256 (FixedTimeEquals), cửa sổ thời gian ±5 phút và chống trùng ProviderEventId. | POST /api/payments, /refunds, /webhook | PaymentAppService + HmacSignatureHelper + SP ord.usp_Payment_* | Application Security + Database SP + Unique Index | ord.Payments, ord.PaymentRefunds, ord.PaymentWebhookLogs | Chống thu tiền/hoàn tiền lặp và chống giả mạo/replay webhook | TEST-ORD-004 | PaymentAppService.cs:L35-L265; SecurityAndSearchHelpers.cs:L15-L29 |


## 17. State Machine

```mermaid
stateDiagram-v2
    [*] --> PENDING_RESERVE
    PENDING_RESERVE --> RESERVED : Reserve Stock OK
    PENDING_RESERVE --> CANCELLED : Reserve Failed
    RESERVED --> CONFIRMED : Payment / Confirm
    RESERVED --> PARTIAL_SHIPPED : Partial Issue
    RESERVED --> SHIPPED : Full Issue
    RESERVED --> CANCELLED : Manual / ExpirationWorker
    CONFIRMED --> PARTIAL_SHIPPED
    CONFIRMED --> SHIPPED
    CONFIRMED --> CANCELLED
    PARTIAL_SHIPPED --> SHIPPED
    PARTIAL_SHIPPED --> COMPLETED
    PARTIAL_SHIPPED --> RETURNED
    SHIPPED --> COMPLETED
    SHIPPED --> RETURNED
    COMPLETED --> RETURNED
    CANCELLED --> PAID_OUT_OF_STOCK : Late Webhook
    PAID_OUT_OF_STOCK --> CANCELLED : Refunded
```
