# AccountingService — 16. Business Rules & 17. State Machine

## 16. Business Rules Đang Được Thực thi (`ENFORCED`)

| Rule ID | Rule Name | Description | Trigger | Validation | Enforcement Layer | Related Tables | Expected Result | Test Case | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| BR-ACC-001 | TT200 Double-Entry Accounting Balance Invariant | Mọi bút toán Sổ cái phải có >= 2 dòng, mỗi dòng chỉ có Nợ hoặc Có > 0, mọi AccountCode phải tồn tại trong acc.ChartOfAccounts, và bắt buộc SUM(DebitAmount) == SUM(CreditAmount) > 0. | POST /api/accounting/journals & /events/order-paid, order-returned | AccountingAppService.ValidateDoubleEntryBalance + SP acc.usp_Journal_Post (THROW 50001/50002) + CHECK | Application + Database SP + CHECK | acc.JournalEntries, acc.JournalLines, acc.ChartOfAccounts | Bảo toàn cân đối Sổ cái kép 100% (verified 0 unbalanced headers at runtime) | TEST-ACC-001 | AccountingAppService.cs:L17-L53; SQL/Table/07_V6_AccountingDb_Level4.sql:L192-L198 |


## 17. State Machine

_Not Applicable — Service chủ yếu quản lý Master/Configuration/Ledger CRUD (trạng thái nhị phân `IsActive` hoặc Append-Only)._
