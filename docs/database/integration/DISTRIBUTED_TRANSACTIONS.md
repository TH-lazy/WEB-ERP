# Distributed Transactions & Saga Analysis — ERP ELITE

## 1. Sequence Diagram — Luồng Order-to-Cash (O2C) Saga & Event Bridge

```mermaid
sequenceDiagram
    autonumber
    actor Client as Storefront / POS Client
    participant GW as ApiGateway (:5100)
    participant ORD as OrderService (:5103)
    participant ODB as Shop_OrderDb
    participant INV as InventoryService (:5165)
    participant IDB as Shop_InventoryDb
    participant WKR as OutboxRelayWorker (15s)
    participant CRM as CrmService (:5105)
    participant ACC as AccountingService (:5108)
    participant PLT as PlatformService (:5107)

    Client->>GW: POST /api/orders (IdempotencyKey)
    GW->>ORD: Forward + X-Correlation-Id
    ORD->>ODB: Check IdempotencyKey
    loop Sorted by (WarehouseRef, VariantRef) ASC (Anti-Deadlock)
        ORD->>INV: POST /api/InventoryBalance/reserve (MessageId)
        INV->>IDB: SP Reserve (UPDLOCK, HOLDLOCK + Inbox Check)
        IDB-->>INV: Reserved OK
        INV-->>ORD: 200 OK
    end
    ORD->>ODB: SP ord.usp_Order_Create (TVP Lines, Status=RESERVED)
    alt SQL Failure after Reserve
        ORD->>INV: Best-Effort Compensate POST /release
    end
    ORD-->>Client: 200 Created (OrderNo, ExpiresAtUtc)

    Client->>GW: POST /api/payments (IdempotencyKey)
    GW->>ORD: RecordPaymentAsync
    ORD->>ODB: SP ord.usp_Payment_Record (COMMIT Transaction 1)
    Note over ORD,ODB: RISK-TXN-001: Enqueue OrderPaid runs in SEPARATE SQL call!
    ORD->>ODB: SP ord.usp_Outbox_EnqueueEvent (OrderPaid)

    WKR->>ODB: Poll msg.OutboxMessages (Status=Pending)
    WKR->>CRM: POST /api/events/order-paid (Inbox Idempotent -> Loyalty + AR)
    WKR->>ACC: POST /api/accounting/events/order-paid (Inbox -> TT200 GL)
    WKR->>PLT: POST /api/notifications/events (Inbox -> Notification)
    WKR->>ODB: MarkOutboxProcessed (Status=Processed)
```

## 2. Sequence Diagram — Luồng Procure-to-Pay (P2P) Nhập kho PO & Công nợ AP

```mermaid
sequenceDiagram
    autonumber
    actor Staff as Warehouse Staff
    participant INV as InventoryService (:5165)
    participant PUR as PurchaseService (:5104)
    participant PDB as Shop_PurchaseDb
    participant IDB as Shop_InventoryDb

    Staff->>INV: POST /api/InventoryBalance/receipt-po (BusinessDocNo=PO-...)
    INV->>PUR: POST /api/purchaseorders/record-receipt (Lines)
    PUR->>PDB: SP pur.usp_PurchaseOrder_RecordReceipt (UPDLOCK, HOLDLOCK)
    Note over PUR,PDB: Blocks Over-Receiving (THROW 50002) & Auto-Creates pur.SupplierDebts (AP)
    PDB-->>PUR: PO Updated (PARTIALLY_RECEIVED / RECEIVED) + AP Recorded
    PUR-->>INV: 200 OK
    INV->>IDB: SP inv.usp_ReceiptPo_Create (TVP inv.tt_ReceiptLine -> MWAC AvgCost + Ledger)
    Note over INV,IDB: RISK-TXN-003: If InventoryDb fails here, PurchaseDb is NOT compensated!
    IDB-->>INV: Receipt Document Created
    INV-->>Staff: 200 OK (PurchaseOrderStatus=SYNCED)
```

## 3. Phân tích Chuyên sâu Các Mẫu Giao dịch Phân tán (AS-IS)
1. **Local Transactions:** Triển khai chuẩn mực bên trong Stored Procedures với `SET NOCOUNT ON; SET XACT_ABORT ON; BEGIN TRAN ... COMMIT TRAN`.
2. **Saga Orchestration (OrderService → InventoryService):**
   - `OrderAppService.CreateAsync` sắp xếp các dòng hàng theo `(WarehouseRef, VariantRef)` tăng dần để tránh Deadlock, gọi `/reserve` tuần tự, sau đó tạo `SalesOrders` và bù trừ `/release` trong `catch{}`.
   - `OrderAppService.ShipAsync` gọi `/issue` trước rồi tạo `Shipments`, bù trừ `/restock` trong `catch{}`.
   - **Lỗ hổng:** Lệnh bù trừ đặt trong khối `catch { /* Best-effort */ }` không có bảng Saga State bền vững → nếu crash tiến trình hoặc mất mạng khi bù trừ sẽ để lại tồn kho bị giữ chỗ/trừ mồ côi.
3. **Transactional Outbox (Phát hiện sai lệch quan trọng!):**
   - `PaymentAppService.RecordPaymentAsync` và `OrderAppService.CreateReturnAsync` gọi `ord.usp_Outbox_EnqueueEvent` ở **một lệnh SQL tách rời SAU KHI transaction thanh toán/trả hàng đã commit** (và nuốt mọi exception trong `catch{}`). Đây là **Dual-Write không nguyên tử**, không phải True Transactional Outbox!
4. **Procure-to-Pay Ordering Inversion (`InventoryBalanceService.CreateReceiptPoAsync:L140-L166`):**
   - Gọi `PurchaseService` cập nhật `ReceivedQty` & mở `SupplierDebts` TRƯỚC khi ghi `Shop_InventoryDb` → nếu `Shop_InventoryDb` thất bại sẽ không có bù trừ ngược sang `PurchaseService`.
5. **Concurrency & Locking:**
   - Pessimistic Lock: `WITH (UPDLOCK, HOLDLOCK)` cho tồn kho/ví điểm/công nợ; `WITH (UPDLOCK, READPAST, ROWLOCK)` cho hàng đợi `qae.ExecutionJobs`.
   - Optimistic Lock: `ROWVERSION` cho `SalesOrders`, `Payments`, `InventoryBalances`, `Users` (ném `THROW 50009`).
