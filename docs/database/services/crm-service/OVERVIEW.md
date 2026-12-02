# CrmService — Service & Database Overview (`SVC-CRM`)

## 1. Service Overview
- **Service ID:** `SVC-CRM` | **Tên Service:** `CrmService` | **Port:** `:5105`
- **Project Path:** `API/CRM_SERVICE/CrmService/CrmService.csproj`
- **Technology Stack:** .NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4
- **Background Workers:** None
- **Source Metrics:** 8 file C# · 9 Models/DTOs · 14 HTTP Endpoints · 14 Stored Procedures được gọi.

## 2. Business Responsibility
Quản lý hồ sơ khách hàng (B2C/B2B, MST, hạn mức công nợ), nhóm khách hàng, ví điểm thưởng cửa hàng & ví điểm liên chuỗi (EcosystemLoyaltyWallets/Ledger), công nợ phải thu khách hàng (AR) và tiêu thụ idempotent sự kiện OrderPaid/OrderReturned qua msg.InboxMessages.

## 3. Bounded Context
**Customer Master, Loyalty Wallets (Single-Store & Cross-Store Ecosystem) & Accounts Receivable (AR)** — Quyền sở hữu: **Owner (Source of Truth for Customers, Loyalty & AR)**.

## 4. Database Overview
- **Database ID:** `DB-CRM` | **Database Name:** `Shop_CrmDb`
- **DBMS:** Microsoft SQL Server `15.0.2000.5` (Express Edition (64-bit))
- **Compatibility Level:** `150` | **Collation:** `SQL_Latin1_General_CP1_CI_AS` | **Recovery Model:** `SIMPLE`
- **Dung lượng cấp phát (Runtime):** Data `8.00 MB` · Log `8.00 MB`
- **Tổng số đối tượng:** 3 Schemas · **8 Tables** · **70 Columns** · 8 PKs · 5 FKs · 4 UQs · 2 CHECKs · 24 DEFAULTs · **14 Indexes** · **14 SPs** · 0 Views · 0 Functions · 0 Triggers · 0 TVPs · 0 RLS Policies.

## 5. Database Provider
Microsoft.Data.SqlClient 6.1.4 + Dapper 2.1.66 (Zero Inline T-SQL / 100% Stored Procedures)

## 6. DbContext
- **Class:** `CrmDbContext (Dapper SqlConnection Factory)`
- **Source Path:** `API/CRM_SERVICE/CrmService/Data/CrmDbContext.cs`
- **Cơ chế:** Không dùng EF Core; triển khai Connection Factory (`CreateConnection() => new SqlConnection(_connectionString)`) kết hợp Dapper `CommandType.StoredProcedure`.

## 7. Schema Inventory
| Schema | Vai trò | Số bảng |
| --- | --- | --- |
| crm | Schema thuộc Shop_CrmDb | 7 |
| dbo | Schema thuộc Shop_CrmDb | 0 |
| msg | Schema thuộc Shop_CrmDb | 1 |


## 8. Table Inventory
| Table ID | Table | Phân loại | AR | Primary Key | Cols | FKs | Idx | Approx Rows | Tenant Isolation | Concurrency | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| TBL-CRM-CUSTOMERDEBTS | crm.CustomerDebts | Transaction Data | No | DebtId | 9 | 1 | 1 | 1 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-CRM-CUSTOMERGROUPS | crm.CustomerGroups | Reference Data | No | GroupId | 6 | 0 | 2 | 6 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-CRM-CUSTOMERS | crm.Customers | Master Data (PII) | Yes | CustomerId | 19 | 1 | 3 | 5 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-CRM-ECOSYSTEMLOYALTYLEDGER | crm.EcosystemLoyaltyLedger | Transaction Data | No | LedgerId | 12 | 1 | 2 | 4 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-CRM-ECOSYSTEMLOYALTYWALLETS | crm.EcosystemLoyaltyWallets | Transaction Data | Yes | WalletId | 9 | 0 | 2 | 2 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-CRM-LOYALTYTXNS | crm.LoyaltyTxns | Transaction Data | No | LoyaltyTxnId | 7 | 1 | 1 | 0 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-CRM-LOYALTYWALLETS | crm.LoyaltyWallets | Transaction Data | No | WalletId | 5 | 1 | 2 | 5 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-CRM-INBOXMESSAGES | msg.InboxMessages | Integration Data (Inbox) | No | MessageId | 3 | 0 | 1 | 3 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
