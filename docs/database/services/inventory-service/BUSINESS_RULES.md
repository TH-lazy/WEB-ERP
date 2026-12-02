# InventoryService — 16. Business Rules & 17. State Machine

## 16. Business Rules Đang Được Thực thi (`ENFORCED`)

| Rule ID | Rule Name | Description | Trigger | Validation | Enforcement Layer | Related Tables | Expected Result | Test Case | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| BR-INV-001 | Anti-Oversell Stock Invariant & Pessimistic Locking | QtyOnHand >= 0, QtyReserved >= 0, QtyReserved <= QtyOnHand, QtyAvailable = QtyOnHand - QtyReserved >= 0. Mọi Reserve/Release/Issue khóa dòng WITH (UPDLOCK, HOLDLOCK) và chống lặp bằng MessageId trong msg.InboxMessages. | POST /api/InventoryBalance/reserve, release, issue | CHECK constraints + SP UPDLOCK/HOLDLOCK + InboxMessages | Database CHECK + Database SP | inv.InventoryBalances, msg.InboxMessages | Chặn bán vượt tồn kho kể cả dưới tải đồng thời cao (THROW 50002) | TEST-INV-001 | SQL/Table/InventoryDb_01_Tables.sql; SQL/Func/05_Inventory_Api_Queries.sql; InventoryBalanceService.cs:L65-L119 |
| BR-INV-002 | Moving Weighted Average Cost (MWAC) Valuation | Khi nhập kho PO (CreateReceiptPoAsync), cập nhật AvgCost theo công thức bình quân gia quyền di động và ghi sổ thẻ kho trong cùng 1 transaction (SET XACT_ABORT ON). | POST /api/InventoryBalance/receipt-po | SP inv.usp_ReceiptPo_Create (TVP inv.tt_ReceiptLine) | Database SP | inv.InventoryBalances, inv.InventoryDocuments, inv.InventoryTxnLines | Cập nhật QtyOnHand, AvgCost, InventoryDocuments, InventoryTxns nguyên tử | TEST-INV-002 | SQL/Func/06_InventoryReceipt_Procedures.sql; InventoryBalanceService.cs:L121-L176 |
| BR-INV-003 | Two-Step Stock Transfer Integrity | Kho nguồn không được trùng kho đích; số lượng chuyển > 0; kho nguồn phải đủ tồn khả dụng khi xuất điều chuyển (Transfer-Out) trước khi kho đích nhận (Transfer-In). | POST /api/transfers & complete | SP inv.usp_StockTransfer_CreateOut / CompleteIn (THROW 50002) | Database SP | inv.StockTransfers, inv.InventoryBalances | Bảo toàn tổng tồn kho toàn hệ thống trong quá trình chuyển kho | TEST-INV-003 | SQL/Table/04_V4_Workflows_Serial_Fefo_Reports.sql:L359-L380 |
| BR-INV-004 | Serial/IMEI Uniqueness & FEFO Lot Allocation | Mỗi Serial/IMEI duy nhất và chỉ được gán bán 1 lần; hàng quản lý lô (Mỹ phẩm/F&B) cấp phát ưu tiên hạn sử dụng gần nhất (FEFO). | POST /api/serials/register, assign & /api/lots/allocate-fefo | Unique Constraint SerialNo + SP FEFO sorting by ExpiryDate ASC | Database Constraint + SP | inv.SerialItems, inv.InventoryLots | Ngăn bán trùng IMEI và giảm hao hụt hàng cận date | TEST-INV-004 | SQL/Table/04_V4_Workflows_Serial_Fefo_Reports.sql; InventoryBalanceService.cs:L223-L245 |


## 17. State Machine

```mermaid
stateDiagram-v2
    [*] --> IN_STOCK : Receipt / Register Serial
    IN_STOCK --> RESERVED : Sales Order Reserve
    RESERVED --> SOLD : Sales Issue / Assign Serial
    RESERVED --> IN_STOCK : Release / Cancel
    SOLD --> IN_STOCK : Return SELLABLE
    SOLD --> DAMAGED : Return DAMAGED
```
