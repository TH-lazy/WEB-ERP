# PlatformService — Service & Database Overview (`SVC-PLATFORM`)

## 1. Service Overview
- **Service ID:** `SVC-PLATFORM` | **Tên Service:** `PlatformService` | **Port:** `:5107`
- **Project Path:** `API/PLATFORM_SERVICE/PlatformService/PlatformService.csproj`
- **Technology Stack:** .NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4
- **Background Workers:** None
- **Source Metrics:** 6 file C# · 5 Models/DTOs · 15 HTTP Endpoints · 14 Stored Procedures được gọi.

## 2. Business Responsibility
Quản lý gói thuê bao SaaS (sub.Plans, sub.TenantSubscriptions), trung tâm thông báo (ntf.Notifications), lưu trữ metadata tệp đính kèm + tệp vật lý cục bộ (fil.StoredFiles), quy trình phê duyệt đa cấp (wf.WorkflowDefinitions, ApprovalRequests, ApprovalActions) và Inbox chống trùng thông báo.

## 3. Bounded Context
**SaaS Subscriptions, Notification Center, Document/File Storage & Approval Workflows** — Quyền sở hữu: **Owner (Source of Truth for Platform Utilities)**.

## 4. Database Overview
- **Database ID:** `DB-PLATFORM` | **Database Name:** `Shop_PlatformDb`
- **DBMS:** Microsoft SQL Server `15.0.2000.5` (Express Edition (64-bit))
- **Compatibility Level:** `150` | **Collation:** `SQL_Latin1_General_CP1_CI_AS` | **Recovery Model:** `SIMPLE`
- **Dung lượng cấp phát (Runtime):** Data `8.00 MB` · Log `8.00 MB`
- **Tổng số đối tượng:** 6 Schemas · **8 Tables** · **88 Columns** · 8 PKs · 3 FKs · 3 UQs · 0 CHECKs · 48 DEFAULTs · **14 Indexes** · **14 SPs** · 0 Views · 0 Functions · 0 Triggers · 0 TVPs · 0 RLS Policies.

## 5. Database Provider
Microsoft.Data.SqlClient 6.1.4 + Dapper 2.1.66 (Zero Inline T-SQL / 100% Stored Procedures)

## 6. DbContext
- **Class:** `PlatformDbContext (Dapper SqlConnection Factory)`
- **Source Path:** `API/PLATFORM_SERVICE/PlatformService/Data/PlatformDbContext.cs`
- **Cơ chế:** Không dùng EF Core; triển khai Connection Factory (`CreateConnection() => new SqlConnection(_connectionString)`) kết hợp Dapper `CommandType.StoredProcedure`.

## 7. Schema Inventory
| Schema | Vai trò | Số bảng |
| --- | --- | --- |
| dbo | Schema thuộc Shop_PlatformDb | 0 |
| fil | Schema thuộc Shop_PlatformDb | 1 |
| msg | Schema thuộc Shop_PlatformDb | 1 |
| ntf | Schema thuộc Shop_PlatformDb | 1 |
| sub | Schema thuộc Shop_PlatformDb | 2 |
| wf | Schema thuộc Shop_PlatformDb | 3 |


## 8. Table Inventory
| Table ID | Table | Phân loại | AR | Primary Key | Cols | FKs | Idx | Approx Rows | Tenant Isolation | Concurrency | Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| TBL-PLATFORM-STOREDFILES | fil.StoredFiles | Transaction Data | Yes | FileId | 13 | 0 | 2 | 0 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PLATFORM-INBOXMESSAGES | msg.InboxMessages | Integration Data (Inbox) | No | InboxId | 4 | 0 | 2 | 1 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PLATFORM-NOTIFICATIONS | ntf.Notifications | Transaction Data | Yes | NotificationId | 14 | 0 | 2 | 4 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PLATFORM-PLANS | sub.Plans | Master / Configuration Data | No | PlanCode | 13 | 0 | 1 | 3 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PLATFORM-TENANTSUBSCRIPTIONS | sub.TenantSubscriptions | Transaction Data | Yes | SubscriptionId | 13 | 1 | 2 | 8 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PLATFORM-APPROVALACTIONS | wf.ApprovalActions | Transaction Data | No | ActionId | 7 | 1 | 1 | 0 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PLATFORM-APPROVALREQUESTS | wf.ApprovalRequests | Transaction Data | Yes | RequestId | 15 | 1 | 2 | 3 | OrganizationId Column (App/SP Filter) | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
| TBL-PLATFORM-WORKFLOWDEFINITIONS | wf.WorkflowDefinitions | Configuration Data | No | DefinitionId | 9 | 0 | 2 | 3 | Shared / Child-via-FK / Global | Pessimistic/SP-level or None | VERIFIED_RUNTIME |
