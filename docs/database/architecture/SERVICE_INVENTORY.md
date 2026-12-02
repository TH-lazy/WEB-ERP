# Service Inventory & Data Components — ERP ELITE

> **Tổng số Microservices/Platform Services:** 11 (10 có CSDL + 1 Stateless) | **Thành phần bổ trợ:** 4

## 1. Danh mục Microservices (Service Inventory)

| Service | Project Path | Technology | Database | Provider | DbContext | Ownership | Status | Evidence |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| SVC-IDENTITY (IdentityService) | API/IDENTITY_SERVICE/IdentityService/IdentityService/IdentityService.csproj | .NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4 | Shop_IdentityDb | SQL Server / Dapper 2.1.66 | IdentityDbContext (Dapper SqlConnection Factory) | Owner (Source of Truth) | Active | Port :5101 \| SPs called: 42 \| VERIFIED_RUNTIME |
| SVC-SETTINGS (SettingsService) | API/SETTINGS_SERVICE/SettingsService/SettingsService.csproj | .NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4 | Shop_SettingsDb | SQL Server / Dapper 2.1.66 | SettingsDbContext (Dapper SqlConnection Factory) | Owner (Source of Truth) | Active | Port :5106 \| SPs called: 6 \| VERIFIED_RUNTIME |
| SVC-PRODUCT (ProductService) | API/PRODUCT_SERVICE/ProductService/ProductService.csproj | .NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4 | Shop_CatalogDb | SQL Server / Dapper 2.1.66 | CatalogDbContext (Dapper SqlConnection Factory) | Owner (Source of Truth) | Active | Port :5102 \| SPs called: 24 \| VERIFIED_RUNTIME |
| SVC-INVENTORY (InventoryService) | API/INVENTORY_SERVICE/InventoryService/InventoryService.csproj | .NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4 | Shop_InventoryDb | SQL Server / Dapper 2.1.66 | InventoryDbContext (Dapper SqlConnection Factory) | Owner (Source of Truth for Stock); Replica Consumer for CatalogVariantSnapshots & inv.Organizations | Active | Port :5165 \| SPs called: 26 \| VERIFIED_RUNTIME |
| SVC-ORDER (OrderService) | API/ORDER_SERVICE/OrderService/OrderService.csproj | .NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4 | Shop_OrderDb | SQL Server / Dapper 2.1.66 | OrderDbContext (Dapper SqlConnection Factory) | Owner (Source of Truth for Sales & Payments) | Active | Port :5103 \| SPs called: 23 \| VERIFIED_RUNTIME |
| SVC-PURCHASE (PurchaseService) | API/PURCHASE_SERVICE/PurchaseService/PurchaseService.csproj | .NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4 | Shop_PurchaseDb | SQL Server / Dapper 2.1.66 | PurchaseDbContext (Dapper SqlConnection Factory) | Owner (Source of Truth for Suppliers, PO & AP) | Active | Port :5104 \| SPs called: 13 \| VERIFIED_RUNTIME |
| SVC-CRM (CrmService) | API/CRM_SERVICE/CrmService/CrmService.csproj | .NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4 | Shop_CrmDb | SQL Server / Dapper 2.1.66 | CrmDbContext (Dapper SqlConnection Factory) | Owner (Source of Truth for Customers, Loyalty & AR) | Active | Port :5105 \| SPs called: 14 \| VERIFIED_RUNTIME |
| SVC-PLATFORM (PlatformService) | API/PLATFORM_SERVICE/PlatformService/PlatformService.csproj | .NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4 | Shop_PlatformDb | SQL Server / Dapper 2.1.66 | PlatformDbContext (Dapper SqlConnection Factory) | Owner (Source of Truth for Platform Utilities) | Active | Port :5107 \| SPs called: 14 \| VERIFIED_RUNTIME |
| SVC-ACCOUNTING (AccountingService) | API/ACCOUNTING_SERVICE/AccountingService/AccountingService.csproj | .NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4 | Shop_AccountingDb | SQL Server / Dapper 2.1.66 | AccountingDbContext (Dapper SqlConnection Factory) | Owner (Source of Truth for General Ledger) | Active | Port :5108 \| SPs called: 7 \| VERIFIED_RUNTIME |
| SVC-QA-PLATFORM (ERP.QA (Api + Worker)) | QA/src/ERP.QA.Api/ERP.QA.Api.csproj; QA/src/ERP.QA.Worker/ERP.QA.Worker.csproj | .NET 8 / ASP.NET Core / Dapper / JsonFileQaRepository (default) & SqlQaStoredProcedureClient (Shop_QaDb) | Shop_QaDb | SQL Server / Dapper 2.1.66 | SqlQaStoredProcedureClient / JsonFileQaRepository | Owner (Isolated QA Platform) | Active (Local defaults to JsonFile; SQL Server 2022 in docker-compose.qa.yml) | Port :5200 \| SPs called: 2 \| VERIFIED_MIGRATION |
| SVC-GATEWAY (ApiGateway) | API/API_GATEWAY/ApiGateway/ApiGateway.csproj | .NET 8 / Custom Reverse Proxy + Round-Robin LB + SlidingWindowRateLimiter | NONE (Stateless) | Not Applicable | Not Applicable (Stateless Gateway) | No Database (Stateless) | Active | Port :5100 \| SPs called: 0 \| VERIFIED_SOURCE |


## 2. Thành phần Chia sẻ, Frontend, ETL & Kiểm thử Liên quan Dữ liệu

| ID | Component | Type | Path | Mối liên hệ với Dữ liệu | Verification |
| --- | --- | --- | --- | --- | --- |
| COMP-BUILDINGBLOCKS | ERP.BuildingBlocks | Shared Kernel / Infrastructure Library | API/INFRASTRUCTURE/ERP.BuildingBlocks/ERP.BuildingBlocks.csproj | Cung cấp TenantContextMiddleware, PermissionAuthorizationHandler, InternalServiceTokenHelper, HybridCacheService, RabbitMqEventPublisher, MessagingContracts (OutboxMessage/InboxMessage), FormulaPricingEngine, MasterDataValidator, CorrelationIdMiddleware, GlobalExceptionMiddleware. | VERIFIED_SOURCE |
| COMP-WEB | WEB (Frontend SPA) | React 19 / Vite 8 / Multi-Store Frontend | WEB/package.json | Giao tiếp duy nhất qua ApiGateway (:5100); lưu JWT & Store Context phía trình duyệt; không truy cập trực tiếp database. | VERIFIED_SOURCE |
| COMP-SCRAPER | scripts/scraper (Catalog ETL Pipeline) | Python ETL / Seed Generator | scripts/scraper/run_pipeline.py | Thu thập dữ liệu danh mục sản phẩm công khai (8 ngành hàng) và sinh file SQL seed (02_Scraped_Catalog_Seed.sql) nạp trực tiếp vào Shop_CatalogDb & Shop_InventoryDb qua bulk_import_sql.py. | VERIFIED_SOURCE |
| COMP-UNITTESTS | ERP.UnitTests & ERP.QaAuditTests & ERP.QA.PlatformTests | Automated Test Suites (xUnit) | API/TESTS/ERP.UnitTests/ERP.UnitTests.csproj; QA/automation/dotnet/ERP.QaAuditTests/ERP.QaAuditTests.csproj | Kiểm thử đơn vị quy tắc nghiệp vụ (OrderDomainRules, FormulaPricingEngine, PermissionEvaluator, TenantAuthPolicy, FinancialOracle) và kiểm toán SQL read-only. | VERIFIED_SOURCE |


## 3. Hệ thống Lưu trữ Ngoài Relational Database

| Store ID | Hệ thống | Loại | Cấu hình | Owner Services | Hiện trạng Sử dụng Thực tế (AS-IS) | Verification |
| --- | --- | --- | --- | --- | --- | --- |
| STORE-REDIS | Redis 7 (redis:7-alpine) | Distributed Cache | docker-compose.yml:L20-L24 (port 6379) | Intended: IdentityService, ProductService, SettingsService | NOT WIRED IN C# DI! HybridCacheService (ERP.BuildingBlocks/Caching/HybridCacheService.cs) accepts optional IDistributedCache, but ZERO services install StackExchangeRedis or register IDistributedCache. Runtime falls back 100% to local IMemoryCache. | VERIFIED_SOURCE |
| STORE-RABBITMQ | RabbitMQ 3 (rabbitmq:3-management-alpine) | Message Broker | docker-compose.yml:L26-L31 (ports 5672, 15672) | Producers: IdentityService, OrderService | RabbitMqEventPublisher (ERP.BuildingBlocks/Messaging/RabbitMqEventPublisher.cs) uses Management HTTP API (POST /api/exchanges/%2F/{exchange}/publish) with RabbitMq:Enabled defaulting to false (local log only). ZERO AMQP consumers exist in C#; actual cross-service delivery relies on HTTP Event Bridge inside OrderService.OutboxRelayWorker. | VERIFIED_SOURCE |
| STORE-MEILISEARCH | Meilisearch v1.11 (getmeili/meilisearch:v1.11) | Search Engine / Read Index | docker-compose.yml:L33-L39 (port 7700) | ProductService | ProductService/Services/MeilisearchSyncService.cs pushes product snapshots to /indexes/products/documents?primaryKey=productId. Defaults to Meilisearch:Enabled=false (DRY_RUN mode). | VERIFIED_SOURCE |
| STORE-FILES-PLATFORM | Local File System Storage (PlatformService/Storage/Uploads) | File / Object Storage | API/PLATFORM_SERVICE/PlatformService/Services/PlatformAppService.cs:L24 | PlatformService | Stores uploaded files (max 10MB, allowlisted extensions) partitioned by OrganizationId folder with SHA-256 hash recorded in Shop_PlatformDb.fil.StoredFiles. | VERIFIED_SOURCE |
| STORE-QA-JSON-EVIDENCE | QA JSON State Store & Local Evidence Store (QA/artifacts/evidence) | File-based Document Store & Artifact Store | QA/src/ERP.QA.Api/appsettings.json (QaStorage.Provider=JsonFile); QA/src/ERP.QA.Infrastructure/QaInfrastructure.cs | ERP.QA (Api + Worker) | Default local storage backend for ERP.QA (atomic temp+rename JSON persistence with SemaphoreSlim) plus SHA-256 tamper-verified evidence files (TRX/JSON/screenshots/traces). | VERIFIED_SOURCE |


## 4. Phát hiện Đặc thù Kiến trúc (Discovery Findings)

| Trường hợp kiểm tra | Kết quả thực tế (AS-IS) | Bằng chứng |
|---|---|---|
| Service không có database | **CÓ (1):** `ApiGateway` (Stateless reverse proxy, giữ bộ đếm Round-Robin và Passive Health trong RAM) | `API/API_GATEWAY/ApiGateway/Program.cs` |
| Service sử dụng nhiều database | **KHÔNG (0):** Mỗi service kết nối duy nhất 1 database qua `DefaultConnection` (riêng `ERP.QA` chạy chuyển đổi giữa `JsonFile` và `Shop_QaDb` + chạy probe read-only trên các ERP DB) | Tất cả 10 file `appsettings.json` |
| Nhiều service dùng chung database | **KHÔNG (0):** 100% 1-to-1 Database-per-Service | `docker-compose.yml` & `*DbContext.cs` |
| Nhiều DbContext trong một service | **KHÔNG (0):** Mỗi ERP service có đúng 1 `*DbContext` connection factory | `API/**/*DbContext.cs` |
| Database dùng chung giữa các module | **KHÔNG (0):** Riêng `Shop_PlatformDb` gom 4 sub-module hạ tầng (`fil`, `ntf`, `sub`, `wf`) trong cùng 1 `PlatformService` | `SQL/Table/06_V6_PlatformDb_Level4.sql` |
| Database không còn được sử dụng | **KHÔNG (0):** Cả 9 ERP DB đều đang ONLINE và được service gọi trực tiếp; `Shop_QaDb` mới chỉ ở dạng DDL/Docker (`JsonFile` mặc định ở local) | `sys.databases` + `QA/src/ERP.QA.Api/appsettings.json` |
| Entity/SP chưa được mapping hoặc không gọi | **CÓ:** 10 SP legacy (5 ở `Shop_IdentityDb`, 5 ở `Shop_InventoryDb`) + 14 SP SSMS diagram không được C# gọi; `SqlQaStoredProcedureClient` chỉ gọi 2/7 SP của `Shop_QaDb` | `source_metadata.json` vs `runtime_metadata.json` |
| Mapping không có migration tương ứng | **CÓ (DRIFT):** 2 bảng `dbo.sysdiagrams` tồn tại trong runtime DB nhưng không có DDL; `13_V6` đã có trên runtime nhưng thiếu trong `.deploy-state.json` | [SCHEMA_DRIFT.md](../assessment/SCHEMA_DRIFT.md) |
| Tham chiếu dữ liệu xuyên service | **CÓ (19 quan hệ logic):** `OrganizationId`, `VariantRef`, `ProductRef`, `CustomerRef`, `PoNo`, `OrderNo`... | [CROSS_SERVICE_REFERENCES.md](../integration/CROSS_SERVICE_REFERENCES.md) |
| Service truy cập trực tiếp DB của service khác | **RUNTIME: KHÔNG (0). MIGRATION: CÓ (1):** `12_V6_Strict_Tenant_Industry_Isolation.sql:L54,L72` JOIN trực tiếp `Shop_InventoryDb` với `Shop_CatalogDb.cat.Products` | `SQL/Table/12_V6_Strict_Tenant_Industry_Isolation.sql` |
