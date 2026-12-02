# AccountingService — Data Model, Master Data & Reference Data

## 9. Conceptual Data Model
- **Bounded Context:** General Ledger (GL), TT200 Double-Entry Bookkeeping, Trial Balance & Income Statement
- **Aggregate Roots chính:** `acc.JournalEntries`.
- Toàn bộ thực thể thuộc miền `AccountingService` được cô lập hoàn toàn trong `Shop_AccountingDb`, chỉ giao tiếp với các miền khác qua mã tham chiếu logic (`OrganizationId`, `VariantRef`, `ProductRef`, `OrderNo`...) hoặc sự kiện Outbox/Inbox.

## 10. Logical Data Model
- Chuẩn hóa **3NF** cho các thực thể cốt lõi kết hợp **denormalized snapshot columns** tại các bảng giao dịch/bản sao để tránh truy vấn xuyên database (VD: `ProductNameSnapshot`, `UnitCostSnapshot`, `CatalogVariantSnapshots`).
- Tổng số quan hệ khóa ngoại vật lý nội bộ: **2** (chi tiết trong [CONSTRAINTS.md](./CONSTRAINTS.md)).

## 11. Physical Data Model
- Lưu trữ trên SQL Server với Clustered Primary Key (`UNIQUEIDENTIFIER` hoặc `BIGINT IDENTITY`), sử dụng `DATETIME2(0)` chuẩn UTC, `DECIMAL(18,2..4)` cho số liệu tài chính/kho, và `ROWVERSION` cho kiểm soát xung đột đồng thời.
- Các đối tượng lập trình vật lý:
  - **Stored Procedures (7):** `acc.usp_Account_GetAll`, `acc.usp_Event_PostOrderPaid`, `acc.usp_Event_PostOrderReturned`, `acc.usp_Journal_GetPaged`, `acc.usp_Journal_Post`, `acc.usp_Report_IncomeStatement`, `acc.usp_Report_TrialBalance`
  - **Table-Valued Parameters (1):** `acc.JournalLineTvp`
  - **Views (0):** None
  - **Functions (0):** None
  - **Triggers (0):** None

## 19. Master Data
| Table | Mô tả nghiệp vụ | Tenant Isolation | Approx Rows |
| --- | --- | --- | --- |
| acc.ChartOfAccounts | Hệ thống tài khoản kế toán Việt Nam chuẩn Thông tư 200 (111, 112, 131, 156, 331, 3331, 511, 521, 632...). | Shared / Child-via-FK / Global | 12 |


## 20. Reference Data
| Table | Mô tả nghiệp vụ | Soft Delete / Active | Approx Rows |
| --- | --- | --- | --- |
| acc.ChartOfAccounts | Hệ thống tài khoản kế toán Việt Nam chuẩn Thông tư 200 (111, 112, 131, 156, 331, 3331, 511, 521, 632...). | IsActive Flag (Logical Deactivation) | 12 |
