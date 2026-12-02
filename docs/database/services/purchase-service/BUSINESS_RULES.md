# PurchaseService — 16. Business Rules & 17. State Machine

## 16. Business Rules Đang Được Thực thi (`ENFORCED`)

| Rule ID | Rule Name | Description | Trigger | Validation | Enforcement Layer | Related Tables | Expected Result | Test Case | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| BR-PUR-001 | Anti-Over-Receiving & Automatic AP Debt Creation | Khi ghi nhận nhập kho PO (pur.usp_PurchaseOrder_RecordReceipt), chặn tuyệt đối ReceivedQty > OrderedQty (THROW 50002), khóa PO WITH (UPDLOCK, HOLDLOCK) và tự động tạo/cộng dồn công nợ phải trả NCC (pur.SupplierDebts). | POST /api/purchaseorders/record-receipt | SP pur.usp_PurchaseOrder_RecordReceipt (TVP pur.tt_PoReceiptLine) | Database SP | pur.PurchaseOrders, pur.PurchaseOrderLines, pur.SupplierDebts | Cập nhật trạng thái PO (PARTIALLY_RECEIVED/RECEIVED) và ghi AP Debt nguyên tử | TEST-PUR-001 | SQL/Table/05_V5_Events_Cogs_SupplierAp_Rls.sql:L225-L298 |
| BR-PUR-002 | Accounts Payable Overpayment Prevention | Thanh toán công nợ NCC phải > 0 và không vượt quá số dư còn lại (OriginalAmount - PaidAmount); khóa dòng WITH (UPDLOCK, HOLDLOCK). | POST /api/suppliers/debts/{id}/pay | SP pur.usp_SupplierDebt_Pay (THROW 50002) | Database SP | pur.SupplierDebts, pur.SupplierDebtPayments | Cập nhật PaidAmount, Status (PARTIAL/PAID) và lưu lịch sử thanh toán | TEST-PUR-002 | SQL/Table/05_V5_Events_Cogs_SupplierAp_Rls.sql:L334-L378 |
| BR-PUR-003 | Supplier Master Data Validation | SupplierCode duy nhất; CooperationStatus thuộc {ACTIVE, SUSPENDED, TERMINATED}; PaymentTermDays/CreditLimit/LeadTimeDays/MinOrderValue >= 0; Rating trong [1.0, 5.0]. | POST/PUT /api/suppliers | MasterDataValidator + SP pur.usp_Supplier_Create/Update (THROW 50002/50003) | Application + Database SP | pur.Suppliers | Đảm bảo chất lượng dữ liệu nhà cung cấp | TEST-PUR-003 | SQL/Table/13_V6_MasterData_Business_Enrichment.sql:L201-L216; PurchaseAppService.cs:L47-L67 |


## 17. State Machine

```mermaid
stateDiagram-v2
    [*] --> DRAFT
    DRAFT --> APPROVED : Approve PO
    APPROVED --> PARTIALLY_RECEIVED : GRN Partial
    APPROVED --> RECEIVED : GRN Full
    PARTIALLY_RECEIVED --> RECEIVED : GRN Remaining
    RECEIVED --> CLOSED
    DRAFT --> CANCELLED
    APPROVED --> CANCELLED
```
