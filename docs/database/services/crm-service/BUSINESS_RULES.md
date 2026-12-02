# CrmService — 16. Business Rules & 17. State Machine

## 16. Business Rules Đang Được Thực thi (`ENFORCED`)

| Rule ID | Rule Name | Description | Trigger | Validation | Enforcement Layer | Related Tables | Expected Result | Test Case | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| BR-CRM-001 | Idempotent OrderPaid Loyalty Earn & B2B AR Creation | Tiêu thụ OrderPaid chống lặp qua msg.InboxMessages; tích điểm FLOOR(PaidAmount / 10,000) vào ví liên chuỗi (UPDLOCK, HOLDLOCK); nếu GrandTotal > PaidAmount tự mở công nợ phải thu AR (DueDate +30 ngày). | POST /api/events/order-paid | SP crm.usp_Event_HandleOrderPaid | Database SP | crm.EcosystemLoyaltyWallets, crm.EcosystemLoyaltyLedger, crm.CustomerDebts, msg.InboxMessages | Cộng điểm và ghi AR nguyên tử; message trùng trả AlreadyProcessed=1 | TEST-CRM-001 | SQL/Table/05_V5_Events_Cogs_SupplierAp_Rls.sql:L35-L108 |
| BR-CRM-002 | Idempotent OrderReturned Loyalty Clawback | Khi trả hàng (OrderReturned), thu hồi CEILING(RefundAmount / 10,000) điểm từ ví liên chuỗi nhưng không trừ âm số dư (clamp về 0). | POST /api/events/order-returned | SP crm.usp_Event_HandleOrderReturned | Database SP | crm.EcosystemLoyaltyWallets, crm.EcosystemLoyaltyLedger, msg.InboxMessages | Thu hồi điểm an toàn, chống âm số dư ví | TEST-CRM-002 | SQL/Table/05_V5_Events_Cogs_SupplierAp_Rls.sql:L113-L167 |
| BR-CRM-003 | Non-Negative Loyalty Balance & AR Payment Validation | Điểm thưởng không được quy đổi vượt số dư hiện có (THROW 50002); thu công nợ AR phải > 0 và không vượt số dư nợ. | POST /api/loyalty/adjust & /api/customers/debts/{id}/pay | CrmAppService + SP crm.usp_Loyalty_Adjust / crm.usp_CustomerDebt_Pay | Application + Database SP | crm.LoyaltyWallets, crm.CustomerDebts | Chặn âm điểm thưởng và chặn thu vượt công nợ | TEST-CRM-003 | SQL/Func/04_CRM.sql:L221-L289; CrmAppService.cs:L68-L82 |


## 17. State Machine

_Not Applicable — Service chủ yếu quản lý Master/Configuration/Ledger CRUD (trạng thái nhị phân `IsActive` hoặc Append-Only)._
