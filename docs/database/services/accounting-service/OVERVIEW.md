# AccountingService — Service & Database Overview (`SVC-ACCOUNTING`)

## 1. Service Overview
- **Service ID:** `SVC-ACCOUNTING` | **Tên Service:** `AccountingService` | **Port:** `:5108`
- **Project Path:** `API/ACCOUNTING_SERVICE/AccountingService/AccountingService.csproj`
- **Technology Stack:** .NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4
- **Background Workers:** None
- **Source Metrics:** 6 file C# · 4 Models/DTOs · 7 HTTP Endpoints · 7 Stored Procedures được gọi.

## 2. Business Responsibility
Quản lý hệ thống tài khoản kế toán chuẩn Thông tư 200 (acc.ChartOfAccounts), ghi nhận bút toán kép tự động & thủ công (acc.JournalEntries, acc.JournalLines), đảm bảo cân đối Nợ = Có, hạch toán tự động từ sự kiện OrderPaid/OrderReturned và lập bảng cân đối phát sinh / báo cáo kết quả kinh doanh.

## 3. Bounded Context
**General Ledger (GL), TT200 Double-Entry Bookkeeping, Trial Balance & Income Statement** — Quyền sở hữu: **Owner (Source of Truth for General Ledger)**.

## 4. Database Overview
- **Database ID:** `DB-ACCOUNTING` | **Database Name:** `Shop_AccountingDb`
- **DBMS:** Microsoft SQL Server `15.0.2000.5` (Express Edition (64-bit))
- **Compatibility Level:** `150` | **Collation:** `SQL_Latin1_General_CP1_CI_AS` | **Recovery Model:** `SIMPLE`
- **Dung lượng cấp phát (Runtime):** Data `8.00 MB` · Log `8.00 MB`
- **Tổng số đối tượng:** 3 Schemas · **4 Tables** · **28 Columns** · 4 PKs · 2 FKs · 2 UQs · 2 CHECKs · 11 DEFAULTs · **9 Indexes** · **7 SPs** · 0 Views · 0 Functions · 0 Triggers · 1 TVPs · 0 RLS Policies.

## 5. Database Provider
Microsoft.Data.SqlClient 6.1.4 + Dapper 2.1.66 (Zero Inline T-SQL / 100% Stored Procedures)

## 6. DbContext
- **Class:** `AccountingDbContext (Dapper SqlConnection Factory)`
- **Source Path:** `API/ACCOUNTING_SERVICE/AccountingService/Data/AccountingDbContext.cs`
- **Cơ chế:** Không dùng EF Core; triển khai Connection Factory (`CreateConnection() => new SqlConnection(_connectionString)`) kết hợp Dapper `CommandType.StoredProcedure`.

## 7. Schema Inventory
| Schema | Vai trò | Số bảng |
| --- | --- | --- |
| acc | Schema thuộc Shop_AccountingDb | 3 |
| dbo | Schema thuộc Shop_AccountingDb | 0 |
| msg | Schema thuộc Shop_AccountingDb | 1 |


## 8. Table Inventory
| Table ID | Table | Phân loại | AR | Primary Key | Cols | FKs | Idx | Approx Rows | Tenant Isolation | Concurrency | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| TBL-ACCOUNTING-CHARTOFACCOUNTS | acc.ChartOfAccounts | Reference / Master Data (TT200) | No | AccountCode | 5 | 0 | 1 | 12 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-ACCOUNTING-JOURNALENTRIES | acc.JournalEntries | Transaction Data | Yes | JournalEntryId | 12 | 0 | 3 | 4 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-ACCOUNTING-JOURNALLINES | acc.JournalLines | Transaction Data | No | JournalLineId | 7 | 2 | 3 | 15 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-ACCOUNTING-INBOXMESSAGES | msg.InboxMessages | Integration Data (Inbox) | No | InboxId | 4 | 0 | 2 | 1 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
