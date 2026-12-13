# Kiến trúc Cơ sở Dữ liệu Tổng thể (AS-IS) — ERP ELITE

> **Trạng thái:** AS-IS (`VERIFIED_RUNTIME` + `VERIFIED_SOURCE`) | **Phiên bản:** `1.0.0`

## 1. Tổng quan Hệ thống
ERP ELITE là hệ thống quản trị doanh nghiệp bán lẻ đa ngành (8 ngành hàng: Mobile, PC/Laptop, Điện máy, Thời trang, Giày dép, Trang sức, Mỹ phẩm, F&B) xây dựng theo kiến trúc **Microservices (.NET 8)** kết hợp Frontend **React 19 / Vite 8** và nền tảng kiểm thử tự động độc lập **ERP.QA**.

## 2. Phạm vi Tài liệu
- Toàn bộ 10 dịch vụ backend thuộc giải pháp `API/ERP_ELITE.sln` (9 dịch vụ miền nghiệp vụ + `ApiGateway`), thư viện dùng chung `ERP.BuildingBlocks`, nền tảng QA độc lập `QA/src/ERP.QA.sln` (`ERP.QA.Api`, `ERP.QA.Worker`, `Shop_QaDb`), tầng giao diện `WEB/` và pipeline ETL `scripts/scraper/`.
- Khảo sát kết hợp 3 nguồn: **Deployed Runtime Schema** (truy vấn chỉ đọc `sys.*` trên máy chủ Shared SQL Server), **Migration/DDL Schema** (`SQL/` & `QA/sql/`) và **Intended Application Schema** (mã nguồn C# `Repositories`, `Services`, `Models`, `Controllers`, `Workers`).

## 3. Kiến trúc Microservice Hiện tại
Hệ thống vận hành theo mô hình **Database-per-Service** trên **một instance SQL Server dùng chung** ở môi trường local (protected shared SQL) và một container SQL Server 2022 ở `docker-compose.yml` (riêng `ERP.QA` tách container `qa-sqlserver:1434` hoặc `JsonFile`). Mọi request từ client đi qua duy nhất `ApiGateway (:5100)`.

```mermaid
flowchart TB
    WEB["WEB Frontend SPA (React 19 / Vite 8 :5173, 16 Multi-Store Ports)"]
    GW["ApiGateway (:5100) — Reverse Proxy, Rate Limit, OWASP Headers, Blocks /events"]
    WEB --> GW

    subgraph ERP_SERVICES["ERP ELITE Core Microservices (.NET 8 + Dapper + 100% Stored Procedures)"]
        ID["IdentityService (:5101)<br/>+ IdentityOutboxWorker"]
        SET["SettingsService (:5106)"]
        CAT["ProductService (:5102)<br/>+ MeilisearchSyncService"]
        INV["InventoryService (:5165)"]
        ORD["OrderService (:5103)<br/>+ OrderExpirationWorker<br/>+ OutboxRelayWorker"]
        PUR["PurchaseService (:5104)"]
        CRM["CrmService (:5105)"]
        PLT["PlatformService (:5107)"]
        ACC["AccountingService (:5108)"]
    end

    GW --> ID & SET & CAT & INV & ORD & PUR & CRM & PLT & ACC

    subgraph SQL_INSTANCE["Microsoft SQL Server 2019+ (shared SQL) — Database-per-Service"]
        DB_ID[("Shop_IdentityDb<br/>31 tables | iam, msg")]
        DB_SET[("Shop_SettingsDb<br/>10 tables | cfg")]
        DB_CAT[("Shop_CatalogDb<br/>17 tables | cat, sec RLS")]
        DB_INV[("Shop_InventoryDb<br/>25 tables | inv, msg")]
        DB_ORD[("Shop_OrderDb<br/>14 tables | ord, msg")]
        DB_PUR[("Shop_PurchaseDb<br/>6 tables | pur")]
        DB_CRM[("Shop_CrmDb<br/>8 tables | crm, msg")]
        DB_PLT[("Shop_PlatformDb<br/>8 tables | fil, ntf, sub, wf, msg")]
        DB_ACC[("Shop_AccountingDb<br/>4 tables | acc, msg")]
    end

    ID --> DB_ID
    SET --> DB_SET
    CAT --> DB_CAT
    INV --> DB_INV
    ORD --> DB_ORD
    PUR --> DB_PUR
    CRM --> DB_CRM
    PLT --> DB_PLT
    ACC --> DB_ACC

    subgraph NON_REL["Auxiliary & Non-Relational Infrastructure"]
        REDIS["Redis 7 (:6379)<br/>Configured in Docker ONLY<br/>NOT wired in C# DI"]
        RMQ["RabbitMQ 3 (:5672/:15672)<br/>Optional HTTP Mgmt Publish<br/>Default Enabled=false"]
        MEILI["Meilisearch v1.11 (:7700)<br/>Optional Dry-Run Default"]
        FS["Local File Storage<br/>PlatformService/Storage/Uploads"]
    end

    ID -. "Optional HTTP Publish" .-> RMQ
    ORD -. "Optional HTTP Publish" .-> RMQ
    CAT -. "Optional Dry-Run Sync" .-> MEILI
    PLT --> FS

    subgraph QA_STACK["Isolated Enterprise QA Platform (Zero Production Coupling)"]
        QA_API["ERP.QA.Api (:5200) & ERP.QA.Worker"]
        QA_JSON["JsonFileQaRepository (Local Default)<br/>+ LocalEvidenceStore (SHA-256)"]
        DB_QA[("Shop_QaDb (DDL Migration 01+02)<br/>15 tables | Docker SQL 2022 :1434")]
        QA_API --> QA_JSON
        QA_API -. "SqlServer Provider" .-> DB_QA
    end
```

## 4. Database Topology
- **Local Runtime (`VERIFIED_RUNTIME`):** 9 cơ sở dữ liệu ONLINE trên máy chủ SQL dùng chung — `Microsoft SQL Server 2019 (RTM) - 2019+ Express Edition`, Compatibility Level `150`, Collation `SQL_Latin1_General_CP1_CI_AS`, Recovery Model `SIMPLE`. Tổng dung lượng cấp phát Data ~592 MB, Log ~1,096 MB (lớn nhất: `Shop_CatalogDb` 328 MB data / 584 MB log và `Shop_InventoryDb` 200 MB data / 456 MB log).
- **Docker Compose (`VERIFIED_SOURCE`):** `mcr.microsoft.com/mssql/server:2022-latest` cho 9 ERP DBs (`:1433`) và container riêng `erp-qa-sqlserver` (`:1434`) cho `Shop_QaDb`.

```mermaid
flowchart TB
    subgraph LOCAL["Local Runtime Environment (ADMIN — VERIFIED_RUNTIME)"]
        SQL19["SQL Server 2019+ (2019+)<br/>Recovery: SIMPLE | Collation: SQL_Latin1_General_CP1_CI_AS<br/>9 Online DBs | Total Data: ~592 MB | Total Log: ~1,096 MB"]
        LOCAL_FS["Local Disk Storage<br/>PlatformService/Storage/Uploads<br/>QA/artifacts/evidence & qa-state.json"]
        MEM["In-Process IMemoryCache<br/>(Identity, Product, Settings, Platform, Accounting)"]
    end

    subgraph DOCKER["Docker Compose Topology (docker-compose.yml & docker-compose.qa.yml)"]
        SQL22["erp-sqlserver: SQL Server 2022 (:1433)<br/>Volume: erp_sql_data"]
        QA_SQL22["erp-qa-sqlserver: SQL Server 2022 (:1434)<br/>Shop_QaDb | Volume: erp_qa_sql_data"]
        D_REDIS["erp-redis: Redis 7 (:6379) — UNWIRED in C#"]
        D_RMQ["erp-rabbitmq: RabbitMQ 3 (:5672/:15672) — Optional HTTP"]
        D_MEILI["erp-meilisearch: Meilisearch v1.11 (:7700) — Dry-Run"]
    end
```

## 5. Database Strategy
- **Database-per-Service** (100% tuân thủ tại tầng ứng dụng runtime — mỗi service chỉ giữ đúng 1 `DefaultConnection` tới 1 database duy nhất).
- **100% Stored Procedures / Zero Inline T-SQL** (quy định bắt buộc tại quy chuẩn kỹ thuật dự án và kiểm tra tự động trong `.github/workflows/ci.yml:L18-L28`). Không sử dụng Entity Framework Core; toàn bộ data access dùng **Dapper 2.1.66 + Microsoft.Data.SqlClient 6.1.4** gọi `CommandType.StoredProcedure` kết hợp **Table-Valued Parameters (TVP)** (13 TVPs).

## 6. Database Provider và Version
- **Runtime DBMS:** Microsoft SQL Server 2019+ `2019+` (`VERIFIED_RUNTIME`).
- **ADO.NET Driver & Micro-ORM:** `Microsoft.Data.SqlClient 6.1.4` + `Dapper 2.1.66` trên `.NET 8.0` (`VERIFIED_SOURCE` từ toàn bộ 9 file `.csproj`).

## 7. Database Ownership
Mỗi database có duy nhất 1 Microservice sở hữu toàn quyền ghi (Write Owner). Chi tiết xem [DATA_OWNERSHIP.md](./DATA_OWNERSHIP.md).

```mermaid
flowchart LR
    GW["ApiGateway (:5100)"] -. "Stateless (No DB)" .-> NODB["No Database"]
    ID["IdentityService (:5101)"] --> DB_ID[("Shop_IdentityDb (31T / 301C)")]
    SET["SettingsService (:5106)"] --> DB_SET[("Shop_SettingsDb (10T / 69C)")]
    CAT["ProductService (:5102)"] --> DB_CAT[("Shop_CatalogDb (17T / 171C)")]
    INV["InventoryService (:5165)"] --> DB_INV[("Shop_InventoryDb (25T / 427C)")]
    ORD["OrderService (:5103)"] --> DB_ORD[("Shop_OrderDb (14T / 182C)")]
    PUR["PurchaseService (:5104)"] --> DB_PUR[("Shop_PurchaseDb (6T / 71C)")]
    CRM["CrmService (:5105)"] --> DB_CRM[("Shop_CrmDb (8T / 70C)")]
    PLT["PlatformService (:5107)"] --> DB_PLT[("Shop_PlatformDb (8T / 88C)")]
    ACC["AccountingService (:5108)"] --> DB_ACC[("Shop_AccountingDb (4T / 28C)")]
    QA["ERP.QA Api+Worker (:5200)"] --> DB_QA[("Shop_QaDb (15T / 160C) / JsonFile")]
```

## 8. Bounded Context
Hệ thống phân chia thành 10 Bounded Context rõ ràng (6 lõi thương mại + 4 hỗ trợ/quản trị).

```mermaid
flowchart TB
    subgraph CORE["Core Commercial Contexts"]
        BC_CAT["Catalog & Pricing Context<br/>(ProductService / Shop_CatalogDb)"]
        BC_INV["Warehouse & Inventory Context<br/>(InventoryService / Shop_InventoryDb)"]
        BC_ORD["Order-to-Cash Context<br/>(OrderService / Shop_OrderDb)"]
        BC_PUR["Procure-to-Pay Context<br/>(PurchaseService / Shop_PurchaseDb)"]
        BC_CRM["Customer & Loyalty Context<br/>(CrmService / Shop_CrmDb)"]
        BC_ACC["General Ledger TT200 Context<br/>(AccountingService / Shop_AccountingDb)"]
    end
    subgraph SUPPORT["Supporting & Platform Contexts"]
        BC_IAM["Identity & Tenant Governance Context<br/>(IdentityService / Shop_IdentityDb)"]
        BC_CFG["Configuration & Feature Flag Context<br/>(SettingsService / Shop_SettingsDb)"]
        BC_PLT["SaaS Platform & Workflow Context<br/>(PlatformService / Shop_PlatformDb)"]
        BC_QA["Enterprise QA Governance Context<br/>(ERP.QA / Shop_QaDb)"]
    end

    BC_IAM -->|"Upstream Auth/Tenant (OHS/JWT)"| CORE
    BC_IAM -->|"Upstream Auth/Tenant"| BC_CFG & BC_PLT
    BC_CAT -->|"Conformist / Snapshot Replica"| BC_INV
    BC_ORD -->|"Sync Saga Orchestration"| BC_INV
    BC_INV -->|"Sync PO Receipt Sync"| BC_PUR
    BC_ORD -->|"Event Bridge (OrderPaid/Returned)"| BC_CRM & BC_ACC & BC_PLT
    BC_QA -. "Read-Only Audit & Probes" .-> CORE & BC_IAM
```

## 9. Data Access Architecture
- Chuỗi gọi chuẩn 4 lớp: `Controller` → `AppService` (validate + orchestration + ánh xạ `SqlException 50001..50099`) → `Repository` (Dapper `CommandType.StoredProcedure` + `DynamicParameters` + `AsTableValuedParameter`) → `*DbContext.CreateConnection()` (Factory tạo `new SqlConnection(_connectionString)`).
- Sử dụng `QueryMultipleAsync` để đọc đồng thời Header + Lines + Histories trong 1 roundtrip SQL.

## 10. Persistence Architecture
- Không sử dụng ORM Change Tracker hay Unit of Work ở tầng C#; toàn bộ nguyên tử đa bảng (Multi-Table Atomicity) nằm trong `BEGIN TRAN ... COMMIT TRAN` kèm `SET NOCOUNT ON; SET XACT_ABORT ON;` bên trong Stored Procedure.

## 11. Transaction Boundary
- **Local Transaction:** Đảm bảo ACID hoàn toàn bên trong từng Stored Procedure (VD: `inv.usp_ReceiptPo_Create`, `ord.usp_Order_Create`, `acc.usp_Journal_Post`).
- **Distributed Transaction:** KHÔNG dùng 2PC/DTC; sử dụng Synchronous HTTP Saga (Order ↔ Inventory, Inventory → Purchase) và Asynchronous HTTP Event Bridge qua Outbox/Inbox (Order → CRM, Accounting, Platform). Xem phân tích rủi ro tại [DISTRIBUTED_TRANSACTIONS.md](../integration/DISTRIBUTED_TRANSACTIONS.md).

## 12. Service Dependency & 13. Data Integration
```mermaid
flowchart LR
    ORD["OrderService (:5103)"]
    INV["InventoryService (:5165)"]
    PUR["PurchaseService (:5104)"]
    CRM["CrmService (:5105)"]
    ACC["AccountingService (:5108)"]
    PLT["PlatformService (:5107)"]
    CAT["ProductService (:5102)"]
    IAM["IdentityService (:5101)"]
    RMQ["RabbitMQ (Optional HTTP)"]
    MEILI["Meilisearch (Optional)"]

    ORD -- "Sync HTTP Saga: /reserve, /release, /issue, /restock, /avg-cost" --> INV
    INV -- "Sync HTTP: POST /api/purchaseorders/record-receipt" --> PUR
    ORD -- "OutboxRelay HTTP Bridge: OrderPaid / OrderReturned" --> CRM
    ORD -- "OutboxRelay HTTP Bridge: OrderPaid / OrderReturned" --> ACC
    ORD -- "OutboxRelay HTTP Bridge: /api/notifications/events" --> PLT
    ORD -. "Optional Publish" .-> RMQ
    IAM -. "IdentityOutboxWorker: UserSessionRevoked / RolePermissionsChanged" .-> RMQ
    CAT -. "API Snapshot Sync: /catalog-snapshot" .-> INV
    CAT -. "Optional Batch Sync" .-> MEILI
    IAM -. "JWT Claims (org_id, perm, wh_scope, sid)" .-> ORD & INV & PUR & CRM & ACC & PLT & CAT
```

## 14. Message Broker
- `docker-compose.yml` khai báo `rabbitmq:3-management-alpine` (`:5672/:15672`).
- Tuy nhiên `RabbitMqEventPublisher.cs` gửi qua **Management HTTP API**, mặc định `RabbitMq:Enabled = false` và **KHÔNG có AMQP consumer nào** trong mã nguồn C#.

## 15. Distributed Cache
- `docker-compose.yml` khai báo `redis:7-alpine` (`:6379`).
- **Phát hiện thực tế (`VERIFIED_SOURCE`):** ZERO microservice cài gói `StackExchangeRedis` hoặc đăng ký `IDistributedCache` trong `Program.cs`. `HybridCacheService` luôn chạy fallback 100% về `IMemoryCache` nội bộ tiến trình!

## 16. Read Model và CQRS
- Hệ thống áp dụng **Local Snapshot Read Models** nhẹ: `Shop_InventoryDb.inv.CatalogVariantSnapshots` (74,294 dòng), `inv.ProductUnitConversionSnapshots`, `inv.Organizations`, cùng 5 SQL Views (`iam.vwUserMenus`, `iam.vwUserPermissions`, `iam.vwUserPermissionsScoped`, `inv.vwInventorySnapshot`, `inv.vwOpenReservations`). Chưa triển khai CQRS tách riêng Write DB / Read DB.

## 17. Reporting Database
- **Not Applicable (AS-IS):** Chưa có Data Warehouse / Reporting Database riêng. Các báo cáo Doanh thu/COGS (`ord.usp_Report_SalesAndCogs`), Định giá kho (`inv.usp_Report_InventoryValuation`) và Bảng cân đối phát sinh (`acc.usp_Report_TrialBalance`) truy vấn trực tiếp trên OLTP databases.

## 18. Search Index
- `Meilisearch v1.11` được khai báo trong `docker-compose.yml` và `ProductService/Services/MeilisearchSyncService.cs`, nhưng mặc định `Meilisearch:Enabled = false` (DRY_RUN). Thực tế tìm kiếm sản phẩm đang chạy trực tiếp bằng T-SQL `STRING_SPLIT` + `LIKE N'%...%'` trên `Shop_CatalogDb.cat.Products` (43,235 dòng).

## 19. File và Object Storage
- **PlatformService:** Lưu tệp vật lý cục bộ tại `PlatformService/Storage/Uploads/<OrgId>/` (tối đa 10 MB, 11 phần mở rộng an toàn, SHA-256 hash) kết hợp metadata tại `Shop_PlatformDb.fil.StoredFiles`.
- **ERP.QA:** Lưu bằng chứng kiểm thử (TRX/JSON/Screenshot/Playwright Trace) tại `QA/artifacts/evidence/` với kiểm tra chống path-traversal và xác minh toàn vẹn SHA-256.

## 20. Multi-Tenancy
- Mô hình **Shared Database / Shared Schema** với cột phân tách `OrganizationId` (`UNIQUEIDENTIFIER`) và nhóm liên chuỗi `EcosystemId`. Chi tiết lỗ hổng Fail-Open RLS tại [MULTI_TENANCY.md](./MULTI_TENANCY.md).

## 21. Phân tách Môi trường
- Local Development (protected shared SQL Server 2019+, `Integrated Security=True`) vs Container Stack (`docker-compose.yml` SQL Server 2022, `sa`) vs Isolated QA Stack (`docker-compose.qa.yml` SQL Server 2022 `:1434` hoặc `JsonFile`). Chưa phát hiện cấu hình Staging/Production riêng (CI/CD chỉ có job build/test, không có CD pipeline).

## 22. Khả năng Mở rộng (Scalability)
- Thiết kế stateless ở API layer (trừ `IMemoryCache` và local disk uploads) cho phép scale ngang sau `ApiGateway` Round-Robin LB, nhưng bị **nghẽn cổ chai nghiêm trọng** nếu scale > 1 instance do thiếu Redis chung, tệp upload nằm trên local disk và giới hạn 10 GB / 1 GB RAM của SQL Server Express.

## 23. Điểm mạnh, Điểm yếu và Giới hạn Hiện tại
- **Điểm mạnh:** Database-per-Service kỷ luật; 100% Stored Procedures + TVP chống SQL Injection; CI tự động kiểm tra Zero Inline T-SQL; 100% bảng có PK; 0 lỗi cân đối GL kép & 0 lỗi số dư tồn kho tại runtime; khóa bi quan `UPDLOCK, HOLDLOCK` + lạc quan `ROWVERSION`; Immutable Audit Triggers.
- **Điểm yếu & Giới hạn:** RLS Fail-Open + 0 lệnh `sp_set_session_context`; Redis chưa nối DI làm gãy thu hồi phiên xuyên service; Outbox ghi ngoài transaction & OutboxRelayWorker nuốt lỗi HTTP; 19 bản ghi Outbox Inventory mồ côi; Recovery Model `SIMPLE` + 0 giải pháp Backup/PITR; thiếu tài khoản DB Least Privilege.
