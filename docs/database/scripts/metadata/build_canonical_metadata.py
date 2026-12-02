"""
ERP ELITE — Canonical Database Metadata Builder (Single Source of Truth).
Combines:
  1) Live read-only SQL Server 2019 runtime catalog metadata (9 ERP DBs -> VERIFIED_RUNTIME)
  2) QA Platform SQL DDL migration & SP files (Shop_QaDb -> VERIFIED_MIGRATION)
  3) Static C# & SQL source analysis (12 backend projects + 51 SQL scripts -> VERIFIED_SOURCE)

Outputs:
  - scratch/canonical_metadata.json (Single Source of Truth for Markdown + Word + Diagrams)
  - docs/database/schemas/<service-slug>.schema.json
  - docs/database/exports/*.csv (7 CSV inventories)
  - docs/database/testing/test-catalog.yaml
"""
import csv
import json
import os
import re
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parents[4]
DOCS_DB = ROOT / "docs/database"
SCRATCH = Path(os.environ.get("ERP_DOCS_SCRATCH_DIR", str(ROOT / ".tmp" / "docs-scratch")))

DOC_VERSION = "1.0.0"
GENERATED_UTC = datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")
GENERATED_DATE = datetime.now().strftime("%Y-%m-%d")

# ---------------------------------------------------------------------------
# 1. Service & Database Catalog Definitions (100% Verified from workspace)
# ---------------------------------------------------------------------------
SERVICES_META = [
    {
        "serviceId": "SVC-IDENTITY",
        "slug": "identity-service",
        "name": "IdentityService",
        "projectPath": "API/IDENTITY_SERVICE/IdentityService/IdentityService/IdentityService.csproj",
        "technology": ".NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4",
        "port": 5101,
        "databaseName": "Shop_IdentityDb",
        "dbId": "DB-IDENTITY",
        "dbContext": "IdentityDbContext (Dapper SqlConnection Factory)",
        "dbContextPath": "API/IDENTITY_SERVICE/IdentityService/IdentityService/Data/IdentityDbContext.cs",
        "boundedContext": "Identity, Authentication, Multi-Org Tenancy, RBAC/ABAC Authorization & Security Audit",
        "responsibility": "Quản lý định danh người dùng (STAFF/CUSTOMER), tổ chức/cửa hàng (Organizations), hệ sinh thái chuỗi (Ecosystems), xác thực JWT/Refresh Token/TOTP MFA, phân quyền RBAC/DataScope/Warehouse/Branch Scope, Outbox sự kiện bảo mật và nhật ký kiểm toán bất biến.",
        "ownership": "Owner (Source of Truth)",
        "dataClassification": "Restricted / Confidential (Security & PII)",
        "criticality": "Tier-0 (Critical)",
        "workers": ["IdentityOutboxWorker (5s poll -> RabbitMQ + HybridCache)"],
        "cache": "HybridCacheService (IMemoryCache ONLY — Redis IDistributedCache NOT registered in Program.cs)",
        "messaging": "Producer: msg.OutboxMessages (RolePermissionsChanged, UserSessionRevoked) via RabbitMqEventPublisher (Management HTTP API, default disabled)",
        "sqlPrimaryFiles": [
            "SQL/Table/IdentityDb_01_Tables.sql",
            "SQL/Table/01_MultiOrg_Tenant_Upgrade.sql",
            "SQL/Table/02_Iam_Authorization_Upgrade.sql",
            "SQL/Table/03_MultiStore_SingleIndustry_Ecosystem.sql",
            "SQL/Table/08_V6_Iam_Security_Hardening.sql",
            "SQL/Func/02_Auth.sql",
            "SQL/Func/02_Iam_Admin.sql",
        ],
        "sourceStatus": "Active",
        "verificationStatus": "VERIFIED_RUNTIME",
    },
    {
        "serviceId": "SVC-SETTINGS",
        "slug": "settings-service",
        "name": "SettingsService",
        "projectPath": "API/SETTINGS_SERVICE/SettingsService/SettingsService.csproj",
        "technology": ".NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4",
        "port": 5106,
        "databaseName": "Shop_SettingsDb",
        "dbId": "DB-SETTINGS",
        "dbContext": "SettingsDbContext (Dapper SqlConnection Factory)",
        "dbContextPath": "API/SETTINGS_SERVICE/SettingsService/Data/SettingsDbContext.cs",
        "boundedContext": "Hierarchical Configuration & Feature Flags",
        "responsibility": "Quản lý định nghĩa cấu hình phân tầng (User > Branch > Tenant > System > Default), Feature Flags theo doanh nghiệp (TenantFeatures), phiên bản cấu hình và lịch sử thay đổi cấu hình.",
        "ownership": "Owner (Source of Truth)",
        "dataClassification": "Internal / Configuration",
        "criticality": "Tier-1 (High)",
        "workers": [],
        "cache": "HybridCacheService (IMemoryCache ONLY — keys cfg:definitions [15m], cfg:eff:{org}:{br}:{uid} [3m], cfg:features:{org} [3m])",
        "messaging": "None (Synchronous HTTP API only)",
        "sqlPrimaryFiles": [
            "SQL/Table/SettingsDb_01_Tables.sql",
            "SQL/Func/08_Settings.sql",
        ],
        "sourceStatus": "Active",
        "verificationStatus": "VERIFIED_RUNTIME",
    },
    {
        "serviceId": "SVC-PRODUCT",
        "slug": "product-service",
        "name": "ProductService",
        "projectPath": "API/PRODUCT_SERVICE/ProductService/ProductService.csproj",
        "technology": ".NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4",
        "port": 5102,
        "databaseName": "Shop_CatalogDb",
        "dbId": "DB-CATALOG",
        "dbContext": "CatalogDbContext (Dapper SqlConnection Factory)",
        "dbContextPath": "API/PRODUCT_SERVICE/ProductService/Data/CatalogDbContext.cs",
        "boundedContext": "Product Master Catalog, Variants, Multi-Unit Conversion & Formula Pricing",
        "responsibility": "Quản lý danh mục sản phẩm đa ngành (8 ngành hàng), biến thể (SKU/Barcode), thuộc tính động, hình ảnh, thương hiệu, đơn vị tính và đồ thị quy đổi đa cấp (BFS), bảng giá theo lịch (PriceSchedules) và công thức tính giá động (PricingFormulas - VD giá vàng/trọng lượng).",
        "ownership": "Owner (Source of Truth)",
        "dataClassification": "Internal / Public Catalog",
        "criticality": "Tier-1 (High)",
        "workers": [],
        "cache": "HybridCacheService registered (IMemoryCache ONLY); MeilisearchSyncService (optional dry-run by default)",
        "messaging": "None (No Outbox/Inbox table in Shop_CatalogDb; sync to InventoryService via manual/API Snapshot Upsert or SQL seed)",
        "sqlPrimaryFiles": [
            "SQL/Table/CatalogDb_01_Tables.sql",
            "SQL/Table/05_V5_Events_Cogs_SupplierAp_Rls.sql",
            "SQL/Table/09_V6_Catalog_Industry_Cleanup.sql",
            "SQL/Table/10_V6_Catalog_Category_Consolidation.sql",
            "SQL/Table/11_V6_Category_And_Formula_Pricing.sql",
            "SQL/Table/12_V6_Strict_Tenant_Industry_Isolation.sql",
            "SQL/Table/13_V6_MasterData_Business_Enrichment.sql",
            "SQL/Func/03_Master.sql",
        ],
        "sourceStatus": "Active",
        "verificationStatus": "VERIFIED_RUNTIME",
    },
    {
        "serviceId": "SVC-INVENTORY",
        "slug": "inventory-service",
        "name": "InventoryService",
        "projectPath": "API/INVENTORY_SERVICE/InventoryService/InventoryService.csproj",
        "technology": ".NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4",
        "port": 5165,
        "databaseName": "Shop_InventoryDb",
        "dbId": "DB-INVENTORY",
        "dbContext": "InventoryDbContext (Dapper SqlConnection Factory)",
        "dbContextPath": "API/INVENTORY_SERVICE/InventoryService/Data/InventoryDbContext.cs",
        "boundedContext": "Warehouse Inventory, Stock Ledger, Reservation, MWAC Valuation, Serial/IMEI & FEFO Lots",
        "responsibility": "Quản lý kho hàng, vị trí lưu trữ, số dư tồn kho (OnHand/Reserved/Available/AvgCost MWAC), chứng từ nhập/xuất/điều chuyển/kiểm kê/điều chỉnh, giữ chỗ tồn kho (Reserve/Release/Issue), theo dõi Serial/IMEI và Lô/Hạn sử dụng (FEFO).",
        "ownership": "Owner (Source of Truth for Stock); Replica Consumer for CatalogVariantSnapshots & inv.Organizations",
        "dataClassification": "Internal / Financial-Operational",
        "criticality": "Tier-0 (Critical)",
        "workers": [],
        "cache": "None",
        "messaging": "Has msg.OutboxMessages (19 Pending rows at runtime!) & msg.InboxMessages (15 rows), but NO Outbox Relay BackgroundWorker registered in InventoryService!",
        "sqlPrimaryFiles": [
            "SQL/Table/InventoryDb_01_Tables.sql",
            "SQL/Table/04_V4_Workflows_Serial_Fefo_Reports.sql",
            "SQL/Table/05_V5_Events_Cogs_SupplierAp_Rls.sql",
            "SQL/Table/12_V6_Strict_Tenant_Industry_Isolation.sql",
            "SQL/Table/13_V6_MasterData_Business_Enrichment.sql",
            "SQL/Func/05_Inventory_Api_Queries.sql",
            "SQL/Func/06_InventoryReceipt_Procedures.sql",
        ],
        "sourceStatus": "Active",
        "verificationStatus": "VERIFIED_RUNTIME",
    },
    {
        "serviceId": "SVC-ORDER",
        "slug": "order-service",
        "name": "OrderService",
        "projectPath": "API/ORDER_SERVICE/OrderService/OrderService.csproj",
        "technology": ".NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4",
        "port": 5103,
        "databaseName": "Shop_OrderDb",
        "dbId": "DB-ORDER",
        "dbContext": "OrderDbContext (Dapper SqlConnection Factory)",
        "dbContextPath": "API/ORDER_SERVICE/OrderService/Data/OrderDbContext.cs",
        "boundedContext": "Order-to-Cash (O2C), Sales Orders, Payments, Refunds, Shipments, Returns & Invoices",
        "responsibility": "Quản lý toàn bộ vòng đời đơn bán hàng (POS/Web/B2B), phân bổ chiết khấu (Proration), giữ chỗ/xuất kho/hoàn kho Saga qua InventoryService, thu tiền/Webhook IPN (HMAC-SHA256)/hoàn tiền, hóa đơn bán hàng, trả hàng và phát sự kiện OrderPaid/OrderReturned qua Outbox.",
        "ownership": "Owner (Source of Truth for Sales & Payments)",
        "dataClassification": "Confidential / Financial & PII",
        "criticality": "Tier-0 (Critical)",
        "workers": [
            "OrderExpirationWorker (60s poll -> auto-cancel expired RESERVED orders & release stock)",
            "OutboxRelayWorker (15s poll -> RabbitMQ + HTTP Event Bridge to CrmService, AccountingService, PlatformService)",
        ],
        "cache": "None",
        "messaging": "Producer: msg.OutboxMessages (OrderPaid, OrderReturned) + HTTP Event Bridge; msg.InboxMessages table present (0 rows)",
        "sqlPrimaryFiles": [
            "SQL/Table/OrderDb_01_Tables.sql",
            "SQL/Table/04_V4_Workflows_Serial_Fefo_Reports.sql",
            "SQL/Table/05_V5_Events_Cogs_SupplierAp_Rls.sql",
            "SQL/Func/07_Sales.sql",
        ],
        "sourceStatus": "Active",
        "verificationStatus": "VERIFIED_RUNTIME",
    },
    {
        "serviceId": "SVC-PURCHASE",
        "slug": "purchase-service",
        "name": "PurchaseService",
        "projectPath": "API/PURCHASE_SERVICE/PurchaseService/PurchaseService.csproj",
        "technology": ".NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4",
        "port": 5104,
        "databaseName": "Shop_PurchaseDb",
        "dbId": "DB-PURCHASE",
        "dbContext": "PurchaseDbContext (Dapper SqlConnection Factory)",
        "dbContextPath": "API/PURCHASE_SERVICE/PurchaseService/Data/PurchaseDbContext.cs",
        "boundedContext": "Procure-to-Pay (P2P), Suppliers, Purchase Orders & Accounts Payable (AP)",
        "responsibility": "Quản lý danh mục & hồ sơ nhà cung cấp (Suppliers, SLA, thông tin ngân hàng), đơn mua hàng (PO/PO Lines), kiểm soát chống nhập quá số lượng (Over-Receiving) và quản lý công nợ phải trả NCC (SupplierDebts, SupplierDebtPayments).",
        "ownership": "Owner (Source of Truth for Suppliers, PO & AP)",
        "dataClassification": "Confidential / Financial & Partner Data",
        "criticality": "Tier-1 (High)",
        "workers": [],
        "cache": "None",
        "messaging": "None (Receives synchronous HTTP POST /api/purchaseorders/record-receipt from InventoryService)",
        "sqlPrimaryFiles": [
            "SQL/Table/Purchase_Crm_01_Tables.sql",
            "SQL/Table/05_V5_Events_Cogs_SupplierAp_Rls.sql",
            "SQL/Table/12_V6_Strict_Tenant_Industry_Isolation.sql",
            "SQL/Table/13_V6_MasterData_Business_Enrichment.sql",
            "SQL/Func/06_Purchase.sql",
        ],
        "sourceStatus": "Active",
        "verificationStatus": "VERIFIED_RUNTIME",
    },
    {
        "serviceId": "SVC-CRM",
        "slug": "crm-service",
        "name": "CrmService",
        "projectPath": "API/CRM_SERVICE/CrmService/CrmService.csproj",
        "technology": ".NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4",
        "port": 5105,
        "databaseName": "Shop_CrmDb",
        "dbId": "DB-CRM",
        "dbContext": "CrmDbContext (Dapper SqlConnection Factory)",
        "dbContextPath": "API/CRM_SERVICE/CrmService/Data/CrmDbContext.cs",
        "boundedContext": "Customer Master, Loyalty Wallets (Single-Store & Cross-Store Ecosystem) & Accounts Receivable (AR)",
        "responsibility": "Quản lý hồ sơ khách hàng (B2C/B2B, MST, hạn mức công nợ), nhóm khách hàng, ví điểm thưởng cửa hàng & ví điểm liên chuỗi (EcosystemLoyaltyWallets/Ledger), công nợ phải thu khách hàng (AR) và tiêu thụ idempotent sự kiện OrderPaid/OrderReturned qua msg.InboxMessages.",
        "ownership": "Owner (Source of Truth for Customers, Loyalty & AR)",
        "dataClassification": "Confidential / PII & Financial",
        "criticality": "Tier-1 (High)",
        "workers": [],
        "cache": "None",
        "messaging": "Consumer: HTTP Event Bridge (/api/events/order-paid, /api/events/order-returned) with msg.InboxMessages deduplication",
        "sqlPrimaryFiles": [
            "SQL/Table/Purchase_Crm_01_Tables.sql",
            "SQL/Table/03_MultiStore_SingleIndustry_Ecosystem.sql",
            "SQL/Table/05_V5_Events_Cogs_SupplierAp_Rls.sql",
            "SQL/Table/12_V6_Strict_Tenant_Industry_Isolation.sql",
            "SQL/Table/13_V6_MasterData_Business_Enrichment.sql",
            "SQL/Func/04_CRM.sql",
        ],
        "sourceStatus": "Active",
        "verificationStatus": "VERIFIED_RUNTIME",
    },
    {
        "serviceId": "SVC-PLATFORM",
        "slug": "platform-service",
        "name": "PlatformService",
        "projectPath": "API/PLATFORM_SERVICE/PlatformService/PlatformService.csproj",
        "technology": ".NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4",
        "port": 5107,
        "databaseName": "Shop_PlatformDb",
        "dbId": "DB-PLATFORM",
        "dbContext": "PlatformDbContext (Dapper SqlConnection Factory)",
        "dbContextPath": "API/PLATFORM_SERVICE/PlatformService/Data/PlatformDbContext.cs",
        "boundedContext": "SaaS Subscriptions, Notification Center, Document/File Storage & Approval Workflows",
        "responsibility": "Quản lý gói thuê bao SaaS (sub.Plans, sub.TenantSubscriptions), trung tâm thông báo (ntf.Notifications), lưu trữ metadata tệp đính kèm + tệp vật lý cục bộ (fil.StoredFiles), quy trình phê duyệt đa cấp (wf.WorkflowDefinitions, ApprovalRequests, ApprovalActions) và Inbox chống trùng thông báo.",
        "ownership": "Owner (Source of Truth for Platform Utilities)",
        "dataClassification": "Internal / SaaS Operations",
        "criticality": "Tier-2 (Medium)",
        "workers": [],
        "cache": "IMemoryCache registered (no HybridCacheService)",
        "messaging": "Consumer: HTTP Event Bridge (/api/notifications/events) with msg.InboxMessages deduplication",
        "sqlPrimaryFiles": [
            "SQL/Table/06_V6_PlatformDb_Level4.sql",
        ],
        "sourceStatus": "Active",
        "verificationStatus": "VERIFIED_RUNTIME",
    },
    {
        "serviceId": "SVC-ACCOUNTING",
        "slug": "accounting-service",
        "name": "AccountingService",
        "projectPath": "API/ACCOUNTING_SERVICE/AccountingService/AccountingService.csproj",
        "technology": ".NET 8 / ASP.NET Core / Dapper 2.1.66 / Microsoft.Data.SqlClient 6.1.4",
        "port": 5108,
        "databaseName": "Shop_AccountingDb",
        "dbId": "DB-ACCOUNTING",
        "dbContext": "AccountingDbContext (Dapper SqlConnection Factory)",
        "dbContextPath": "API/ACCOUNTING_SERVICE/AccountingService/Data/AccountingDbContext.cs",
        "boundedContext": "General Ledger (GL), TT200 Double-Entry Bookkeeping, Trial Balance & Income Statement",
        "responsibility": "Quản lý hệ thống tài khoản kế toán chuẩn Thông tư 200 (acc.ChartOfAccounts), ghi nhận bút toán kép tự động & thủ công (acc.JournalEntries, acc.JournalLines), đảm bảo cân đối Nợ = Có, hạch toán tự động từ sự kiện OrderPaid/OrderReturned và lập bảng cân đối phát sinh / báo cáo kết quả kinh doanh.",
        "ownership": "Owner (Source of Truth for General Ledger)",
        "dataClassification": "Restricted / Financial Regulatory",
        "criticality": "Tier-0 (Critical)",
        "workers": [],
        "cache": "IMemoryCache registered (no HybridCacheService)",
        "messaging": "Consumer: HTTP Event Bridge (/api/accounting/events/order-paid, /api/accounting/events/order-returned) with msg.InboxMessages deduplication",
        "sqlPrimaryFiles": [
            "SQL/Table/07_V6_AccountingDb_Level4.sql",
        ],
        "sourceStatus": "Active",
        "verificationStatus": "VERIFIED_RUNTIME",
    },
    {
        "serviceId": "SVC-QA-PLATFORM",
        "slug": "qa-platform",
        "name": "ERP.QA (Api + Worker)",
        "projectPath": "QA/src/ERP.QA.Api/ERP.QA.Api.csproj; QA/src/ERP.QA.Worker/ERP.QA.Worker.csproj",
        "technology": ".NET 8 / ASP.NET Core / Dapper / JsonFileQaRepository (default) & SqlQaStoredProcedureClient (Shop_QaDb)",
        "port": 5200,
        "databaseName": "Shop_QaDb",
        "dbId": "DB-QA",
        "dbContext": "SqlQaStoredProcedureClient / JsonFileQaRepository",
        "dbContextPath": "QA/src/ERP.QA.Infrastructure/QaInfrastructure.cs",
        "boundedContext": "Enterprise QA Orchestration, Test Management, Execution Queue, Defect Tracking, Evidence & Quality Gates",
        "responsibility": "Nền tảng kiểm thử tự động độc lập (Zero Production Coupling): khám phá dịch vụ, quản lý TestCase/Version/Suite/Environment, hàng đợi ExecutionJob (UPDLOCK/READPAST), lưu kết quả kiểm thử, quản lý Defect chống trùng Fingerprint, kho bằng chứng SHA-256, đánh giá Quality Gate và Audit Log bất biến.",
        "ownership": "Owner (Isolated QA Platform)",
        "dataClassification": "Internal / QA Engineering",
        "criticality": "Tier-2 (Support/Governance)",
        "workers": ["ERP.QA.Worker (Job acquisition & autonomous execution)"],
        "cache": "None (In-memory SemaphoreSlim state for JsonFile mode)",
        "messaging": "SQL Polling Job Queue (qae.ExecutionJobs) / JsonFile polling; Zero coupling with ERP RabbitMQ",
        "sqlPrimaryFiles": [
            "QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql",
            "QA/sql/procedures/02_Shop_QaDb_StoredProcedures.sql",
        ],
        "sourceStatus": "Active (Local defaults to JsonFile; SQL Server 2022 in docker-compose.qa.yml)",
        "verificationStatus": "VERIFIED_MIGRATION",
    },
    {
        "serviceId": "SVC-GATEWAY",
        "slug": "api-gateway",
        "name": "ApiGateway",
        "projectPath": "API/API_GATEWAY/ApiGateway/ApiGateway.csproj",
        "technology": ".NET 8 / Custom Reverse Proxy + Round-Robin LB + SlidingWindowRateLimiter",
        "port": 5100,
        "databaseName": None,
        "dbId": None,
        "dbContext": "Not Applicable (Stateless Gateway)",
        "dbContextPath": None,
        "boundedContext": "Edge Routing, Rate Limiting, Security Headers & Internal Event Route Isolation",
        "responsibility": "Cổng vào duy nhất (port 5100) điều tuyến tới 9 cụm Microservices theo URL prefix, cân bằng tải Round-Robin kèm Passive Health Circuit (20s), giới hạn tốc độ theo IP (180 req/phút chung, 20 req/phút login), chèn OWASP headers, giới hạn body 15MB và chặn tuyệt đối truy cập bên ngoài vào /api/events & */events/* (HTTP 403).",
        "ownership": "No Database (Stateless)",
        "dataClassification": "Not Applicable",
        "criticality": "Tier-0 (Critical Edge)",
        "workers": [],
        "cache": "In-memory ConcurrentDictionary (roundRobinCounters, unhealthyNodes)",
        "messaging": "None",
        "sqlPrimaryFiles": [],
        "sourceStatus": "Active",
        "verificationStatus": "VERIFIED_SOURCE",
    },
]

NON_SERVICE_COMPONENTS = [
    {
        "id": "COMP-BUILDINGBLOCKS",
        "name": "ERP.BuildingBlocks",
        "type": "Shared Kernel / Infrastructure Library",
        "path": "API/INFRASTRUCTURE/ERP.BuildingBlocks/ERP.BuildingBlocks.csproj",
        "dataRelation": "Cung cấp TenantContextMiddleware, PermissionAuthorizationHandler, InternalServiceTokenHelper, HybridCacheService, RabbitMqEventPublisher, MessagingContracts (OutboxMessage/InboxMessage), FormulaPricingEngine, MasterDataValidator, CorrelationIdMiddleware, GlobalExceptionMiddleware.",
        "verificationStatus": "VERIFIED_SOURCE",
    },
    {
        "id": "COMP-WEB",
        "name": "WEB (Frontend SPA)",
        "type": "React 19 / Vite 8 / Multi-Store Frontend",
        "path": "WEB/package.json",
        "dataRelation": "Giao tiếp duy nhất qua ApiGateway (:5100); lưu JWT & Store Context phía trình duyệt; không truy cập trực tiếp database.",
        "verificationStatus": "VERIFIED_SOURCE",
    },
    {
        "id": "COMP-SCRAPER",
        "name": "scripts/scraper (Catalog ETL Pipeline)",
        "type": "Python ETL / Seed Generator",
        "path": "scripts/scraper/run_pipeline.py",
        "dataRelation": "Thu thập dữ liệu danh mục sản phẩm công khai (8 ngành hàng) và sinh file SQL seed (02_Scraped_Catalog_Seed.sql) nạp trực tiếp vào Shop_CatalogDb & Shop_InventoryDb qua bulk_import_sql.py.",
        "verificationStatus": "VERIFIED_SOURCE",
    },
    {
        "id": "COMP-UNITTESTS",
        "name": "ERP.UnitTests & ERP.QaAuditTests & ERP.QA.PlatformTests",
        "type": "Automated Test Suites (xUnit)",
        "path": "API/TESTS/ERP.UnitTests/ERP.UnitTests.csproj; QA/automation/dotnet/ERP.QaAuditTests/ERP.QaAuditTests.csproj",
        "dataRelation": "Kiểm thử đơn vị quy tắc nghiệp vụ (OrderDomainRules, FormulaPricingEngine, PermissionEvaluator, TenantAuthPolicy, FinancialOracle) và kiểm toán SQL read-only.",
        "verificationStatus": "VERIFIED_SOURCE",
    },
]

# ---------------------------------------------------------------------------
# 2. Parse Shop_QaDb DDL (01_Shop_QaDb_Schema_Tables.sql & 02_...sql) into exact same structure
# ---------------------------------------------------------------------------
def parse_qadb_ddl() -> dict:
    ddl_path = ROOT / "QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql"
    sp_path = ROOT / "QA/sql/procedures/02_Shop_QaDb_StoredProcedures.sql"
    ddl_text = ddl_path.read_text(encoding="utf-8")
    sp_text = sp_path.read_text(encoding="utf-8")

    schemas = [{"schemaName": s, "ownerName": "dbo"} for s in sorted(set(re.findall(r"CREATE SCHEMA ([a-zA-Z0-9_]+)", ddl_text)))]
    tables = []
    key_constraints = []
    foreign_keys = []
    default_constraints = []
    indexes = []
    triggers = []

    # Parse CREATE TABLE blocks
    tbl_pattern = re.compile(r"CREATE TABLE\s+([a-zA-Z0-9_]+)\.([a-zA-Z0-9_]+)\s*\((.*?)\n\s*\);", re.DOTALL | re.IGNORECASE)
    for m in tbl_pattern.finditer(ddl_text):
        sch, tname, body = m.group(1), m.group(2), m.group(3)
        cols = []
        ordinal = 0
        for raw_line in body.splitlines():
            line = re.sub(r"--.*$", "", raw_line).strip().rstrip(",")
            if not line:
                continue
            # Table-level constraint
            if line.upper().startswith("CONSTRAINT "):
                pk_m = re.match(r"CONSTRAINT\s+([A-Za-z0-9_]+)\s+PRIMARY KEY\s*\(([^)]+)\)", line, re.IGNORECASE)
                uq_m = re.match(r"CONSTRAINT\s+([A-Za-z0-9_]+)\s+UNIQUE\s*\(([^)]+)\)", line, re.IGNORECASE)
                if pk_m:
                    pk_cols = [c.strip() for c in pk_m.group(2).split(",")]
                    key_constraints.append({
                        "constraintName": pk_m.group(1),
                        "constraintType": "PRIMARY_KEY_CONSTRAINT",
                        "schemaName": sch,
                        "tableName": tname,
                        "indexType": "CLUSTERED",
                        "columns": [{"columnName": c, "keyOrdinal": i + 1, "isDescending": False} for i, c in enumerate(pk_cols)],
                    })
                    indexes.append({
                        "indexName": pk_m.group(1),
                        "schemaName": sch,
                        "tableName": tname,
                        "indexType": "CLUSTERED",
                        "isUnique": True,
                        "isPrimaryKey": True,
                        "isUniqueConstraint": False,
                        "hasFilter": False,
                        "filterDefinition": None,
                        "columns": [{"columnName": c, "keyOrdinal": i + 1, "isDescending": False, "isIncluded": False} for i, c in enumerate(pk_cols)],
                    })
                elif uq_m:
                    uq_cols = [c.strip() for c in uq_m.group(2).split(",")]
                    key_constraints.append({
                        "constraintName": uq_m.group(1),
                        "constraintType": "UNIQUE_CONSTRAINT",
                        "schemaName": sch,
                        "tableName": tname,
                        "indexType": "NONCLUSTERED",
                        "columns": [{"columnName": c, "keyOrdinal": i + 1, "isDescending": False} for i, c in enumerate(uq_cols)],
                    })
                    indexes.append({
                        "indexName": uq_m.group(1),
                        "schemaName": sch,
                        "tableName": tname,
                        "indexType": "NONCLUSTERED",
                        "isUnique": True,
                        "isPrimaryKey": False,
                        "isUniqueConstraint": True,
                        "hasFilter": False,
                        "filterDefinition": None,
                        "columns": [{"columnName": c, "keyOrdinal": i + 1, "isDescending": False, "isIncluded": False} for i, c in enumerate(uq_cols)],
                    })
                continue

            # Column line
            cm = re.match(r"^([A-Za-z0-9_]+)\s+([A-Za-z0-9_]+)(?:\(([^)]+)\))?(.*)$", line)
            if not cm:
                continue
            ordinal += 1
            cname, btype, tparam, rest = cm.group(1), cm.group(2).lower(), cm.group(3), cm.group(4)
            is_identity = "IDENTITY" in rest.upper()
            if btype == "rowversion":
                btype = "timestamp"
            is_nullable = ("NOT NULL" not in rest.upper()) and ("PRIMARY KEY" not in rest.upper())
            length_spec = None
            prec, scale = 0, 0
            if tparam:
                if "," in tparam:
                    parts = [p.strip() for p in tparam.split(",")]
                    prec, scale = int(parts[0]), int(parts[1])
                elif tparam.upper() == "MAX":
                    length_spec = "MAX"
                elif btype in ("varchar", "nvarchar", "char", "nchar", "varbinary"):
                    length_spec = tparam.strip()
                elif btype == "datetime2":
                    scale = int(tparam.strip())

            # Inline PK
            ipk = re.search(r"CONSTRAINT\s+([A-Za-z0-9_]+)\s+PRIMARY KEY", rest, re.IGNORECASE)
            if ipk:
                key_constraints.append({
                    "constraintName": ipk.group(1),
                    "constraintType": "PRIMARY_KEY_CONSTRAINT",
                    "schemaName": sch,
                    "tableName": tname,
                    "indexType": "CLUSTERED",
                    "columns": [{"columnName": cname, "keyOrdinal": 1, "isDescending": False}],
                })
                indexes.append({
                    "indexName": ipk.group(1),
                    "schemaName": sch,
                    "tableName": tname,
                    "indexType": "CLUSTERED",
                    "isUnique": True,
                    "isPrimaryKey": True,
                    "isUniqueConstraint": False,
                    "hasFilter": False,
                    "filterDefinition": None,
                    "columns": [{"columnName": cname, "keyOrdinal": 1, "isDescending": False, "isIncluded": False}],
                })

            # Inline UQ
            iuq = re.search(r"CONSTRAINT\s+([A-Za-z0-9_]+)\s+UNIQUE", rest, re.IGNORECASE)
            if iuq:
                key_constraints.append({
                    "constraintName": iuq.group(1),
                    "constraintType": "UNIQUE_CONSTRAINT",
                    "schemaName": sch,
                    "tableName": tname,
                    "indexType": "NONCLUSTERED",
                    "columns": [{"columnName": cname, "keyOrdinal": 1, "isDescending": False}],
                })
                indexes.append({
                    "indexName": iuq.group(1),
                    "schemaName": sch,
                    "tableName": tname,
                    "indexType": "NONCLUSTERED",
                    "isUnique": True,
                    "isPrimaryKey": False,
                    "isUniqueConstraint": True,
                    "hasFilter": False,
                    "filterDefinition": None,
                    "columns": [{"columnName": cname, "keyOrdinal": 1, "isDescending": False, "isIncluded": False}],
                })

            # Inline FK
            ifk = re.search(r"CONSTRAINT\s+([A-Za-z0-9_]+)\s+REFERENCES\s+([A-Za-z0-9_]+)\.([A-Za-z0-9_]+)\(([A-Za-z0-9_]+)\)", rest, re.IGNORECASE)
            if ifk:
                foreign_keys.append({
                    "constraintName": ifk.group(1),
                    "sourceSchema": sch,
                    "sourceTable": tname,
                    "targetSchema": ifk.group(2),
                    "targetTable": ifk.group(3),
                    "deleteAction": "NO_ACTION",
                    "updateAction": "NO_ACTION",
                    "isDisabled": False,
                    "isNotTrusted": False,
                    "columns": [{"sourceColumn": cname, "targetColumn": ifk.group(4), "ordinal": 1}],
                })

            # Inline DEFAULT
            idf = re.search(r"DEFAULT\s+(.+)$", rest, re.IGNORECASE)
            df_def = idf.group(1).strip() if idf else None
            df_name = f"DF_{sch}_{tname}_{cname} (DDL inline)" if df_def else None
            if df_def:
                default_constraints.append({
                    "constraintName": df_name,
                    "schemaName": sch,
                    "tableName": tname,
                    "columnName": cname,
                    "definition": df_def,
                })

            cols.append({
                "ordinal": ordinal,
                "columnName": cname,
                "baseType": btype,
                "lengthSpec": length_spec,
                "maxLengthBytes": None,
                "precision": prec,
                "scale": scale,
                "isNullable": is_nullable,
                "isIdentity": is_identity,
                "isComputed": False,
                "computedDefinition": None,
                "defaultConstraintName": df_name,
                "defaultDefinition": df_def,
                "isRowGuidCol": False,
            })

        tables.append({
            "schemaName": sch,
            "tableName": tname,
            "objectId": None,
            "temporalType": "NON_TEMPORAL_TABLE",
            "approxRowCount": None,
            "columns": cols,
        })

    # Explicit non-clustered indexes
    for im in re.finditer(r"CREATE\s+(UNIQUE\s+)?INDEX\s+([A-Za-z0-9_]+)\s+ON\s+([A-Za-z0-9_]+)\.([A-Za-z0-9_]+)\(([^)]+)\)", ddl_text, re.IGNORECASE):
        icols = []
        for idx_i, part in enumerate(im.group(5).split(","), 1):
            p = part.strip()
            desc = p.upper().endswith(" DESC")
            cn = p.split()[0]
            icols.append({"columnName": cn, "keyOrdinal": idx_i, "isDescending": desc, "isIncluded": False})
        indexes.append({
            "indexName": im.group(2),
            "schemaName": im.group(3),
            "tableName": im.group(4),
            "indexType": "NONCLUSTERED",
            "isUnique": bool(im.group(1)),
            "isPrimaryKey": False,
            "isUniqueConstraint": False,
            "hasFilter": False,
            "filterDefinition": None,
            "columns": icols,
        })

    # Triggers
    for tm in re.finditer(r"CREATE TRIGGER\s+([A-Za-z0-9_]+)\.([A-Za-z0-9_]+)\s+ON\s+([A-Za-z0-9_]+)\.([A-Za-z0-9_]+)", ddl_text, re.IGNORECASE):
        triggers.append({
            "schemaName": tm.group(1),
            "tableName": tm.group(4),
            "triggerName": tm.group(2),
            "isDisabled": False,
            "isInsteadOf": True,
        })

    # Stored procedures
    procs = []
    for pm in re.finditer(r"CREATE PROCEDURE\s+([A-Za-z0-9_]+)\.([A-Za-z0-9_]+)", sp_text, re.IGNORECASE):
        procs.append({
            "schemaName": pm.group(1),
            "procedureName": pm.group(2),
            "createDate": None,
            "modifyDate": None,
            "parameters": [],
        })

    return {
        "databaseName": "Shop_QaDb",
        "serverProductVersion": "NOT_VERIFIED (Defined for SQL Server 2022 in QA/deployment/docker-compose.qa.yml; local defaults to JsonFile)",
        "serverEdition": "NOT_VERIFIED",
        "compatibilityLevel": None,
        "collationName": "NOT_VERIFIED (SQL Server default)",
        "recoveryModel": "NOT_VERIFIED",
        "stateDesc": "NOT_DEPLOYED_LOCAL",
        "createDate": None,
        "files": [],
        "schemas": schemas,
        "tables": tables,
        "keyConstraints": key_constraints,
        "foreignKeys": foreign_keys,
        "checkConstraints": [],
        "defaultConstraints": default_constraints,
        "indexes": indexes,
        "procedures": procs,
        "views": [],
        "functions": [],
        "triggers": triggers,
        "tableTypes": [],
        "sequences": [],
        "securityPolicies": [],
        "principals": [],
        "partitionedTables": [],
        "verificationStatus": "VERIFIED_MIGRATION",
    }

# ---------------------------------------------------------------------------
# 3. Intelligent Column / Table Enrichment Helpers (Vietnamese IT Terminology)
# ---------------------------------------------------------------------------
SENSITIVE_PATTERNS = [
    (re.compile(r"PasswordHash|Password", re.I), "Restricted / Authentication Credential", "PBKDF2-HMAC-SHA256 (100k iter) for Users.PasswordHash"),
    (re.compile(r"SecretBase32|Secret|PrivateKey", re.I), "Restricted / Cryptographic Secret", "Plaintext VARCHAR in DB — NEEDS Field-Level Encryption!"),
    (re.compile(r"TokenHash|CodeHash|RefreshToken|ResetToken", re.I), "Restricted / Security Token Hash", "SHA-256 hash stored (not raw token)"),
    (re.compile(r"IdentityNo|TaxCode|BankAccountNo", re.I), "Confidential / Sensitive PII & Financial", "Application RBAC + Tenant Filter (No DB encryption/masking)"),
    (re.compile(r"Email|BillingEmail|InvoiceEmail|Phone|PhoneNumber|AddressLine|ShippingAddress|IpAddress|UserAgent", re.I), "Confidential / PII", "Application RBAC + Tenant Filter (No Dynamic Data Masking)"),
    (re.compile(r"FullName|DisplayName|ContactName|CustomerName|BuyerName", re.I), "Internal-Confidential / PII", "Application RBAC + Tenant Filter"),
]

def classify_sensitive(col_name: str, table_name: str):
    if table_name == "sysdiagrams":
        return False, "System Metadata", "N/A"
    for pat, cls, prot in SENSITIVE_PATTERNS:
        if pat.search(col_name):
            return True, cls, prot
    return False, "Internal / Operational", "Standard RBAC"

def format_db_type(col: dict) -> str:
    bt = col["baseType"]
    ls = col.get("lengthSpec")
    p = col.get("precision") or 0
    s = col.get("scale") or 0
    if bt in ("nvarchar", "varchar", "nchar", "char", "varbinary", "binary"):
        return f"{bt.upper()}({ls or 'MAX'})"
    if bt in ("decimal", "numeric"):
        return f"{bt.upper()}({p},{s})"
    if bt in ("datetime2", "datetimeoffset", "time"):
        return f"{bt.upper()}({s})"
    if bt == "timestamp":
        return "ROWVERSION (BINARY(8))"
    return bt.upper()

def map_clr_type(col: dict) -> str:
    bt = col["baseType"].lower()
    nullable = col.get("isNullable", False)
    m = {
        "uniqueidentifier": "Guid",
        "int": "int",
        "bigint": "long",
        "smallint": "short",
        "tinyint": "byte",
        "bit": "bool",
        "decimal": "decimal",
        "numeric": "decimal",
        "money": "decimal",
        "float": "double",
        "real": "float",
        "datetime": "DateTime",
        "datetime2": "DateTime",
        "date": "DateTime",
        "datetimeoffset": "DateTimeOffset",
        "nvarchar": "string",
        "varchar": "string",
        "nchar": "string",
        "char": "string",
        "text": "string",
        "ntext": "string",
        "varbinary": "byte[]",
        "binary": "byte[]",
        "timestamp": "byte[]",
        "xml": "string",
    }.get(bt, "object")
    if nullable and m not in ("string", "byte[]", "object"):
        return m + "?"
    if nullable and m in ("string", "byte[]"):
        return m + "?"
    return m

def synthetic_example(col: dict, table_name: str) -> str:
    cn = col["columnName"]
    bt = col["baseType"].lower()
    if bt == "timestamp":
        return "0x00000000000007D1"
    if bt == "uniqueidentifier":
        return "70000000-0000-0000-0000-000000000001"
    if bt == "bit":
        return "1 (true)" if "Active" in cn or "Enabled" in cn or "Sellable" in cn else "0 (false)"
    if bt in ("datetime2", "datetime", "datetimeoffset"):
        return "2026-11-28T08:00:00Z"
    if bt == "date":
        return "2026-11-28"
    if "email" in cn.lower():
        return "user.sample@example.local"
    if "phone" in cn.lower():
        return "0900-000-001"
    if "passwordhash" in cn.lower():
        return "PBKDF2$<base64_salt>$<base64_hash>"
    if "secret" in cn.lower():
        return "<REDACTED_TOTP_BASE32>"
    if "hash" in cn.lower():
        return "e3b0c44298fc1c149afbf4c8996fb924..."
    if "json" in cn.lower() or "payload" in cn.lower():
        return "{\"sample\":true}"
    if "status" in cn.lower():
        return "ACTIVE"
    if "code" in cn.lower():
        return f"{table_name[:3].upper()}-001"
    if "name" in cn.lower() or "title" in cn.lower():
        return f"Mẫu {table_name}"
    if "ip" in cn.lower() and bt in ("varchar", "nvarchar"):
        return "127.0.0.1"
    if bt in ("decimal", "numeric", "money"):
        return "150000.00" if col.get("scale", 0) == 2 else "10.000"
    if bt in ("int", "bigint", "smallint", "tinyint"):
        return "1"
    if bt in ("varbinary", "binary"):
        return "0x..."
    return "sample_value"

def describe_column(col: dict, table_name: str, is_pk: bool, fk_target: str | None) -> str:
    cn = col["columnName"]
    if cn == "OrganizationId":
        return "Khóa phân tách đa doanh nghiệp/cửa hàng (Tenant Isolation Key; tham chiếu logic tới Shop_IdentityDb.iam.Organizations)."
    if cn == "EcosystemId":
        return "Mã hệ sinh thái liên chuỗi (tham chiếu logic tới Shop_IdentityDb.iam.Ecosystems)."
    if cn.lower() in ("rowversion", "rowver") or col["baseType"] == "timestamp":
        return "Concurrency Token do SQL Server tự động sinh (Optimistic Concurrency Control)."
    if cn in ("CreatedAtUtc", "CreatedAt"):
        return "Thời điểm tạo bản ghi (UTC)."
    if cn in ("UpdatedAtUtc", "UpdatedAt"):
        return "Thời điểm cập nhật bản ghi gần nhất (UTC)."
    if cn in ("CreatedBy", "UpdatedBy", "ActorUsername", "UploadedBy"):
        return "Định danh tài khoản thực hiện thao tác (Audit Actor)."
    if cn == "IsActive":
        return "Cờ trạng thái hoạt động (1 = Đang hoạt động, 0 = Ngừng hoạt động / Soft Deactivate)."
    if cn == "IsDeleted":
        return "Cờ xóa mềm (Soft Delete: 1 = Đã xóa logic, 0 = Còn hiệu lực)."
    if cn == "MessageId":
        return "Định danh duy nhất thông điệp (UUID) dùng chống xử lý lặp (Idempotency Key / Outbox-Inbox)."
    if cn == "IdempotencyKey":
        return "Khóa chống ghi trùng giao dịch khi client retry (Idempotency UUID)."
    if cn == "CorrelationId":
        return "Mã tương quan truy vết phân tán xuyên Microservices (X-Correlation-Id)."
    if fk_target:
        return f"Khóa ngoại tham chiếu tới {fk_target}."
    if is_pk:
        return f"Khóa chính định danh duy nhất bản ghi của bảng {table_name}."
    if col.get("isComputed"):
        return f"Cột tính toán tự động (Computed Column): {col.get('computedDefinition')}."
    if cn.endswith("Ref"):
        return f"Mã tham chiếu logic xuyên Microservice ({cn}, không có Foreign Key vật lý)."
    if cn.endswith("Snapshot"):
        return f"Giá trị chụp nhanh (Denormalized Snapshot) để hiển thị/hạch toán độc lập xuyên service."
    if cn.endswith("Json"):
        return f"Dữ liệu bán cấu trúc định dạng JSON ({cn})."
    return f"Thuộc tính nghiệp vụ {cn} của thực thể {table_name}."

TABLE_CLASSIFICATION_HINTS = {
    "AuditLogs": "Audit Data",
    "AuthorizationAuditLogs": "Audit Data",
    "LoginAuditLogs": "Audit Data",
    "SettingAuditLogs": "Audit Data",
    "OrderStatusHistories": "Audit / Historical Data",
    "PasswordHistories": "Security / Historical Data",
    "MigrationHistory": "Metadata / Versioning",
    "OutboxMessages": "Integration Data (Outbox)",
    "InboxMessages": "Integration Data (Inbox)",
    "PaymentWebhookLogs": "Integration / Audit Data",
    "CatalogVariantSnapshots": "Read Model / Replica Data",
    "ProductUnitConversionSnapshots": "Read Model / Replica Data",
    "sysdiagrams": "System Metadata (SSMS Pollution)",
    "Users": "Security & Master Data (PII)",
    "Roles": "Security Data",
    "Permissions": "Security Data",
    "RolePermissions": "Security Data",
    "UserRoles": "Security Data",
    "UserPermissions": "Security Data",
    "UserSessions": "Security / Session Data",
    "RefreshTokens": "Security / Token Data",
    "PasswordResetTokens": "Security / Temporary Data",
    "UserMfaMethods": "Security Data (Restricted)",
    "UserRecoveryCodes": "Security Data (Restricted)",
    "SecurityPolicies": "Security Configuration",
    "Organizations": "Master Data (Tenant Root)",
    "Ecosystems": "Master Data (Tenant Group)",
    "Products": "Master Data",
    "ProductVariants": "Master Data",
    "Categories": "Master Data",
    "Brands": "Master Data",
    "Units": "Reference Data",
    "Attributes": "Reference Data",
    "AttributeValues": "Reference Data",
    "Warehouses": "Master Data",
    "StorageLocations": "Master Data",
    "Suppliers": "Master Data",
    "SupplierCategories": "Reference Data",
    "Customers": "Master Data (PII)",
    "CustomerGroups": "Reference Data",
    "ChartOfAccounts": "Reference / Master Data (TT200)",
    "Plans": "Master / Configuration Data",
    "WorkflowDefinitions": "Configuration Data",
    "SettingDefinitions": "Configuration Data",
    "SettingGroups": "Reference / Configuration Data",
    "FeatureFlags": "Configuration Data",
    "TenantSettings": "Configuration Data",
    "BranchSettings": "Configuration Data",
    "SystemSettings": "Configuration Data",
    "UserSettings": "Configuration Data",
    "TenantFeatures": "Configuration Data",
    "DocumentStatusLkp": "Reference Data (Lookup)",
    "DocumentTypeLkp": "Reference Data (Lookup)",
    "ReservationStatusLkp": "Reference Data (Lookup)",
    "InventoryReasonCodes": "Reference Data",
}

def classify_table(tname: str, schema_name: str) -> str:
    if tname in TABLE_CLASSIFICATION_HINTS:
        return TABLE_CLASSIFICATION_HINTS[tname]
    if schema_name == "msg":
        return "Integration Data"
    if schema_name == "aud":
        return "Audit Data"
    if schema_name == "cfg":
        return "Configuration Data"
    if any(k in tname for k in ("Lkp", "Type", "Status", "Group", "Category", "Catalog")):
        return "Reference Data"
    if any(k in tname for k in ("History", "Log", "Version", "Snapshot")):
        return "Historical / Audit Data"
    return "Transaction Data"

TABLE_DESC_MAP = {
    "iam.Users": "Lưu thông tin tài khoản người dùng (STAFF và CUSTOMER), mật khẩu PBKDF2, trạng thái khóa, PermissionVersion và liên kết cửa hàng/hệ sinh thái.",
    "iam.Organizations": "Nguồn chân lý (Source of Truth) cho danh sách tổ chức/cửa hàng (8 cửa hàng đơn ngành + HQ), chế độ xác thực khách hàng (ISOLATED/ECOSYSTEM_SSO).",
    "iam.Ecosystems": "Định nghĩa hệ sinh thái liên chuỗi (VD: ELITE Group) cho phép SSO khách hàng và ví điểm chung.",
    "iam.OrganizationIndustries": "Ánh xạ các mã ngành hàng (IndustryCode) mà mỗi tổ chức/cửa hàng được phép kinh doanh.",
    "iam.Roles": "Định nghĩa vai trò hệ thống và vai trò theo doanh nghiệp (SYS_ADMIN, STORE_MANAGER, CASHIER, WAREHOUSE_STAFF, ACCOUNTANT...).",
    "iam.Permissions": "Danh mục chuẩn 56 quyền nghiệp vụ chi tiết theo cấu trúc module.resource.action.",
    "iam.RolePermissions": "Bảng liên kết nhiều-nhiều gán quyền cho từng vai trò.",
    "iam.UserRoles": "Bảng gán vai trò cho người dùng.",
    "iam.UserRoleScopes": "Bảng gán vai trò gắn kèm phạm vi mục tiêu (Branch/Warehouse) nhằm chống leo thang quyền chéo phạm vi (T05).",
    "iam.UserPermissions": "Bảng ghi đè quyền trực tiếp ở cấp người dùng (Explicit ALLOW/DENY; DENY luôn ưu tiên cao hơn ALLOW).",
    "iam.UserSessions": "Quản lý phiên đăng nhập theo thiết bị/IP hỗ trợ thu hồi phiên tức thời (Session Revocation).",
    "iam.RefreshTokens": "Lưu mã băm SHA-256 của Refresh Token kèm chuỗi xoay vòng (Token Rotation) và phát hiện tái sử dụng bất hợp pháp (Reuse Detection -> THROW 50008).",
    "iam.UserMfaMethods": "Lưu khóa bí mật TOTP Base32 và trạng thái kích hoạt xác thực 2 lớp (MFA) của từng tài khoản.",
    "iam.UserRecoveryCodes": "Lưu mã khôi phục MFA dùng 1 lần (dạng SHA-256 hash).",
    "iam.PasswordResetTokens": "Lưu token đặt lại mật khẩu 1 lần có thời hạn 15 phút (dạng SHA-256 hash).",
    "iam.PasswordHistories": "Lưu lịch sử băm mật khẩu để chống tái sử dụng mật khẩu cũ.",
    "iam.SecurityPolicies": "Chính sách bảo mật toàn hệ thống (độ dài mật khẩu, ngưỡng khóa đăng nhập sai, thời hạn token).",
    "iam.AuthorizationAuditLogs": "Nhật ký kiểm toán bảo mật và phân quyền bất biến (được bảo vệ bởi Trigger INSTEAD OF UPDATE, DELETE TR_IAM_AuthAuditLogs_Immutable).",
    "iam.AuditLogs": "Nhật ký kiểm toán chung cấp IAM (hiện 0 dòng tại runtime; luồng thực tế ghi vào AuthorizationAuditLogs).",
    "iam.LoginAuditLogs": "Nhật ký đăng nhập legacy (hiện 0 dòng tại runtime; luồng AuthService ghi vào AuthorizationAuditLogs).",
    "iam.Modules": "Danh mục phân hệ chức năng để tổ chức quyền và DataScope.",
    "iam.Resources": "Danh mục tài nguyên thuộc từng phân hệ.",
    "iam.Menus": "Cấu hình cây menu động gắn với quyền truy cập.",
    "iam.DataScopes": "Danh mục phạm vi dữ liệu (ALL, TENANT, BRANCH, WAREHOUSE, OWN).",
    "iam.RoleDataScopes": "Gán phạm vi dữ liệu theo cặp (Role, Module).",
    "iam.UserDataScopes": "Ghi đè phạm vi dữ liệu theo cặp (User, Module).",
    "iam.UserTenants": "Ánh xạ người dùng với tổ chức/tenant được phép truy cập.",
    "iam.UserBranches": "Ánh xạ danh sách mã chi nhánh (br_scope) người dùng được phép quản lý.",
    "iam.UserWarehouses": "Ánh xạ danh sách mã kho hàng (wh_scope) người dùng được phép thao tác.",
    "iam.MigrationHistory": "Lịch sử phiên bản schema nội bộ của Shop_IdentityDb.",
    "cat.Products": "Bảng gốc sản phẩm (Aggregate Root) đa ngành hàng, hỗ trợ SKU, Barcode, theo dõi tồn kho (STANDARD/SERIAL_IMEI/LOT_EXPIRY/WEIGHT_FORMULA), bảo hành và thông số kỹ thuật JSON. Là bảng duy nhất đang bật SQL Server RLS.",
    "cat.ProductVariants": "Các biến thể sản phẩm (size, màu sắc, cấu hình) sở hữu SKU/Barcode riêng để bán hàng và quản lý tồn kho.",
    "cat.ProductVariantPricing": "Lịch sử và giá bán hiện hành của từng biến thể sản phẩm.",
    "cat.Categories": "Cây danh mục sản phẩm theo cửa hàng & ngành hàng, chứa AttributeSchemaJson và DefaultVatRate.",
    "cat.Brands": "Danh mục thương hiệu sản phẩm theo tổ chức.",
    "cat.Units": "Danh mục đơn vị tính chuẩn (PCS, BOX, CARTON, CHI, GRAM, KG...).",
    "cat.ProductUnitConversions": "Đồ thị cạnh quy đổi đơn vị tính theo sản phẩm (phục vụ thuật toán BFS 2 chiều tại ProductCatalogService).",
    "cat.Attributes": "Danh mục thuộc tính kỹ thuật sản phẩm.",
    "cat.AttributeValues": "Giá trị chi tiết của từng thuộc tính.",
    "cat.ProductAttributeMappings": "Ánh xạ giá trị thuộc tính cho sản phẩm (bảng lớn nhất Catalog: ~103,164 dòng).",
    "cat.ProductImages": "Danh sách URL hình ảnh sản phẩm (~96,202 dòng).",
    "cat.ProductVariantImages": "Hình ảnh riêng theo từng biến thể sản phẩm.",
    "cat.ProductVariantAttributeMappings": "Ánh xạ thuộc tính cho biến thể.",
    "cat.ProductVariantAttributeValues": "Giá trị thuộc tính cho biến thể.",
    "cat.PriceSchedules": "Lịch biểu giá khuyến mãi / giá theo khung giờ và tổ chức.",
    "cat.PricingFormulas": "Công thức định giá động (FormulaPricingEngine — VD ngành trang sức vàng bạc tính theo trọng lượng x giá vàng + tiền công).",
    "inv.Warehouses": "Danh mục kho hàng thuộc từng tổ chức, hỗ trợ cấu hình AllowNegativeStock.",
    "inv.StorageLocations": "Vị trí/kệ lưu trữ chi tiết bên trong từng kho hàng.",
    "inv.InventoryBalances": "Bảng số dư tồn kho cốt lõi (~55,675 dòng): QtyOnHand, QtyReserved, QtyAvailable (computed), AvgCost (MWAC), bảo vệ đồng thời bằng RowVersion và UPDLOCK/HOLDLOCK.",
    "inv.InventoryDocuments": "Chứng từ kho (Phiếu nhập PO, Phiếu xuất, Phiếu trả hàng) cấp Header.",
    "inv.InventoryDocumentLines": "Chi tiết dòng hàng của chứng từ kho.",
    "inv.InventoryTxns": "Sổ cái giao dịch kho (Header) phản ánh mọi biến động nhập/xuất/chuyển/điều chỉnh.",
    "inv.InventoryTxnLines": "Thẻ kho chi tiết (Ledger Lines) ghi nhận số lượng, đơn giá, tồn trước/sau và chi phí bình quân.",
    "inv.InventoryReservationHeaders": "Chứng từ giữ chỗ tồn kho cho đơn bán hàng (OrderService Saga).",
    "inv.InventoryReservationLines": "Chi tiết dòng giữ chỗ tồn kho theo biến thể và kho.",
    "inv.SerialItems": "Theo dõi từng đơn vị hàng hóa theo Serial/IMEI (ngành Mobile, PC, Điện máy) kèm trạng thái IN_STOCK/SOLD/WARRANTY.",
    "inv.InventoryLots": "Theo dõi lô hàng và hạn sử dụng phục vụ xuất kho theo FEFO (ngành Mỹ phẩm, F&B).",
    "inv.StockTransfers": "Chứng từ điều chuyển tồn kho giữa các kho nội bộ (2 bước: Transfer-Out -> Transfer-In).",
    "inv.StockAdjustments": "Chứng từ điều chỉnh tăng/giảm tồn kho sau kiểm kê hoặc hao hụt.",
    "inv.StocktakeHeaders": "Phiếu kiểm kê tồn kho thực tế (Header).",
    "inv.StocktakeLines": "Chi tiết chênh lệch kiểm kê theo biến thể.",
    "inv.CatalogVariantSnapshots": "Bản sao cục bộ (Read Model Replica, ~74,294 dòng) của biến thể từ Shop_CatalogDb để InventoryService vận hành độc lập không JOIN xuyên DB.",
    "inv.ProductUnitConversionSnapshots": "Bản sao cục bộ bảng quy đổi đơn vị tính từ Shop_CatalogDb.",
    "inv.Organizations": "Bản sao cục bộ (Replica, 11 dòng) danh sách tổ chức từ Shop_IdentityDb.",
    "ord.SalesOrders": "Aggregate Root đơn bán hàng (POS/WEB/B2B), lưu tổng tiền, chiết khấu, VAT, trạng thái đơn, trạng thái thanh toán, hạn giữ chỗ (ExpiresAtUtc), IdempotencyKey và RowVersion.",
    "ord.SalesOrderLines": "Chi tiết dòng sản phẩm đơn bán hàng, gồm giá bán, chiết khấu phân bổ (Proration), thuế và UnitCostSnapshot (Exact COGS từ InventoryService).",
    "ord.Payments": "Ghi nhận giao dịch thanh toán (Tiền mặt, Chuyển khoản, Cổng thanh toán) với IdempotencyKey và RowVersion.",
    "ord.PaymentRefunds": "Ghi nhận giao dịch hoàn tiền gắn với Payment gốc kèm IdempotencyKey.",
    "ord.PaymentWebhookLogs": "Nhật ký IPN Webhook cổng thanh toán dùng chống trùng ProviderEventId (Idempotency).",
    "ord.Shipments": "Phiếu giao hàng/xuất kho bán hàng (hỗ trợ giao hàng nhiều đợt — Partial Shipment).",
    "ord.ShipmentLines": "Chi tiết dòng giao hàng gắn IssueMessageId đồng bộ với InventoryService.",
    "ord.SalesReturns": "Phiếu trả hàng sau bán (RMA).",
    "ord.SalesReturnLines": "Chi tiết dòng trả hàng (SELLABLE hoặc DAMAGED).",
    "ord.SalesInvoices": "Hóa đơn bán hàng / hóa đơn GTGT phát hành cho đơn hàng.",
    "ord.OrderPromotions": "Chi tiết mã khuyến mãi/voucher đã áp dụng trên đơn hàng.",
    "ord.OrderStatusHistories": "Lịch sử chuyển đổi trạng thái đơn hàng phục vụ truy vết vòng đời.",
    "pur.Suppliers": "Hồ sơ nhà cung cấp (mã NCC, MST, điều khoản công nợ, hạn mức, SLA rating, lead time, MOQ, tài khoản ngân hàng).",
    "pur.SupplierCategories": "Phân loại nhóm nhà cung cấp kèm chính sách kiểm nhận đầu vào (DefaultInspectionPolicy).",
    "pur.PurchaseOrders": "Đơn mua hàng (PO Header) gắn OrganizationId và SupplierId.",
    "pur.PurchaseOrderLines": "Chi tiết dòng hàng PO (OrderedQty vs ReceivedQty chống Over-Receiving).",
    "pur.SupplierDebts": "Công nợ phải trả nhà cung cấp (Accounts Payable) tự động ghi nhận khi nhập kho PO.",
    "pur.SupplierDebtPayments": "Lịch sử thanh toán công nợ phải trả cho nhà cung cấp.",
    "crm.Customers": "Hồ sơ khách hàng (B2C/B2B, SĐT, Email, CCCD/IdentityNo, MST, công ty, hạn mức công nợ, hạng thành viên).",
    "crm.CustomerGroups": "Nhóm khách hàng kèm tỷ lệ chiết khấu mặc định.",
    "crm.LoyaltyWallets": "Ví điểm thưởng cấp cửa hàng gắn 1-1 với khách hàng.",
    "crm.LoyaltyTxns": "Lịch sử giao dịch cộng/trừ điểm thưởng cấp cửa hàng.",
    "crm.EcosystemLoyaltyWallets": "Ví điểm thưởng liên chuỗi (Ecosystem-wide) dùng chung giữa các cửa hàng thuộc cùng Ecosystem.",
    "crm.EcosystemLoyaltyLedger": "Sổ cái giao dịch điểm thưởng liên chuỗi phục vụ đối soát bù trừ (Inter-store Settlement).",
    "crm.CustomerDebts": "Công nợ phải thu khách hàng (Accounts Receivable) tự động mở khi đơn B2B thanh toán một phần.",
    "fil.StoredFiles": "Metadata tệp tải lên (tên gốc, đường dẫn vật lý theo OrganizationId, SHA-256 hash, Soft Delete IsDeleted).",
    "ntf.Notifications": "Trung tâm thông báo in-app/hệ thống theo tổ chức và trạng thái đã đọc.",
    "sub.Plans": "Danh mục các gói thuê bao SaaS (Starter, Growth, Enterprise) kèm giới hạn quota.",
    "sub.TenantSubscriptions": "Trạng thái đăng ký gói thuê bao hiện hành và chu kỳ thanh toán của từng doanh nghiệp.",
    "wf.WorkflowDefinitions": "Định nghĩa quy trình phê duyệt theo loại chứng từ và ngưỡng giá trị.",
    "wf.ApprovalRequests": "Yêu cầu phê duyệt chứng từ đang chờ hoặc đã xử lý.",
    "wf.ApprovalActions": "Nhật ký hành động phê duyệt/từ chối theo từng bước.",
    "acc.ChartOfAccounts": "Hệ thống tài khoản kế toán Việt Nam chuẩn Thông tư 200 (111, 112, 131, 156, 331, 3331, 511, 521, 632...).",
    "acc.JournalEntries": "Chứng từ bút toán Sổ cái tổng hợp (General Ledger Header), kiểm soát TotalDebit = TotalCredit.",
    "acc.JournalLines": "Dòng định khoản Nợ/Có chi tiết của từng bút toán.",
    "dbo.sysdiagrams": "Bảng hệ thống do SQL Server Management Studio (SSMS) tự sinh khi vẽ Database Diagram — KHÔNG thuộc thiết kế miền nghiệp vụ (Schema Drift / SSMS Pollution).",
}

def main():
    rt = json.load(open(SCRATCH / "runtime_metadata.json", encoding="utf-8"))
    src = json.load(open(SCRATCH / "source_metadata.json", encoding="utf-8"))
    qadb = parse_qadb_ddl()

    all_dbs_raw = dict(rt["databases"])
    all_dbs_raw["Shop_QaDb"] = qadb

    # Build model property index per service for CLR property mapping
    svc_model_props = {}
    for sname, sdata in src["services"].items():
        prop_map = {}
        for m in sdata.get("models") or []:
            for p in m.get("properties") or []:
                prop_map.setdefault(p["propertyName"].lower(), []).append(f"{m['className']}.{p['propertyName']}")
        svc_model_props[sname] = prop_map

    # Map SQL table creation files from source_metadata
    table_ddl_files = {}
    for sf in src["sql"]["sqlFiles"]:
        for tc in sf.get("tablesCreated") or []:
            key = (tc["db"].lower(), tc["schema"].lower(), tc["table"].lower())
            table_ddl_files.setdefault(key, []).append(f"{sf['file']}:L{tc['line']}")
        for ta in sf.get("tablesAltered") or []:
            key = (ta["db"].lower(), ta["schema"].lower(), ta["table"].lower())
            table_ddl_files.setdefault(key, []).append(f"{sf['file']}:L{ta['line']}")

    canonical = {
        "projectName": "ERP ELITE",
        "documentVersion": DOC_VERSION,
        "generatedAtUtc": GENERATED_UTC,
        "generatedDate": GENERATED_DATE,
        "sourceCommitHash": "NOT_APPLICABLE (Workspace is not a Git repository; verified via deploy.manifest.json & .deploy-state.json lastSqlDeployUtc=2026-11-28T15:30:11Z)",
        "runtimeServer": {
            "host": "ADMIN",
            "productVersion": "15.0.2000.5",
            "edition": "Microsoft SQL Server 2019 (RTM) Express Edition (64-bit) on Windows 10 Pro",
            "dockerComposeTarget": "mcr.microsoft.com/mssql/server:2022-latest",
            "verificationStatus": "VERIFIED_RUNTIME",
        },
        "services": [],
        "nonServiceComponents": NON_SERVICE_COMPONENTS,
        "databases": [],
        "tables": [],
        "columns": [],
        "constraints": [],
        "indexes": [],
        "relationships": [],
        "businessRules": [],
        "crossServiceReferences": [],
        "events": [],
        "testCases": [],
        "risks": [],
        "technicalDebt": [],
        "schemaDrifts": [],
        "findings": [],
        "scorecard": {},
        "nonRelationalStores": [
            {
                "storeId": "STORE-REDIS",
                "name": "Redis 7 (redis:7-alpine)",
                "category": "Distributed Cache",
                "configuredIn": "docker-compose.yml:L20-L24 (port 6379)",
                "actualUsage": "NOT WIRED IN C# DI! HybridCacheService (ERP.BuildingBlocks/Caching/HybridCacheService.cs) accepts optional IDistributedCache, but ZERO services install StackExchangeRedis or register IDistributedCache. Runtime falls back 100% to local IMemoryCache.",
                "ownerServices": "Intended: IdentityService, ProductService, SettingsService",
                "verificationStatus": "VERIFIED_SOURCE",
            },
            {
                "storeId": "STORE-RABBITMQ",
                "name": "RabbitMQ 3 (rabbitmq:3-management-alpine)",
                "category": "Message Broker",
                "configuredIn": "docker-compose.yml:L26-L31 (ports 5672, 15672)",
                "actualUsage": "RabbitMqEventPublisher (ERP.BuildingBlocks/Messaging/RabbitMqEventPublisher.cs) uses Management HTTP API (POST /api/exchanges/%2F/{exchange}/publish) with RabbitMq:Enabled defaulting to false (local log only). ZERO AMQP consumers exist in C#; actual cross-service delivery relies on HTTP Event Bridge inside OrderService.OutboxRelayWorker.",
                "ownerServices": "Producers: IdentityService, OrderService",
                "verificationStatus": "VERIFIED_SOURCE",
            },
            {
                "storeId": "STORE-MEILISEARCH",
                "name": "Meilisearch v1.11 (getmeili/meilisearch:v1.11)",
                "category": "Search Engine / Read Index",
                "configuredIn": "docker-compose.yml:L33-L39 (port 7700)",
                "actualUsage": "ProductService/Services/MeilisearchSyncService.cs pushes product snapshots to /indexes/products/documents?primaryKey=productId. Defaults to Meilisearch:Enabled=false (DRY_RUN mode).",
                "ownerServices": "ProductService",
                "verificationStatus": "VERIFIED_SOURCE",
            },
            {
                "storeId": "STORE-FILES-PLATFORM",
                "name": "Local File System Storage (PlatformService/Storage/Uploads)",
                "category": "File / Object Storage",
                "configuredIn": "API/PLATFORM_SERVICE/PlatformService/Services/PlatformAppService.cs:L24",
                "actualUsage": "Stores uploaded files (max 10MB, allowlisted extensions) partitioned by OrganizationId folder with SHA-256 hash recorded in Shop_PlatformDb.fil.StoredFiles.",
                "ownerServices": "PlatformService",
                "verificationStatus": "VERIFIED_SOURCE",
            },
            {
                "storeId": "STORE-QA-JSON-EVIDENCE",
                "name": "QA JSON State Store & Local Evidence Store (QA/artifacts/evidence)",
                "category": "File-based Document Store & Artifact Store",
                "configuredIn": "QA/src/ERP.QA.Api/appsettings.json (QaStorage.Provider=JsonFile); QA/src/ERP.QA.Infrastructure/QaInfrastructure.cs",
                "actualUsage": "Default local storage backend for ERP.QA (atomic temp+rename JSON persistence with SemaphoreSlim) plus SHA-256 tamper-verified evidence files (TRX/JSON/screenshots/traces).",
                "ownerServices": "ERP.QA (Api + Worker)",
                "verificationStatus": "VERIFIED_SOURCE",
            },
        ],
    }

    # Process every service & database
    svc_schemas_out = {}
    for sm in SERVICES_META:
        svc_src = src["services"].get(sm["name"].split(" ")[0], {})
        sp_calls = sorted({c["spName"] for c in svc_src.get("storedProcedureCalls", [])})
        endpoints = svc_src.get("endpoints", [])
        http_clients = sorted({h["clientName"] for h in svc_src.get("httpClients", [])})

        svc_entry = dict(sm)
        svc_entry["csFileCount"] = len(svc_src.get("csFiles", []))
        svc_entry["modelCount"] = len(svc_src.get("models", []))
        svc_entry["endpointCount"] = len(endpoints)
        svc_entry["spCalledCount"] = len(sp_calls)
        svc_entry["spCalledList"] = sp_calls
        svc_entry["httpClients"] = http_clients
        svc_entry["sessionContextCalls"] = len(svc_src.get("sessionContextCalls", []))
        canonical["services"].append(svc_entry)

        db_name = sm["databaseName"]
        if not db_name:
            # Stateless service (ApiGateway)
            svc_schemas_out[sm["slug"]] = {
                "schemaVersion": DOC_VERSION,
                "generatedAtUtc": GENERATED_UTC,
                "service": svc_entry,
                "database": None,
                "tables": [],
                "constraints": [],
                "indexes": [],
                "relationships": [],
                "verificationStatus": "VERIFIED_SOURCE",
            }
            continue

        raw_db = all_dbs_raw[db_name]
        db_ver = raw_db.get("verificationStatus", "VERIFIED_RUNTIME")
        svc_code = sm["serviceId"].replace("SVC-", "")
        model_props = svc_model_props.get(sm["name"].split(" ")[0], {})

        # Build lookup maps for PKs, UQs, FKs, CKs, Indexes
        pk_cols_map = {}   # (sch, tbl) -> set(col)
        uq_cols_map = {}   # (sch, tbl) -> set(col)
        fk_col_map = {}    # (sch, tbl, col) -> target string
        idx_cols_map = {}  # (sch, tbl) -> set(col)

        db_constraints = []
        db_indexes = []
        db_relationships = []

        # Key constraints (PK & UQ)
        for kc in (raw_db.get("keyConstraints") or []):
            sch, tbl = kc["schemaName"], kc["tableName"]
            cname = kc["constraintName"]
            ctype = "PK" if kc["constraintType"] == "PRIMARY_KEY_CONSTRAINT" else "UNIQUE"
            cols = [c["columnName"] for c in (kc.get("columns") or [])]
            for c in cols:
                if ctype == "PK":
                    pk_cols_map.setdefault((sch, tbl), set()).add(c)
                else:
                    uq_cols_map.setdefault((sch, tbl), set()).add(c)
            con_obj = {
                "constraintId": f"CON-{svc_code}-{tbl.upper()}-{cname.upper()}",
                "serviceId": sm["serviceId"],
                "serviceName": sm["name"],
                "databaseName": db_name,
                "schemaName": sch,
                "tableName": tbl,
                "constraintName": cname,
                "type": ctype,
                "columns": ", ".join(cols),
                "referencedTable": None,
                "referencedColumns": None,
                "deleteBehavior": None,
                "updateBehavior": None,
                "rule": f"{ctype} ({', '.join(cols)}) [{kc.get('indexType', '')}]",
                "evidence": f"{db_name}.sys.key_constraints ({db_ver})",
                "verificationStatus": db_ver,
            }
            db_constraints.append(con_obj)
            canonical["constraints"].append(con_obj)

        # Foreign keys
        for fk in (raw_db.get("foreignKeys") or []):
            ss, st, ts, tt = fk["sourceSchema"], fk["sourceTable"], fk["targetSchema"], fk["targetTable"]
            cname = fk["constraintName"]
            scols = [c["sourceColumn"] for c in (fk.get("columns") or [])]
            tcols = [c["targetColumn"] for c in (fk.get("columns") or [])]
            for sc, tc in zip(scols, tcols):
                fk_col_map[(ss, st, sc)] = f"{ts}.{tt}.{tc}"
            con_obj = {
                "constraintId": f"CON-{svc_code}-{st.upper()}-{cname.upper()}",
                "serviceId": sm["serviceId"],
                "serviceName": sm["name"],
                "databaseName": db_name,
                "schemaName": ss,
                "tableName": st,
                "constraintName": cname,
                "type": "FK",
                "columns": ", ".join(scols),
                "referencedTable": f"{ts}.{tt}",
                "referencedColumns": ", ".join(tcols),
                "deleteBehavior": fk.get("deleteAction", "NO_ACTION"),
                "updateBehavior": fk.get("updateAction", "NO_ACTION"),
                "rule": f"FOREIGN KEY ({', '.join(scols)}) REFERENCES {ts}.{tt}({', '.join(tcols)}) ON DELETE {fk.get('deleteAction', 'NO_ACTION')}",
                "evidence": f"{db_name}.sys.foreign_keys ({db_ver})",
                "verificationStatus": db_ver,
            }
            db_constraints.append(con_obj)
            canonical["constraints"].append(con_obj)

            # Determine optionality from source column nullability
            src_tbl_obj = next((x for x in (raw_db.get("tables") or []) if x["schemaName"] == ss and x["tableName"] == st), None)
            is_opt = False
            if src_tbl_obj:
                for sc in scols:
                    cobj = next((c for c in (src_tbl_obj.get("columns") or []) if c["columnName"] == sc), None)
                    if cobj and cobj.get("isNullable"):
                        is_opt = True
            rel_obj = {
                "relationshipId": f"REL-{svc_code}-{cname.upper()}",
                "serviceId": sm["serviceId"],
                "databaseName": db_name,
                "sourceTable": f"{ss}.{st}",
                "sourceColumns": ", ".join(scols),
                "targetTable": f"{ts}.{tt}",
                "targetColumns": ", ".join(tcols),
                "cardinality": "0..N : 1" if is_opt else "1..N : 1",
                "optional": is_opt,
                "kind": "Physical FK",
                "deleteBehavior": fk.get("deleteAction", "NO_ACTION"),
                "evidence": f"{db_name}.sys.foreign_keys ({cname}, {db_ver})",
                "verificationStatus": db_ver,
            }
            db_relationships.append(rel_obj)
            canonical["relationships"].append(rel_obj)

        # Check constraints
        for ck in (raw_db.get("checkConstraints") or []):
            sch, tbl, cname = ck["schemaName"], ck["tableName"], ck["constraintName"]
            con_obj = {
                "constraintId": f"CON-{svc_code}-{tbl.upper()}-{cname.upper()}",
                "serviceId": sm["serviceId"],
                "serviceName": sm["name"],
                "databaseName": db_name,
                "schemaName": sch,
                "tableName": tbl,
                "constraintName": cname,
                "type": "CHECK",
                "columns": ck.get("columnName") or "(table-level)",
                "referencedTable": None,
                "referencedColumns": None,
                "deleteBehavior": None,
                "updateBehavior": None,
                "rule": ck.get("definition", ""),
                "evidence": f"{db_name}.sys.check_constraints ({db_ver})",
                "verificationStatus": db_ver,
            }
            db_constraints.append(con_obj)
            canonical["constraints"].append(con_obj)

        # Default constraints
        for df in (raw_db.get("defaultConstraints") or []):
            sch, tbl, cname = df["schemaName"], df["tableName"], df["constraintName"]
            con_obj = {
                "constraintId": f"CON-{svc_code}-{tbl.upper()}-{df['columnName'].upper()}-DF",
                "serviceId": sm["serviceId"],
                "serviceName": sm["name"],
                "databaseName": db_name,
                "schemaName": sch,
                "tableName": tbl,
                "constraintName": cname,
                "type": "DEFAULT",
                "columns": df["columnName"],
                "referencedTable": None,
                "referencedColumns": None,
                "deleteBehavior": None,
                "updateBehavior": None,
                "rule": f"DEFAULT {df.get('definition', '')}",
                "evidence": f"{db_name}.sys.default_constraints ({db_ver})",
                "verificationStatus": db_ver,
            }
            db_constraints.append(con_obj)
            canonical["constraints"].append(con_obj)

        # Indexes
        for ix in (raw_db.get("indexes") or []):
            sch, tbl, iname = ix["schemaName"], ix["tableName"], ix["indexName"]
            key_cols = [c for c in (ix.get("columns") or []) if not c.get("isIncluded")]
            inc_cols = [c for c in (ix.get("columns") or []) if c.get("isIncluded")]
            for c in key_cols:
                idx_cols_map.setdefault((sch, tbl), set()).add(c["columnName"])
            sort_order = ", ".join(f"{c['columnName']} {'DESC' if c.get('isDescending') else 'ASC'}" for c in key_cols)
            purpose = "Primary Key Clustered/Lookup" if ix.get("isPrimaryKey") else (
                "Unique Constraint Enforcement" if ix.get("isUniqueConstraint") else (
                    "Filtered Unique / Partial Index" if ix.get("hasFilter") else "Query Acceleration / FK & Filter Lookup"
                )
            )
            idx_obj = {
                "indexId": f"IDX-{svc_code}-{tbl.upper()}-{iname.upper()}",
                "serviceId": sm["serviceId"],
                "serviceName": sm["name"],
                "databaseName": db_name,
                "schemaName": sch,
                "tableName": tbl,
                "indexName": iname,
                "indexType": ix.get("indexType", "NONCLUSTERED"),
                "keyColumns": ", ".join(c["columnName"] for c in key_cols),
                "includedColumns": ", ".join(c["columnName"] for c in inc_cols) if inc_cols else "-",
                "sortOrder": sort_order,
                "isUnique": bool(ix.get("isUnique")),
                "isPrimaryKey": bool(ix.get("isPrimaryKey")),
                "isUniqueConstraint": bool(ix.get("isUniqueConstraint")),
                "filter": ix.get("filterDefinition") or "-",
                "queryPurpose": purpose,
                "evidence": f"{db_name}.sys.indexes ({db_ver})",
                "verificationStatus": db_ver,
            }
            db_indexes.append(idx_obj)
            canonical["indexes"].append(idx_obj)

        # Tables & Columns
        db_tables = []
        db_col_count = 0
        for t in (raw_db.get("tables") or []):
            sch, tname = t["schemaName"], t["tableName"]
            fq = f"{sch}.{tname}"
            tbl_id = f"TBL-{svc_code}-{tname.upper()}"
            cols_raw = t.get("columns") or []
            col_names = [c["columnName"] for c in cols_raw]
            has_tenant = any(c in ("OrganizationId", "TenantId", "SourceOrganizationId") for c in col_names)
            has_rv = any(c["baseType"] == "timestamp" or c["columnName"].lower() in ("rowversion", "rowver") for c in cols_raw)
            has_soft_del = any(c in ("IsDeleted", "DeletedAtUtc", "DeletedAt") for c in col_names)
            has_active = "IsActive" in col_names
            audit_cols = [c for c in col_names if c in ("CreatedAtUtc", "CreatedAt", "UpdatedAtUtc", "UpdatedAt", "CreatedBy", "UpdatedBy", "RecordedAtUtc", "OccurredAtUtc", "OccurredOnUtc", "EvaluatedAtUtc")]
            ddl_refs = sorted(set(table_ddl_files.get((db_name.lower(), sch.lower(), tname.lower()), [])))
            pk_cols = sorted(pk_cols_map.get((sch, tname), set()))
            t_fks = [f for f in (raw_db.get("foreignKeys") or []) if f["sourceSchema"] == sch and f["sourceTable"] == tname]
            t_idxs = [x for x in db_indexes if x["schemaName"] == sch and x["tableName"] == tname]
            t_cks = [c for c in (raw_db.get("checkConstraints") or []) if c["schemaName"] == sch and c["tableName"] == tname]
            t_uqs = [k for k in (raw_db.get("keyConstraints") or []) if k["constraintType"] == "UNIQUE_CONSTRAINT" and k["schemaName"] == sch and k["tableName"] == tname]
            t_dfs = [d for d in (raw_db.get("defaultConstraints") or []) if d["schemaName"] == sch and d["tableName"] == tname]

            has_sensitive = False
            table_cols = []
            for c in cols_raw:
                db_col_count += 1
                cn = c["columnName"]
                is_pk = cn in pk_cols_map.get((sch, tname), set())
                fk_target = fk_col_map.get((sch, tname, cn))
                is_uq = cn in uq_cols_map.get((sch, tname), set())
                is_idx = cn in idx_cols_map.get((sch, tname), set())
                sens, sens_cls, sens_prot = classify_sensitive(cn, tname)
                if sens:
                    has_sensitive = True

                gen_kind = []
                if c.get("isIdentity"):
                    gen_kind.append("IDENTITY")
                if c.get("isComputed"):
                    gen_kind.append(f"COMPUTED({c.get('computedDefinition')})")
                if c["baseType"] == "timestamp":
                    gen_kind.append("ROWVERSION/CONCURRENCY_TOKEN")
                if c.get("defaultDefinition") and any(k in (c.get("defaultDefinition") or "").upper() for k in ("NEWID", "NEWSEQUENTIALID", "SYSUTCDATETIME", "GETUTCDATE")):
                    gen_kind.append("DB_DEFAULT_GENERATED")

                mapped_props = model_props.get(cn.lower(), [])
                ent_prop = mapped_props[0] if mapped_props else "Dynamic / SP-mapped"

                val_rules = []
                if not c.get("isNullable"):
                    val_rules.append("NOT NULL")
                if is_pk:
                    val_rules.append("PK")
                if is_uq:
                    val_rules.append("UNIQUE")
                for ck in t_cks:
                    if ck.get("columnName") == cn or (ck.get("definition") and cn in ck["definition"]):
                        val_rules.append(f"CHECK {ck['definition']}")

                col_obj = {
                    "columnId": f"COL-{svc_code}-{tname.upper()}-{cn.upper()}",
                    "tableId": tbl_id,
                    "serviceId": sm["serviceId"],
                    "databaseName": db_name,
                    "schemaName": sch,
                    "tableName": tname,
                    "ordinal": c["ordinal"],
                    "columnName": cn,
                    "entityProperty": ent_prop,
                    "clrType": map_clr_type(c),
                    "databaseType": format_db_type(c),
                    "baseType": c["baseType"],
                    "length": c.get("lengthSpec") or "-",
                    "precision": c.get("precision") if c["baseType"] in ("decimal", "numeric", "float", "real") else "-",
                    "scale": c.get("scale") if c["baseType"] in ("decimal", "numeric", "datetime2") else "-",
                    "nullable": bool(c.get("isNullable")),
                    "defaultValue": c.get("defaultDefinition") or "-",
                    "isPk": is_pk,
                    "fkTarget": fk_target or "-",
                    "isUnique": is_uq,
                    "isIndexed": is_idx,
                    "generated": "; ".join(gen_kind) if gen_kind else "-",
                    "sensitive": sens,
                    "sensitiveClassification": sens_cls,
                    "sensitiveProtection": sens_prot,
                    "description": describe_column(c, tname, is_pk, fk_target),
                    "validation": "; ".join(val_rules) if val_rules else "Optional",
                    "example": synthetic_example(c, tname),
                    "evidence": f"{db_name}.sys.columns ({fq}.{cn}, {db_ver})",
                    "verificationStatus": db_ver,
                }
                table_cols.append(col_obj)
                canonical["columns"].append(col_obj)

            tbl_obj = {
                "tableId": tbl_id,
                "serviceId": sm["serviceId"],
                "serviceName": sm["name"],
                "databaseName": db_name,
                "schemaName": sch,
                "tableName": tname,
                "fullName": fq,
                "entityName": tname.rstrip("s") if not tname.endswith("ss") else tname,
                "ownerService": sm["name"],
                "businessDescription": TABLE_DESC_MAP.get(fq, f"Bảng dữ liệu nghiệp vụ {fq} thuộc {sm['name']} ({db_name})."),
                "dataClassification": classify_table(tname, sch),
                "isAggregateRoot": tname in ("Users", "Organizations", "Roles", "Products", "Categories", "Warehouses", "InventoryBalances", "InventoryDocuments", "SalesOrders", "Payments", "Suppliers", "PurchaseOrders", "Customers", "EcosystemLoyaltyWallets", "Notifications", "StoredFiles", "TenantSubscriptions", "ApprovalRequests", "JournalEntries", "TestCases", "TestRuns", "Defects"),
                "primaryKey": ", ".join(pk_cols) if pk_cols else "NONE",
                "foreignKeyCount": len(t_fks),
                "uniqueCount": len(t_uqs),
                "checkCount": len(t_cks),
                "defaultCount": len(t_dfs),
                "indexCount": len(t_idxs),
                "columnCount": len(table_cols),
                "approxRowCount": t.get("approxRowCount"),
                "tenantIsolation": "OrganizationId Column (App/SP Filter)" + (" + SQL RLS (Fail-Open)" if fq == "cat.Products" else "") if has_tenant else "Shared / Child-via-FK / Global",
                "softDelete": "IsDeleted (Soft Delete)" if has_soft_del else ("IsActive Flag (Logical Deactivation)" if has_active else "None (Append-only or Hard/Status-based)"),
                "auditFields": ", ".join(audit_cols) if audit_cols else "None",
                "concurrencyControl": "Optimistic Lock (ROWVERSION)" if has_rv else "Pessimistic/SP-level or None",
                "containsSensitiveData": has_sensitive,
                "retentionPolicy": "UNKNOWN (Chưa định nghĩa chính sách Retention/Archiving tự động trong DB/Worker)",
                "readWritePattern": "Append-Only (Immutable Trigger)" if tname in ("AuthorizationAuditLogs", "AuditLogs") and sch in ("iam", "aud") else ("Read-Heavy" if classify_table(tname, sch).startswith(("Master", "Reference", "Configuration", "Read Model")) else "Read/Write OLTP"),
                "ddlSourcePaths": ddl_refs if ddl_refs else [sm["sqlPrimaryFiles"][0] if sm["sqlPrimaryFiles"] else "Runtime Catalog Only (SSMS)"],
                "verificationStatus": db_ver,
                "knownIssues": (
                    "SSMS Diagram pollution — không thuộc thiết kế nghiệp vụ." if tname == "sysdiagrams" else (
                        "RLS Predicate sec.fn_TenantAccessPredicate đang Fail-Open khi SESSION_CONTEXT IS NULL." if fq == "cat.Products" else (
                            "19 bản ghi Pending chưa có OutboxRelayWorker xử lý." if db_name == "Shop_InventoryDb" and fq == "msg.OutboxMessages" else (
                                "13/13 dòng tại runtime có UnitCostSnapshot IS NULL (fallback 0.72)." if fq == "ord.SalesOrderLines" else (
                                    "11/55,675 dòng có tồn > 0 nhưng AvgCost = 0." if fq == "inv.InventoryBalances" else (
                                        "SecretBase32 lưu plaintext VARCHAR, chưa mã hóa Field-Level." if fq == "iam.UserMfaMethods" else "None verified"
                                    )
                                )
                            )
                        )
                    )
                ),
                "columns": table_cols,
            }
            db_tables.append(tbl_obj)
            canonical["tables"].append({k: v for k, v in tbl_obj.items() if k != "columns"})

        # Database inventory summary
        kcs = raw_db.get("keyConstraints") or []
        pk_cnt = sum(1 for k in kcs if k["constraintType"] == "PRIMARY_KEY_CONSTRAINT")
        uq_cnt = sum(1 for k in kcs if k["constraintType"] == "UNIQUE_CONSTRAINT")
        db_files = raw_db.get("files") or []
        data_mb = sum(f["sizeMb"] for f in db_files if f["fileType"] == "ROWS")
        log_mb = sum(f["sizeMb"] for f in db_files if f["fileType"] == "LOG")
        db_entry = {
            "databaseId": sm["dbId"],
            "databaseName": db_name,
            "ownerService": sm["name"],
            "serviceId": sm["serviceId"],
            "dbms": "Microsoft SQL Server",
            "dbmsVersion": raw_db.get("serverProductVersion", "15.0.2000.5"),
            "dbmsEdition": raw_db.get("serverEdition", "Express Edition (64-bit)"),
            "provider": "Microsoft.Data.SqlClient 6.1.4 + Dapper 2.1.66 (Zero Inline T-SQL / 100% Stored Procedures)",
            "compatibilityLevel": raw_db.get("compatibilityLevel"),
            "collation": raw_db.get("collationName"),
            "recoveryModel": raw_db.get("recoveryModel"),
            "dataSizeMb": data_mb,
            "logSizeMb": log_mb,
            "schemas": [s["schemaName"] for s in (raw_db.get("schemas") or [])],
            "schemaCount": len(raw_db.get("schemas") or []),
            "dbContext": sm["dbContext"],
            "migrationVersion": "V6.4 (deploy.manifest.json + SQL/Table/01..13 + SQL/Func/02..08)" if db_name != "Shop_QaDb" else "Migration 01+02 (QA/sql/migrations & procedures)",
            "tableCount": len(db_tables),
            "columnCount": db_col_count,
            "pkCount": pk_cnt,
            "uniqueCount": uq_cnt,
            "fkCount": len(raw_db.get("foreignKeys") or []),
            "checkCount": len(raw_db.get("checkConstraints") or []),
            "defaultCount": len(raw_db.get("defaultConstraints") or []),
            "constraintCount": len(db_constraints),
            "indexCount": len(db_indexes),
            "procedureCount": len(raw_db.get("procedures") or []),
            "viewCount": len(raw_db.get("views") or []),
            "functionCount": len(raw_db.get("functions") or []),
            "triggerCount": len(raw_db.get("triggers") or []),
            "tvpCount": len(raw_db.get("tableTypes") or []),
            "rlsPolicyCount": len(raw_db.get("securityPolicies") or []),
            "procedures": [f"{p['schemaName']}.{p['procedureName']}" for p in (raw_db.get("procedures") or [])],
            "views": [f"{v['schemaName']}.{v['viewName']}" for v in (raw_db.get("views") or [])],
            "functions": [f"{f['schemaName']}.{f['functionName']}" for f in (raw_db.get("functions") or [])],
            "triggers": [f"{tr['schemaName']}.{tr['triggerName']} ON {tr['tableName']}" for tr in (raw_db.get("triggers") or [])],
            "tableTypes": [f"{tt['schemaName']}.{tt['typeName']}" for tt in (raw_db.get("tableTypes") or [])],
            "rlsPolicies": raw_db.get("securityPolicies") or [],
            "dataClassification": sm["dataClassification"],
            "multiTenancy": "Shared Database / Shared Schema (OrganizationId discriminator)" + (" + Fail-Open RLS on cat.Products" if db_name == "Shop_CatalogDb" else "") if db_name != "Shop_QaDb" else "Single-Tenant / Platform-Scoped (Isolated QA)",
            "criticality": sm["criticality"],
            "backupStrategy": "UNKNOWN / NOT CONFIGURED (Recovery Model = SIMPLE trên SQL Server 2019 Express; không tìm thấy script/schedule backup tự động trong workspace)",
            "evidence": f"Live SQL Server ADMIN catalog ({db_ver}) + deploy.manifest.json" if db_ver == "VERIFIED_RUNTIME" else "QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql & 02_Shop_QaDb_StoredProcedures.sql (VERIFIED_MIGRATION)",
            "verificationStatus": db_ver,
        }
        canonical["databases"].append(db_entry)

        svc_schemas_out[sm["slug"]] = {
            "schemaVersion": DOC_VERSION,
            "generatedAtUtc": GENERATED_UTC,
            "service": svc_entry,
            "database": db_entry,
            "tables": db_tables,
            "constraints": db_constraints,
            "indexes": db_indexes,
            "relationships": db_relationships,
            "verificationStatus": db_ver,
        }

    # -----------------------------------------------------------------------
    # 4. Cross-Service Logical References Matrix (100% Verified from Source & SQL)
    # -----------------------------------------------------------------------
    cross_refs = [
        ("REL-XSVC-001", "ProductService", "cat.Products / cat.Categories / cat.Brands", "OrganizationId", "IdentityService", "iam.Organizations", "OrganizationId", "JWT org_id / X-Organization-Id (không gọi HTTP kiểm tra tồn tại khi ghi)", "Logical Reference", "Eventual / Static Seed", "Không có FK; nếu Org bị vô hiệu hóa dữ liệu catalog vẫn tồn tại", "SQL/Table/CatalogDb_01_Tables.sql; ERP.BuildingBlocks/Tenancy/TenantContext.cs"),
        ("REL-XSVC-002", "InventoryService", "inv.InventoryBalances / inv.InventoryDocuments / inv.Warehouses", "OrganizationId", "IdentityService", "iam.Organizations", "OrganizationId", "FK nội bộ tới bản sao cục bộ inv.Organizations (11 dòng)", "Local Replica (Seed only)", "Eventual (No live sync)", "Không có sự kiện đồng bộ khi Identity tạo Organization mới -> rủi ro FK miss tại InventoryDb", "SQL/Table/InventoryDb_01_Tables.sql; SQL/Table/01_MultiOrg_Tenant_Upgrade.sql"),
        ("REL-XSVC-003", "InventoryService", "inv.InventoryBalances / inv.CatalogVariantSnapshots", "VariantRef / ProductRef", "ProductService", "cat.ProductVariants / cat.Products", "ProductVariantId / ProductId", "Chụp bản sao CatalogVariantSnapshots + SP inv.usp_CatalogSnapshot_Upsert", "Snapshot / Manual API Sync + Seed", "Eventual (Manual/Seed)", "Nếu Product đổi tên/SKU ở CatalogDb không tự đồng bộ sang InventoryDb (chưa có Catalog Outbox)", "SQL/Table/05_V5_Events_Cogs_SupplierAp_Rls.sql:L495; InventoryBalanceService.cs:L253"),
        ("REL-XSVC-004", "OrderService", "ord.SalesOrders", "OrganizationId", "IdentityService", "iam.Organizations", "OrganizationId", "JWT org_id / TenantContextMiddleware", "Logical Reference", "Eventual", "Webhook IPN hiện enqueue OrderPaid với organizationId = Guid.Empty (PaymentAppService.cs:L209)", "API/ORDER_SERVICE/OrderService/Services/PaymentAppService.cs:L209"),
        ("REL-XSVC-005", "OrderService", "ord.SalesOrderLines", "VariantRef, WarehouseRef", "InventoryService", "inv.InventoryBalances", "VariantRef, WarehouseCode", "Synchronous HTTP Saga: POST /api/InventoryBalance/reserve, /issue, /release, /restock", "Synchronous HTTP + Compensating Calls", "Eventual (Saga)", "Compensation trong catch{} dạng best-effort; nếu mạng lỗi có thể để lại tồn giữ chỗ mồ côi", "API/ORDER_SERVICE/OrderService/Services/OrderAppService.cs:L94-L148, L252-L307"),
        ("REL-XSVC-006", "OrderService", "ord.SalesOrderLines", "UnitCostSnapshot", "InventoryService", "inv.InventoryBalances", "AvgCost", "Synchronous HTTP GET /api/InventoryBalance/avg-cost sau khi ShipAsync", "Synchronous HTTP (Best-effort)", "Eventual / Fallback 0.72", "Nếu lỗi hoặc chưa ship, UnitCostSnapshot = NULL (13/13 dòng hiện tại = NULL -> fallback 0.72*UnitPrice)", "API/ORDER_SERVICE/OrderService/Services/OrderAppService.cs:L281-L294"),
        ("REL-XSVC-007", "OrderService", "ord.SalesOrders", "CustomerRef", "CrmService", "crm.Customers", "CustomerCode / Phone / FullName", "Không validate khi tạo đơn; CrmService khớp chuỗi khi xử lý sự kiện OrderPaid", "Async HTTP Event Bridge (Outbox -> Inbox)", "Eventual", "Nếu CustomerRef không khớp CustomerCode/Phone/FullName -> bỏ qua không mở công nợ AR!", "SQL/Table/05_V5_Events_Cogs_SupplierAp_Rls.sql:L94-L102"),
        ("REL-XSVC-008", "OrderService", "msg.OutboxMessages (OrderPaid / OrderReturned)", "OrderNo, GrandTotal, PaidAmount, TaxAmount, CogsAmount", "AccountingService", "acc.JournalEntries / acc.JournalLines", "ReferenceNo (OrderNo)", "OutboxRelayWorker HTTP POST /api/accounting/events/order-paid & order-returned", "HTTP Event Bridge + msg.InboxMessages", "Eventual (At-most-once risk!)", "OutboxRelayWorker nuốt exception AccountingService trong catch{} rồi vẫn đánh dấu Processed -> nguy cơ mất bút toán GL!", "API/ORDER_SERVICE/OrderService/Workers/OrderBackgroundWorkers.cs:L114-L125, L158-L161"),
        ("REL-XSVC-009", "OrderService", "msg.OutboxMessages (OrderPaid / OrderReturned)", "OrderNo, OrganizationId, MessageId", "PlatformService", "ntf.Notifications", "ReferenceNo", "OutboxRelayWorker HTTP POST /api/notifications/events", "HTTP Event Bridge + msg.InboxMessages", "Eventual (Best-effort)", "Lỗi HTTP bị nuốt trong catch{}; bỏ qua thông báo nếu PlatformService offline", "API/ORDER_SERVICE/OrderService/Workers/OrderBackgroundWorkers.cs:L127-L154"),
        ("REL-XSVC-010", "InventoryService", "inv.InventoryDocuments", "BusinessDocNo (PO-...)", "PurchaseService", "pur.PurchaseOrders / pur.PurchaseOrderLines", "PoNo, VariantRef", "Synchronous HTTP POST /api/purchaseorders/record-receipt TRƯỚC khi ghi InventoryDb", "Synchronous HTTP", "Partial Failure Risk", "Nếu PurchaseService nhận xong nhưng InventoryDb fail -> PO đã cộng ReceivedQty & mở SupplierDebt dù kho chưa nhập!", "API/INVENTORY_SERVICE/InventoryService/Services/InventoryBalanceService.cs:L140-L166"),
        ("REL-XSVC-011", "PurchaseService", "pur.PurchaseOrderLines", "VariantRef, ProductRef", "ProductService", "cat.ProductVariants / cat.Products", "ProductVariantId / ProductId", "Lưu snapshot tên/SKU trên PO Line; không gọi HTTP kiểm tra Catalog khi tạo PO", "Logical Reference + Snapshot", "Eventual", "Không phát hiện VariantRef không tồn tại ở tầng DB", "SQL/Table/Purchase_Crm_01_Tables.sql; SQL/Func/06_Purchase.sql"),
        ("REL-XSVC-012", "PurchaseService", "pur.Suppliers / pur.PurchaseOrders / pur.SupplierDebts", "OrganizationId", "IdentityService", "iam.Organizations", "OrganizationId", "TenantContextMiddleware / JWT org_id", "Logical Reference", "Eventual", "Không có FK vật lý xuyên DB", "SQL/Table/12_V6_Strict_Tenant_Industry_Isolation.sql:L103-L157"),
        ("REL-XSVC-013", "CrmService", "crm.EcosystemLoyaltyWallets / EcosystemLoyaltyLedger", "EcosystemId, SourceOrganizationId", "IdentityService", "iam.Ecosystems / iam.Organizations", "EcosystemId / OrganizationId", "Logical Reference; OrderService hardcode EcosystemId = 79000000-...-0001!", "Logical Reference", "Eventual", "Hardcode EcosystemId trong PaymentAppService.cs:L148 và OrderAppService.cs:L386 gây sai lệch nếu có nhiều Ecosystem", "API/ORDER_SERVICE/OrderService/Services/PaymentAppService.cs:L148; OrderAppService.cs:L386"),
        ("REL-XSVC-014", "SettingsService", "cfg.TenantSettings / cfg.BranchSettings / cfg.TenantFeatures / cfg.UserSettings", "OrganizationId, BranchCode, UserId", "IdentityService", "iam.Organizations / iam.Users", "OrganizationId / UserId", "JWT Claims (org_id, sub) tại Controller", "Logical Reference", "Eventual", "Cache cfg:eff TTL 3 phút cục bộ IMemoryCache", "API/SETTINGS_SERVICE/SettingsService/Services/SettingsAppService.cs:L49-L95"),
        ("REL-XSVC-015", "PlatformService", "sub.TenantSubscriptions / ntf.Notifications / fil.StoredFiles / wf.ApprovalRequests", "OrganizationId, ReferenceId, ReferenceNo", "IdentityService / All ERP Services", "iam.Organizations / Business Documents", "OrganizationId / DocId", "JWT org_id; ReferenceId dạng chuỗi mở", "Logical Reference", "Eventual", "Không kiểm tra tồn tại chứng từ gốc ở service nguồn", "SQL/Table/06_V6_PlatformDb_Level4.sql"),
        ("REL-XSVC-016", "AccountingService", "acc.JournalEntries", "OrganizationId, ReferenceNo", "IdentityService / OrderService", "iam.Organizations / ord.SalesOrders", "OrganizationId / OrderNo", "JWT org_id + Inbox MessageId idempotency", "Async Event Bridge + Logical Ref", "Eventual", "Chưa có cơ chế đối soát tự động (Reconciliation job) giữa OrderDb và AccountingDb", "SQL/Table/07_V6_AccountingDb_Level4.sql"),
        ("REL-XSVC-017", "IdentityService", "msg.OutboxMessages (UserSessionRevoked, RolePermissionsChanged)", "UserId, SessionId", "All 8 Downstream Services", "PermissionAuthorizationHandler (HybridCache)", "iam:revoked_sid:{sid}, iam:perm:{uid}", "IdentityOutboxWorker cập nhật HybridCache local + RabbitMQ HTTP API", "Broken Distributed Cache (IMemoryCache only!)", "Inconsistent (up to 15m lag)", "Các service khác KHÔNG kết nối Redis chung -> thu hồi phiên / đổi quyền KHÔNG có hiệu lực tức thời ở Order/Inventory/Accounting!", "IdentityOutboxWorker.cs:L46-L61; PermissionAuthorization.cs:L211-L263"),
        ("REL-XSVC-018", "ProductService", "cat.Products / cat.ProductVariants", "ProductId, SKU, Price", "Meilisearch (Non-Relational)", "Index: products", "productId", "MeilisearchSyncService HTTP POST (manual trigger / DRY_RUN default)", "Batch Push Sync", "Eventual (Manual)", "Tắt mặc định (Meilisearch:Enabled=false); không tự sync khi CRUD sản phẩm", "API/PRODUCT_SERVICE/ProductService/Services/MeilisearchSyncService.cs:L23-L48"),
        ("REL-XSVC-019", "Migration Script (12_V6)", "Shop_InventoryDb.inv.InventoryBalances & CatalogVariantSnapshots", "ProductRef / ProductId", "Shop_CatalogDb", "cat.Products", "ProductId, OrganizationId", "CROSS-DATABASE DIRECT SQL JOIN trong script migration!", "Direct Cross-DB Query (Migration only)", "Strong (Same SQL Instance)", "Vi phạm Database-per-Service isolation nếu tách các DB sang nhiều SQL Server instance độc lập", "SQL/Table/12_V6_Strict_Tenant_Industry_Isolation.sql:L54, L72"),
    ]
    for r in cross_refs:
        canonical["crossServiceReferences"].append({
            "refId": r[0], "sourceService": r[1], "sourceEntity": r[2], "sourceField": r[3],
            "targetService": r[4], "targetEntity": r[5], "targetField": r[6],
            "validationMethod": r[7], "syncMethod": r[8], "consistency": r[9],
            "failureHandling": r[10], "evidence": r[11], "verificationStatus": "VERIFIED_SOURCE",
        })
        canonical["relationships"].append({
            "relationshipId": r[0], "serviceId": "CROSS-SERVICE", "databaseName": f"{r[1]} -> {r[4]}",
            "sourceTable": f"{r[1]}:{r[2]}", "sourceColumns": r[3],
            "targetTable": f"{r[4]}:{r[5]}", "targetColumns": r[6],
            "cardinality": "N : 1 (Logical)", "optional": True, "kind": "Logical Cross-Service",
            "deleteBehavior": "NO_PHYSICAL_FK", "evidence": r[11], "verificationStatus": "VERIFIED_SOURCE",
        })

    # -----------------------------------------------------------------------
    # 5. Event Catalog (100% Verified)
    # -----------------------------------------------------------------------
    canonical["events"] = [
        {
            "eventId": "EVT-ORD-001", "eventName": "OrderPaid", "version": "1.0",
            "producer": "OrderService (PaymentAppService -> Shop_OrderDb.msg.OutboxMessages -> OutboxRelayWorker)",
            "consumers": "CrmService (/api/events/order-paid), AccountingService (/api/accounting/events/order-paid), PlatformService (/api/notifications/events), RabbitMQ (amq.topic nếu bật)",
            "trigger": "Sau khi ghi nhận thanh toán thành công (RecordPaymentAsync) hoặc nhận Webhook IPN thành công (HandleWebhookAsync)",
            "payload": "{ messageId, orderNo, organizationId, organizationCode, ecosystemId, customerIdentityRef, customerName, grandTotal, paidAmount, taxAmount, cogsAmount, paymentMethod }",
            "topicQueue": "RabbitMQ exchange amq.topic routingKey='OrderPaid' + Direct HTTP Event Bridge",
            "ordering": "FIFO best-effort theo OutboxMessageId (polling 15s, batch 50)",
            "retry": "Tối đa 5 lần (DeadLetter sau 5 lỗi tại OrderDb.msg.OutboxMessages) — NHƯNG lỗi HTTP tới Accounting/Platform/CRM bị nuốt và vẫn mark Processed!",
            "idempotency": "msg.InboxMessages (PK MessageId) tại Shop_CrmDb, Shop_AccountingDb, Shop_PlatformDb",
            "dlq": "Status='DeadLetter' trong Shop_OrderDb.msg.OutboxMessages (không có RabbitMQ DLX/DLQ)",
            "evidence": "PaymentAppService.cs:L141-L157, L204-L218; OrderBackgroundWorkers.cs:L100-L165",
            "verificationStatus": "VERIFIED_SOURCE",
        },
        {
            "eventId": "EVT-ORD-002", "eventName": "OrderReturned", "version": "1.0",
            "producer": "OrderService (OrderAppService.CreateReturnAsync -> Shop_OrderDb.msg.OutboxMessages -> OutboxRelayWorker)",
            "consumers": "CrmService (/api/events/order-returned -> Loyalty Clawback), AccountingService (/api/accounting/events/order-returned -> Bút toán đảo doanh thu), PlatformService (/api/notifications/events)",
            "trigger": "Sau khi tạo phiếu trả hàng SalesReturns thành công",
            "payload": "{ messageId, returnNo, orderNo, organizationId, organizationCode, ecosystemId, customerIdentityRef, refundAmount }",
            "topicQueue": "RabbitMQ exchange amq.topic routingKey='OrderReturned' + Direct HTTP Event Bridge",
            "ordering": "FIFO best-effort theo OutboxMessageId (polling 15s)",
            "retry": "Tương tự OrderPaid (lỗi HTTP consumer bị nuốt khi RabbitMQ/local publish trả true)",
            "idempotency": "msg.InboxMessages (PK MessageId) tại Shop_CrmDb, Shop_AccountingDb, Shop_PlatformDb",
            "dlq": "Status='DeadLetter' trong Shop_OrderDb.msg.OutboxMessages",
            "evidence": "OrderAppService.cs:L365-L392; OrderBackgroundWorkers.cs:L100-L165; 05_V5_Events_Cogs_SupplierAp_Rls.sql:L113-L167",
            "verificationStatus": "VERIFIED_SOURCE",
        },
        {
            "eventId": "EVT-IAM-001", "eventName": "UserSessionRevoked", "version": "1.0",
            "producer": "IdentityService (SP thu hồi phiên -> Shop_IdentityDb.msg.OutboxMessages -> IdentityOutboxWorker)",
            "consumers": "IdentityService local HybridCache (iam:revoked_sid:{sid}, TTL 30m) + RabbitMQ amq.topic (KHÔNG có consumer ở 8 service còn lại!)",
            "trigger": "Khi thu hồi phiên đăng nhập / phát hiện Refresh Token reuse / khóa tài khoản",
            "payload": "{ sessionId, userId, reason }",
            "topicQueue": "RabbitMQ exchange amq.topic routingKey='UserSessionRevoked'",
            "ordering": "Batch 50 mỗi 5 giây",
            "retry": "MarkOutboxProcessedAsync(outboxId, ok)",
            "idempotency": "Cache SET idempotent (iam:revoked_sid:{sid})",
            "dlq": "NOT CONFIGURED",
            "evidence": "IdentityOutboxWorker.cs:L46-L53; SQL/Table/08_V6_Iam_Security_Hardening.sql",
            "verificationStatus": "VERIFIED_SOURCE",
        },
        {
            "eventId": "EVT-IAM-002", "eventName": "RolePermissionsChanged", "version": "1.0",
            "producer": "IdentityService (SP đổi vai trò/quyền -> Shop_IdentityDb.msg.OutboxMessages -> IdentityOutboxWorker)",
            "consumers": "IdentityService local HybridCache (Remove iam:perm:{userId:N}) + RabbitMQ amq.topic (KHÔNG có consumer ở 8 service còn lại!)",
            "trigger": "Khi Admin thay đổi vai trò, quyền ghi đè hoặc phạm vi kho/chi nhánh của người dùng",
            "payload": "{ userId, roleId, permissionVersion }",
            "topicQueue": "RabbitMQ exchange amq.topic routingKey='RolePermissionsChanged'",
            "ordering": "Batch 50 mỗi 5 giây",
            "retry": "MarkOutboxProcessedAsync(outboxId, ok)",
            "idempotency": "Cache DELETE idempotent",
            "dlq": "NOT CONFIGURED",
            "evidence": "IdentityOutboxWorker.cs:L54-L61",
            "verificationStatus": "VERIFIED_SOURCE",
        },
        {
            "eventId": "EVT-INV-001", "eventName": "InventoryStockMovementEvents (Orphaned Outbox)", "version": "1.0",
            "producer": "InventoryService SPs (ghi vào Shop_InventoryDb.msg.OutboxMessages — 19 bản ghi đang Pending tại runtime!)",
            "consumers": "NONE — Không có BackgroundService / OutboxRelayWorker nào trong InventoryService đọc bảng này!",
            "trigger": "Khi phát sinh giao dịch nhập/xuất/giữ chỗ kho trong các SP của Shop_InventoryDb",
            "payload": "JSON snapshot biến động tồn kho trong Shop_InventoryDb.msg.OutboxMessages",
            "topicQueue": "UNCONSUMED (Stuck in Shop_InventoryDb.msg.OutboxMessages)",
            "ordering": "N/A (Never polled)",
            "retry": "None",
            "idempotency": "MessageId UNIQUE trong msg.OutboxMessages",
            "dlq": "None",
            "evidence": "Runtime audit: InvPendingOutbox=19; InventoryService/Program.cs (0 AddHostedService calls)",
            "verificationStatus": "VERIFIED_RUNTIME",
        },
    ]

    # -----------------------------------------------------------------------
    # 6. Business Rules Catalog (Verified from SQL THROW 500xx + CHECK + C# Domain)
    # -----------------------------------------------------------------------
    br_seed = [
        ("BR-IAM-001", "IdentityService", "Shop_IdentityDb", "iam.Users", "Anti-Account-Enumeration & Lockout", "Trả về thông báo lỗi đăng nhập chung cho mọi trường hợp sai mật khẩu/không tồn tại/bị khóa; ghi nhận số lần thất bại và khóa tài khoản tạm thời.", "POST /api/auth/login", "Username & Password không rỗng", "VerifyPassword PBKDF2-HMAC-SHA256 (100,000 iter) + IsLocked/LockedUntilUtc", "Application + DB SP (iam.usp_Auth_RecordLoginFailure)", "401 Unauthorized với GenericLoginError", "TEST-IAM-001", "AuthService.cs:L51-L70; JwtTokenService.cs:L166-L196"),
        ("BR-IAM-002", "IdentityService", "Shop_IdentityDb", "iam.RefreshTokens, iam.UserSessions", "Refresh Token Rotation & Reuse Detection", "Mỗi lần xoay Refresh Token phải vô hiệu hóa token cũ; nếu phát hiện tái sử dụng token đã thu hồi, lập tức thu hồi toàn bộ phiên và ném THROW 50008.", "POST /api/auth/refresh", "RefreshToken hợp lệ dạng SHA-256 hash", "Kiểm tra RevokedAtUtc / ReplacedByTokenId trong SP", "Database SP (iam.usp_Auth_RotateRefreshToken)", "Cấp cặp token mới hoặc thu hồi toàn bộ phiên (50008)", "TEST-IAM-002", "SQL/Func/02_Auth.sql:L221-L242; AuthService.cs:L221-L245"),
        ("BR-IAM-003", "IdentityService", "Shop_IdentityDb", "iam.Users, iam.Organizations, iam.Ecosystems", "Multi-Store Staff Isolation vs Customer Ecosystem SSO", "Tài khoản STAFF bị cô lập 100% theo OrganizationId; tài khoản CUSTOMER chỉ được đăng nhập liên cửa hàng khi cùng EcosystemId và CustomerAuthMode = ECOSYSTEM_SSO.", "POST /api/auth/login", "Có header X-Organization-Id hoặc OrganizationId trong request", "TenantAuthPolicy.EvaluateLoginScope()", "Application Domain (ERP.BuildingBlocks)", "Cho phép hoặc chặn (401 + Audit ACCESS_DENIED)", "TEST-IAM-003", "TenantAuthPolicy.cs:L18-L66; AuthService.cs:L112-L125"),
        ("BR-IAM-004", "IdentityService", "Shop_IdentityDb", "iam.UserPermissions, iam.RolePermissions, iam.UserRoleScopes", "Default Deny, Explicit DENY > ALLOW & Privilege Ceiling", "Mặc định từ chối; quyền DENY tường minh luôn ghi đè ALLOW; Admin không được tự sửa quyền bản thân và không được cấp quyền vượt quá tập quyền mình sở hữu (trừ SYS_ADMIN).", "Mọi API có [Authorize] & API gán quyền", "User đã xác thực JWT", "PermissionEvaluator.IsAuthorized / EvaluatePrivilegeCeiling / IsAuthorizedForTargetScope", "Application Security + DB SP (iam.usp_Iam_SetUserPermissionOverride)", "403 Forbidden nếu vi phạm", "TEST-IAM-004", "PermissionAuthorization.cs:L53-L155; IamAdminService.cs:L77-L111"),
        ("BR-IAM-005", "IdentityService", "Shop_IdentityDb", "iam.AuthorizationAuditLogs", "Immutable Security Audit Trail", "Cấm tuyệt đối mọi lệnh UPDATE hoặc DELETE trên bảng iam.AuthorizationAuditLogs bằng Trigger INSTEAD OF.", "UPDATE / DELETE trên iam.AuthorizationAuditLogs", "Bất kỳ kết nối SQL nào", "Trigger iam.TR_IAM_AuthAuditLogs_Immutable", "Database Trigger", "Từ chối giao dịch (THROW lỗi bất biến)", "TEST-IAM-005", "Shop_IdentityDb.sys.triggers (VERIFIED_RUNTIME); SQL/Table/08_V6_Iam_Security_Hardening.sql"),
        ("BR-IAM-006", "IdentityService", "Shop_IdentityDb", "iam.UserMfaMethods, iam.UserRecoveryCodes", "TOTP MFA & One-Time Recovery Codes", "Nếu tài khoản đã bật MFA (IsEnabled=1), đăng nhập bắt buộc phải có mã TOTP 6 số hợp lệ hoặc Recovery Code dùng 1 lần (lưu SHA-256).", "POST /api/auth/login", "mfa.IsEnabled = 1", "TotpHelper.VerifyTotp / ConsumeRecoveryCodeAsync", "Application + Database SP", "Trả MfaRequired=true nếu thiếu mã, 401 nếu sai", "TEST-IAM-006", "AuthService.cs:L73-L100"),
        ("BR-CFG-001", "SettingsService", "Shop_SettingsDb", "cfg.SettingDefinitions, cfg.SystemSettings, cfg.TenantSettings, cfg.BranchSettings, cfg.UserSettings", "5-Level Hierarchical Setting Resolution", "Giải quyết giá trị thiết lập theo thứ tự ưu tiên: User > Branch > Tenant > System > Default, tuân thủ cờ IsTenantOverridable / IsBranchOverridable / IsUserOverridable.", "GET /api/settings/effective & PUT /api/settings/*", "ScopeLevel hợp lệ (SYSTEM|TENANT|BRANCH|USER)", "SettingsInheritanceResolver.Resolve & SP cfg.usp_Settings_UpsertBatch (THROW 50002)", "Application + Database SP", "Chặn ghi đè chính sách bảo mật ở cấp thấp hơn", "TEST-CFG-001", "SettingsAppService.cs:L15-L33; SQL/Func/08_Settings.sql:L122-L208"),
        ("BR-CAT-001", "ProductService", "Shop_CatalogDb", "cat.Products, cat.Categories", "Unique ProductCode & Strict Active Default", "ProductCode chuẩn hóa chữ hoa không trùng (THROW 50003); cat.usp_Product_GetAll mặc định @IsActive=1 để ẩn sản phẩm khác ngành; Category không được là cha của chính nó.", "POST/PUT /api/products & /api/categories", "CategoryId tồn tại", "MasterDataValidator + SP cat.usp_Product_Create / cat.usp_Category_Update", "Application + Database SP + Unique Index", "50003 Conflict / 50002 ValidationError", "TEST-CAT-001", "SQL/Table/13_V6_MasterData_Business_Enrichment.sql:L549,L578,L798; ProductCatalogService.cs:L50-L85"),
        ("BR-CAT-002", "ProductService", "Shop_CatalogDb", "cat.ProductUnitConversions, cat.Units", "Bidirectional Multi-Hop Unit Conversion (BFS)", "Hệ số quy đổi (MultiplyValue) phải > 0, FromUnitId != ToUnitId; hỗ trợ tìm đường quy đổi đa cấp 2 chiều bằng thuật toán BFS (VD: CARTON <-> PACK <-> CAN).", "POST /api/products/{id}/unit-conversions & GET convert", "Qty > 0", "ProductCatalogService.UpsertUnitConversionAsync & ConvertUnitAsync", "Application + Database SP", "Trả hệ số quy đổi chính xác 6 chữ số thập phân", "TEST-CAT-002", "ProductCatalogService.cs:L134-L231"),
        ("BR-CAT-003", "ProductService", "Shop_CatalogDb", "cat.Categories", "Default VAT Rate Bounds (0%–100%)", "Thuế suất GTGT mặc định của danh mục phải nằm trong khoảng [0, 100].", "POST/PUT /api/categories", "DefaultVatRate được cung cấp", "IF @DefaultVatRate < 0 OR @DefaultVatRate > 100 THROW 50002", "Database SP (cat.usp_Category_Create/Update)", "Chặn thuế suất âm hoặc > 100%", "TEST-CAT-003", "SQL/Table/13_V6_MasterData_Business_Enrichment.sql:L495,L539"),
        ("BR-CAT-004", "ProductService", "Shop_CatalogDb", "cat.PricingFormulas", "Dynamic Formula Pricing Evaluation", "Tính giá bán tự động theo công thức ngành hàng (VD: trang sức vàng bạc tính theo trọng lượng x giá vàng + tiền công) bằng FormulaPricingEngine.", "POST /api/pricing/calculate", "FormulaExpression hợp lệ", "FormulaPricingEngine (ERP.BuildingBlocks)", "Application + Database Config", "Giá tính toán không âm, có thể audit", "TEST-CAT-004", "API/INFRASTRUCTURE/ERP.BuildingBlocks/Pricing/FormulaPricingEngine.cs; SQL/Table/11_V6_Category_And_Formula_Pricing.sql"),
        ("BR-INV-001", "InventoryService", "Shop_InventoryDb", "inv.InventoryBalances, msg.InboxMessages", "Anti-Oversell Stock Invariant & Pessimistic Locking", "QtyOnHand >= 0, QtyReserved >= 0, QtyReserved <= QtyOnHand, QtyAvailable = QtyOnHand - QtyReserved >= 0. Mọi Reserve/Release/Issue khóa dòng WITH (UPDLOCK, HOLDLOCK) và chống lặp bằng MessageId trong msg.InboxMessages.", "POST /api/InventoryBalance/reserve, release, issue", "Qty > 0, MessageId != Guid.Empty", "CHECK constraints + SP UPDLOCK/HOLDLOCK + InboxMessages", "Database CHECK + Database SP", "Chặn bán vượt tồn kho kể cả dưới tải đồng thời cao (THROW 50002)", "TEST-INV-001", "SQL/Table/InventoryDb_01_Tables.sql; SQL/Func/05_Inventory_Api_Queries.sql; InventoryBalanceService.cs:L65-L119"),
        ("BR-INV-002", "InventoryService", "Shop_InventoryDb", "inv.InventoryBalances, inv.InventoryDocuments, inv.InventoryTxnLines", "Moving Weighted Average Cost (MWAC) Valuation", "Khi nhập kho PO (CreateReceiptPoAsync), cập nhật AvgCost theo công thức bình quân gia quyền di động và ghi sổ thẻ kho trong cùng 1 transaction (SET XACT_ABORT ON).", "POST /api/InventoryBalance/receipt-po", "Lines không rỗng, LineQty > 0, UnitCost >= 0", "SP inv.usp_ReceiptPo_Create (TVP inv.tt_ReceiptLine)", "Database SP", "Cập nhật QtyOnHand, AvgCost, InventoryDocuments, InventoryTxns nguyên tử", "TEST-INV-002", "SQL/Func/06_InventoryReceipt_Procedures.sql; InventoryBalanceService.cs:L121-L176"),
        ("BR-INV-003", "InventoryService", "Shop_InventoryDb", "inv.StockTransfers, inv.InventoryBalances", "Two-Step Stock Transfer Integrity", "Kho nguồn không được trùng kho đích; số lượng chuyển > 0; kho nguồn phải đủ tồn khả dụng khi xuất điều chuyển (Transfer-Out) trước khi kho đích nhận (Transfer-In).", "POST /api/transfers & complete", "FromWarehouse != ToWarehouse, Qty > 0", "SP inv.usp_StockTransfer_CreateOut / CompleteIn (THROW 50002)", "Database SP", "Bảo toàn tổng tồn kho toàn hệ thống trong quá trình chuyển kho", "TEST-INV-003", "SQL/Table/04_V4_Workflows_Serial_Fefo_Reports.sql:L359-L380"),
        ("BR-INV-004", "InventoryService", "Shop_InventoryDb", "inv.SerialItems, inv.InventoryLots", "Serial/IMEI Uniqueness & FEFO Lot Allocation", "Mỗi Serial/IMEI duy nhất và chỉ được gán bán 1 lần; hàng quản lý lô (Mỹ phẩm/F&B) cấp phát ưu tiên hạn sử dụng gần nhất (FEFO).", "POST /api/serials/register, assign & /api/lots/allocate-fefo", "SerialNo không rỗng; Lot chưa hết hạn", "Unique Constraint SerialNo + SP FEFO sorting by ExpiryDate ASC", "Database Constraint + SP", "Ngăn bán trùng IMEI và giảm hao hụt hàng cận date", "TEST-INV-004", "SQL/Table/04_V4_Workflows_Serial_Fefo_Reports.sql; InventoryBalanceService.cs:L223-L245"),
        ("BR-ORD-001", "OrderService", "Shop_OrderDb", "ord.SalesOrders, ord.SalesOrderLines", "Idempotent Order Creation, Deadlock-Free Lock Order & Voucher Proration", "Chống tạo đơn lặp qua IdempotencyKey; sắp xếp dòng hàng theo (WarehouseRef, VariantRef) tăng dần trước khi gọi Reserve để tránh Deadlock; phân bổ chiết khấu cấp đơn xuống từng dòng (dồn dư vào dòng cuối).", "POST /api/orders", "Lines.Count > 0, Qty > 0, UnitPrice >= 0", "OrderAppService.CreateAsync + OrderDomainRules.ComputeLinesWithProration + SP ord.usp_Order_Create", "Application + Database Unique Index + SP", "Tổng NetLineTotal + ShippingFee khớp 100% GrandTotal; replay trả đơn cũ", "TEST-ORD-001", "OrderAppService.cs:L52-L149; OrderDomainRules.cs:L38-L82"),
        ("BR-ORD-002", "OrderService", "Shop_OrderDb", "ord.SalesOrders", "Order State Machine & Optimistic Concurrency (RowVersion)", "Mọi chuyển trạng thái đơn hàng phải tuân thủ đồ thị AllowedOrderTransitions (VD không hủy đơn đã COMPLETED); thao tác Cancel kiểm tra RowVersion và ném THROW 50009 khi xung đột đồng thời.", "POST /api/orders/{id}/cancel, ship, return", "Trạng thái hiện tại cho phép chuyển đổi", "OrderDomainRules.CanTransitionOrder + SP kiểm tra @RowVersion", "Application + Database SP", "Ngăn hủy đơn song song với xuất kho/thanh toán (400/409 Conflict)", "TEST-ORD-002", "OrderDomainRules.cs:L17-L32; SQL/Func/07_Sales.sql:L262"),
        ("BR-ORD-003", "OrderService", "Shop_OrderDb", "ord.SalesOrderLines, ord.ShipmentLines, ord.SalesReturnLines", "Shipment & Return Quantity Caps", "Tổng số lượng giao không vượt quá (Qty - ShippedQty - CancelledQty); tổng số lượng trả không vượt quá số lượng đã giao (THROW 50004).", "POST /api/orders/{id}/ship & /return", "Qty > 0", "OrderAppService.ShipAsync + SP ord.usp_Shipment_Create / ord.usp_SalesReturn_Create", "Application + Database SP", "Chặn giao vượt đơn hoặc trả vượt số đã giao", "TEST-ORD-003", "OrderAppService.cs:L230-L233; SQL/Func/07_Sales.sql:L360,L429"),
        ("BR-ORD-004", "OrderService", "Shop_OrderDb", "ord.Payments, ord.PaymentRefunds, ord.PaymentWebhookLogs", "Payment/Refund Idempotency, Refund Cap & Webhook HMAC Replay Protection", "Thanh toán/Hoàn tiền bắt buộc IdempotencyKey; tổng hoàn tiền <= tổng đã thu (THROW 50005); Webhook IPN xác thực HMAC-SHA256 (FixedTimeEquals), cửa sổ thời gian ±5 phút và chống trùng ProviderEventId.", "POST /api/payments, /refunds, /webhook", "Amount > 0; Header X-Webhook-Signature hợp lệ", "PaymentAppService + HmacSignatureHelper + SP ord.usp_Payment_*", "Application Security + Database SP + Unique Index", "Chống thu tiền/hoàn tiền lặp và chống giả mạo/replay webhook", "TEST-ORD-004", "PaymentAppService.cs:L35-L265; SecurityAndSearchHelpers.cs:L15-L29"),
        ("BR-PUR-001", "PurchaseService", "Shop_PurchaseDb", "pur.PurchaseOrders, pur.PurchaseOrderLines, pur.SupplierDebts", "Anti-Over-Receiving & Automatic AP Debt Creation", "Khi ghi nhận nhập kho PO (pur.usp_PurchaseOrder_RecordReceipt), chặn tuyệt đối ReceivedQty > OrderedQty (THROW 50002), khóa PO WITH (UPDLOCK, HOLDLOCK) và tự động tạo/cộng dồn công nợ phải trả NCC (pur.SupplierDebts).", "POST /api/purchaseorders/record-receipt", "PO chưa ở trạng thái CANCELLED/RECEIVED/CLOSED", "SP pur.usp_PurchaseOrder_RecordReceipt (TVP pur.tt_PoReceiptLine)", "Database SP", "Cập nhật trạng thái PO (PARTIALLY_RECEIVED/RECEIVED) và ghi AP Debt nguyên tử", "TEST-PUR-001", "SQL/Table/05_V5_Events_Cogs_SupplierAp_Rls.sql:L225-L298"),
        ("BR-PUR-002", "PurchaseService", "Shop_PurchaseDb", "pur.SupplierDebts, pur.SupplierDebtPayments", "Accounts Payable Overpayment Prevention", "Thanh toán công nợ NCC phải > 0 và không vượt quá số dư còn lại (OriginalAmount - PaidAmount); khóa dòng WITH (UPDLOCK, HOLDLOCK).", "POST /api/suppliers/debts/{id}/pay", "PayAmount > 0", "SP pur.usp_SupplierDebt_Pay (THROW 50002)", "Database SP", "Cập nhật PaidAmount, Status (PARTIAL/PAID) và lưu lịch sử thanh toán", "TEST-PUR-002", "SQL/Table/05_V5_Events_Cogs_SupplierAp_Rls.sql:L334-L378"),
        ("BR-PUR-003", "PurchaseService", "Shop_PurchaseDb", "pur.Suppliers", "Supplier Master Data Validation", "SupplierCode duy nhất; CooperationStatus thuộc {ACTIVE, SUSPENDED, TERMINATED}; PaymentTermDays/CreditLimit/LeadTimeDays/MinOrderValue >= 0; Rating trong [1.0, 5.0].", "POST/PUT /api/suppliers", "SupplierName không rỗng", "MasterDataValidator + SP pur.usp_Supplier_Create/Update (THROW 50002/50003)", "Application + Database SP", "Đảm bảo chất lượng dữ liệu nhà cung cấp", "TEST-PUR-003", "SQL/Table/13_V6_MasterData_Business_Enrichment.sql:L201-L216; PurchaseAppService.cs:L47-L67"),
        ("BR-CRM-001", "CrmService", "Shop_CrmDb", "crm.EcosystemLoyaltyWallets, crm.EcosystemLoyaltyLedger, crm.CustomerDebts, msg.InboxMessages", "Idempotent OrderPaid Loyalty Earn & B2B AR Creation", "Tiêu thụ OrderPaid chống lặp qua msg.InboxMessages; tích điểm FLOOR(PaidAmount / 10,000) vào ví liên chuỗi (UPDLOCK, HOLDLOCK); nếu GrandTotal > PaidAmount tự mở công nợ phải thu AR (DueDate +30 ngày).", "POST /api/events/order-paid", "MessageId chưa tồn tại trong msg.InboxMessages", "SP crm.usp_Event_HandleOrderPaid", "Database SP", "Cộng điểm và ghi AR nguyên tử; message trùng trả AlreadyProcessed=1", "TEST-CRM-001", "SQL/Table/05_V5_Events_Cogs_SupplierAp_Rls.sql:L35-L108"),
        ("BR-CRM-002", "CrmService", "Shop_CrmDb", "crm.EcosystemLoyaltyWallets, crm.EcosystemLoyaltyLedger, msg.InboxMessages", "Idempotent OrderReturned Loyalty Clawback", "Khi trả hàng (OrderReturned), thu hồi CEILING(RefundAmount / 10,000) điểm từ ví liên chuỗi nhưng không trừ âm số dư (clamp về 0).", "POST /api/events/order-returned", "MessageId chưa tồn tại trong msg.InboxMessages", "SP crm.usp_Event_HandleOrderReturned", "Database SP", "Thu hồi điểm an toàn, chống âm số dư ví", "TEST-CRM-002", "SQL/Table/05_V5_Events_Cogs_SupplierAp_Rls.sql:L113-L167"),
        ("BR-CRM-003", "CrmService", "Shop_CrmDb", "crm.LoyaltyWallets, crm.CustomerDebts", "Non-Negative Loyalty Balance & AR Payment Validation", "Điểm thưởng không được quy đổi vượt số dư hiện có (THROW 50002); thu công nợ AR phải > 0 và không vượt số dư nợ.", "POST /api/loyalty/adjust & /api/customers/debts/{id}/pay", "PointsDelta != 0 / PayAmount > 0", "CrmAppService + SP crm.usp_Loyalty_Adjust / crm.usp_CustomerDebt_Pay", "Application + Database SP", "Chặn âm điểm thưởng và chặn thu vượt công nợ", "TEST-CRM-003", "SQL/Func/04_CRM.sql:L221-L289; CrmAppService.cs:L68-L82"),
        ("BR-PLT-001", "PlatformService", "Shop_PlatformDb", "fil.StoredFiles", "File Upload Security & SHA-256 Integrity", "Chỉ cho phép 11 định dạng tệp an toàn (.png,.jpg,.jpeg,.webp,.pdf,.xlsx,.xls,.csv,.xml,.txt,.docx), dung lượng tối đa 10 MB, tính SHA-256 hash lưu DB, hỗ trợ Soft Delete IsDeleted.", "POST /api/files/upload", "OrganizationId hợp lệ", "PlatformAppService.ValidateFileUpload + UploadFileAsync", "Application + Database SP", "Chặn tải tệp thực thi mã độc (.exe, .sh, .js)", "TEST-PLT-001", "PlatformAppService.cs:L12-L97"),
        ("BR-PLT-002", "PlatformService", "Shop_PlatformDb", "wf.ApprovalRequests, wf.ApprovalActions", "Single-Decision Approval Workflow Integrity", "Quyết định phê duyệt chỉ chấp nhận APPROVE hoặc REJECT; yêu cầu đã xử lý không thể quyết định lại lần thứ 2 (THROW 50002).", "POST /api/workflows/approvals/{id}/decide", "RequestId tồn tại", "SP wf.usp_Approval_Decide", "Database SP", "Ngăn phê duyệt trùng hoặc đổi trạng thái trái phép", "TEST-PLT-002", "SQL/Table/06_V6_PlatformDb_Level4.sql:L605-L622"),
        ("BR-ACC-001", "AccountingService", "Shop_AccountingDb", "acc.JournalEntries, acc.JournalLines, acc.ChartOfAccounts", "TT200 Double-Entry Accounting Balance Invariant", "Mọi bút toán Sổ cái phải có >= 2 dòng, mỗi dòng chỉ có Nợ hoặc Có > 0, mọi AccountCode phải tồn tại trong acc.ChartOfAccounts, và bắt buộc SUM(DebitAmount) == SUM(CreditAmount) > 0.", "POST /api/accounting/journals & /events/order-paid, order-returned", "Lines.Count >= 2", "AccountingAppService.ValidateDoubleEntryBalance + SP acc.usp_Journal_Post (THROW 50001/50002) + CHECK", "Application + Database SP + CHECK", "Bảo toàn cân đối Sổ cái kép 100% (verified 0 unbalanced headers at runtime)", "TEST-ACC-001", "AccountingAppService.cs:L17-L53; SQL/Table/07_V6_AccountingDb_Level4.sql:L192-L198"),
        ("BR-QA-001", "ERP.QA", "Shop_QaDb", "aud.AuditLogs, qae.ExecutionJobs, qae.TestResults, qad.Defects", "QA Immutable Audit, Concurrent Lease Lock, Flaky Detection & Defect Deduplication", "aud.AuditLogs bất biến qua Trigger INSTEAD OF; Worker khóa Job bằng UPDLOCK, READPAST, ROWLOCK; tự phát hiện test flaky khi retry PASS sau FAIL; chống trùng Defect theo Fingerprint.", "QA Worker Execution & Audit Write", "Shop_QaDb hoặc JsonFileQaRepository", "QA/sql/migrations/01 & procedures/02 + JsonFileQaRepository", "Database Trigger + SP (SQL) / Application (JsonFile)", "Đảm bảo toàn vẹn bằng chứng kiểm thử và chống mất lịch sử FAIL", "TEST-QA-001", "QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql:L314-L322; 02_Shop_QaDb_StoredProcedures.sql:L88-L206"),
    ]
    for b in br_seed:
        canonical["businessRules"].append({
            "ruleId": b[0], "service": b[1], "database": b[2], "relatedTables": b[3],
            "ruleName": b[4], "description": b[5], "trigger": b[6], "preconditions": b[7],
            "validation": b[8], "enforcementLayer": b[9], "expectedResult": b[10],
            "testCaseId": b[11], "evidence": b[12], "status": "ENFORCED", "verificationStatus": "VERIFIED_SOURCE",
        })

    # -----------------------------------------------------------------------
    # 7. Schema Drift Report (100% Verified)
    # -----------------------------------------------------------------------
    canonical["schemaDrifts"] = [
        {
            "driftId": "DRIFT-001", "category": "Deploy State Tracking Drift", "severity": "Medium",
            "database": "Shop_PurchaseDb, Shop_CatalogDb, Shop_InventoryDb, Shop_CrmDb",
            "object": "SQL/Table/13_V6_MasterData_Business_Enrichment.sql",
            "deployedState": "Các cột V6.4 (BillingEmail, DisplayOrder, AttributeSchemaJson, InventoryTrackingType, AllowNegativeStock, CompanyName...) ĐÃ TỒN TẠI trên SQL Server runtime ADMIN.",
            "sourceMigrationState": "Script được khai báo tại deploy.manifest.json:L40 nhưng VẮNG MẶT trong .deploy-state.json (chỉ ghi nhận 30 file hash). Chứng tỏ script đã được chạy thủ công bên ngoài deploy-sql-and-seed.ps1.",
            "impact": "Lần chạy deploy-sql-and-seed.ps1 -OnlyChanged tiếp theo sẽ chạy lại script 13_V6 (an toàn nhờ idempotent nhưng làm sai lệch trạng thái theo dõi phiên bản).",
            "evidence": "deploy.manifest.json:L40; .deploy-state.json; live sys.columns verification",
            "verificationStatus": "VERIFIED_RUNTIME",
        },
        {
            "driftId": "DRIFT-002", "category": "SSMS Diagram Pollution in Runtime DBs", "severity": "Low",
            "database": "Shop_CatalogDb, Shop_InventoryDb",
            "object": "dbo.sysdiagrams (2 tables), dbo.fn_diagramobjects (2 functions), dbo.sp_*diagram* (14 SPs)",
            "deployedState": "Tồn tại 2 bảng dbo.sysdiagrams (1 dòng mỗi bảng), 2 scalar function và 14 stored procedure SSMS diagram trong runtime SQL Server.",
            "sourceMigrationState": "Không tồn tại trong bất kỳ file SQL DDL nào thuộc thư mục SQL/ hoặc C# Repository.",
            "impact": "Gây nhiễu thống kê schema (123 bảng thực tế vs 121 bảng nghiệp vụ), làm sai lệch so sánh schema tự động.",
            "evidence": "Shop_CatalogDb.sys.tables & Shop_InventoryDb.sys.tables (VERIFIED_RUNTIME)",
            "verificationStatus": "VERIFIED_RUNTIME",
        },
        {
            "driftId": "DRIFT-003", "category": "Orphaned / Uncalled Stored Procedures", "severity": "Low",
            "database": "Shop_InventoryDb, Shop_IdentityDb",
            "object": "5 SP legacy ở Shop_InventoryDb (từ SQL/Func/05_Inventory.sql không có trong deploy.manifest.json) + 5 SP legacy ở Shop_IdentityDb",
            "deployedState": "inv.usp_InventoryBalance_Ensure, inv.usp_InventoryTxn_Post, inv.usp_ManualIN_Create, inv.usp_ReservationLine_Commit, inv.usp_ReservationLine_Release và 5 SP iam.usp_*Scoped đang tồn tại trên runtime DB.",
            "sourceMigrationState": "SQL/Func/05_Inventory.sql KHÔNG nằm trong deploy.manifest.json; C# Repository của InventoryService & IdentityService KHÔNG gọi 10 SP này.",
            "impact": "Triển khai môi trường mới từ deploy.manifest.json sẽ KHÔNG có 5 SP Inventory legacy (drift giữa môi trường cũ và mới); tăng diện tích bảo trì.",
            "evidence": "deploy.manifest.json vs Shop_InventoryDb.sys.procedures & Shop_IdentityDb.sys.procedures",
            "verificationStatus": "VERIFIED_RUNTIME",
        },
        {
            "driftId": "DRIFT-004", "category": "Duplicate Script Entry in Deploy Manifest", "severity": "Low",
            "database": "All Multi-Store DBs",
            "object": "SQL/Table/03_MultiStore_SingleIndustry_Ecosystem.sql",
            "deployedState": "Đã triển khai trong .deploy-state.json (1 hash).",
            "sourceMigrationState": "deploy.manifest.json khai báo trùng lặp script 03_MultiStore_SingleIndustry_Ecosystem.sql tại dòng 28 và dòng 30 (trước và sau 02_Scraped_Catalog_Seed.sql).",
            "impact": "Làm tăng thời gian deploy khi chạy full deploy và gây nhầm lẫn thứ tự migration.",
            "evidence": "deploy.manifest.json:L28,L30",
            "verificationStatus": "VERIFIED_SOURCE",
        },
        {
            "driftId": "DRIFT-005", "category": "QA Audit Script Table Name Drift", "severity": "Medium",
            "database": "Shop_CatalogDb",
            "object": "cat.ProductAttributeValues (referenced in QA/automation/sql/readonly_integrity_audit.sql:L147)",
            "deployedState": "Bảng thực tế trong Shop_CatalogDb là cat.ProductAttributeMappings và cat.ProductVariantAttributeValues (KHÔNG có cat.ProductAttributeValues -> Msg 208 Invalid object name khi chạy audit!).",
            "sourceMigrationState": "QA/automation/sql/readonly_integrity_audit.sql:L147 truy vấn trực tiếp Shop_CatalogDb.cat.ProductAttributeValues.",
            "impact": "Script kiểm toán toàn vẹn read-only của QA bị lỗi ở bước cuối (section 8).",
            "evidence": "sqlcmd execution output: Msg 208 Invalid object name 'Shop_CatalogDb.cat.ProductAttributeValues'",
            "verificationStatus": "VERIFIED_RUNTIME",
        },
        {
            "driftId": "DRIFT-006", "category": "DBMS Version & Environment Parity Drift", "severity": "High",
            "database": "All 9 ERP Databases + Shop_QaDb",
            "object": "SQL Server 2019 Express (Local ADMIN) vs SQL Server 2022 Container (Docker Compose)",
            "deployedState": "Local runtime ADMIN chạy Microsoft SQL Server 2019 (RTM) 15.0.2000.5 Express Edition (giới hạn 10GB/DB, 1GB buffer pool, Recovery=SIMPLE). Shop_QaDb chưa triển khai trên SQL Server local (mặc định JsonFile).",
            "sourceMigrationState": "docker-compose.yml & QA/deployment/docker-compose.qa.yml khai báo mcr.microsoft.com/mssql/server:2022-latest; SqlQaStoredProcedureClient chỉ bọc 2/7 SP của Shop_QaDb.",
            "impact": "Chênh lệch tính năng/optimizer giữa SQL 2019 Express và SQL 2022; rủi ro chạm trần 10GB trên Express và lệch hành vi giữa JsonFile vs SqlServer ở QA.",
            "evidence": "SELECT @@VERSION on ADMIN; docker-compose.yml:L5; QA/src/ERP.QA.Infrastructure/QaInfrastructure.cs:L688-L718",
            "verificationStatus": "VERIFIED_RUNTIME",
        },
        {
            "driftId": "DRIFT-007", "category": "Infrastructure Stack Wiring Drift (Redis / RabbitMQ / Meilisearch)", "severity": "Critical",
            "database": "Cross-System Non-Relational Stores",
            "object": "Redis 7, RabbitMQ 3, Meilisearch v1.11",
            "deployedState": "Cấu hình container tồn tại trong docker-compose.yml, nhưng KHÔNG có dịch vụ .NET nào đăng ký IDistributedCache (Redis) trong Program.cs; RabbitMq:Enabled và Meilisearch:Enabled mặc định false.",
            "sourceMigrationState": "HybridCacheService thiết kế hỗ trợ Redis nhưng chạy 100% IMemoryCache cục bộ; không có AMQP consumer cho RabbitMQ.",
            "impact": "Thu hồi phiên/quyền không đồng bộ xuyên microservices; cache bị phân mảnh khi scale ngang nhiều instance.",
            "evidence": "Program.cs across all 10 API projects; HybridCacheService.cs; RabbitMqEventPublisher.cs:L32; MeilisearchSyncService.cs:L25",
            "verificationStatus": "VERIFIED_SOURCE",
        },
    ]

    # -----------------------------------------------------------------------
    # 8. Risk Register, Technical Debt & Gap Analysis Findings (100% Verified)
    # -----------------------------------------------------------------------
    canonical["risks"] = [
        ("RISK-SEC-001", "Critical", "Multi-Tenancy / Security", "Shop_CatalogDb + All 8 ERP DBs", "Fail-Open SQL RLS & Zero SESSION_CONTEXT Wiring", "sec.fn_TenantAccessPredicate trả về 1 (cho phép xem toàn bộ 43,235 sản phẩm của mọi tenant) khi SESSION_CONTEXT(N'OrganizationId') IS NULL; 0/10 service gọi sp_set_session_context; 8 DB còn lại không có RLS và không có BLOCK PREDICATE.", "Rò rỉ dữ liệu xuyên doanh nghiệp (Cross-Tenant Data Leak) nếu bất kỳ SP nào thiếu điều kiện WHERE @OrganizationId.", "SQL/Table/05_V5_Events_Cogs_SupplierAp_Rls.sql:L565-L579; Runtime audit: 43,235 rows visible with NULL context", "P0"),
        ("RISK-SEC-002", "Critical", "Security / Cache", "IdentityService + 8 Downstream Services", "Broken Cross-Service Session & Permission Revocation", "Redis IDistributedCache không được đăng ký ở bất kỳ service nào; 6 service không đăng ký IAppCacheService. Khi IdentityService thu hồi phiên (iam:revoked_sid:{sid}) hoặc đổi quyền, các service khác chỉ đọc IMemoryCache cục bộ hoặc claims JWT cũ -> token đã thu hồi vẫn dùng được tới 15 phút.", "Tài khoản bị khóa/thu hồi phiên vẫn có thể tạo đơn, xuất kho hoặc ghi sổ kế toán trong cửa sổ tối đa 15 phút.", "IdentityOutboxWorker.cs:L46-L61; PermissionAuthorization.cs:L211-L263; Program.cs (all services)", "P0"),
        ("RISK-TXN-001", "Critical", "Distributed Transactions", "OrderService -> CRM / Accounting / Platform", "Silent Loss of Downstream Events in OutboxRelayWorker & Non-Atomic Outbox Enqueue", "1) PaymentAppService & OrderAppService gọi EnqueueOutboxEventAsync ở giao dịch SQL RIÊNG sau khi đã commit thanh toán/trả hàng (và nuốt lỗi trong catch{}). 2) OutboxRelayWorker đánh dấu Outbox=Processed ngay cả khi HTTP Event Bridge tới CRM/Accounting/Platform thất bại. 3) HandleWebhookAsync gán cứng organizationId=Guid.Empty.", "Sai lệch nghiêm trọng giữa Sổ cái Kế toán (GL), điểm thưởng/công nợ CRM và Đơn hàng/Thanh toán mà không có cảnh báo hay tự động phục hồi.", "PaymentAppService.cs:L157-L162,L209; OrderBackgroundWorkers.cs:L100-L165", "P0"),
        ("RISK-OPS-001", "Critical", "Backup & Recovery", "All 9 Runtime ERP Databases", "No Automated Backup Strategy & SIMPLE Recovery Model on SQL Express", "Tất cả 9 DB vận hành ở Recovery Model = SIMPLE trên SQL Server 2019 Express (không hỗ trợ Transaction Log Backup / PITR); không có script/job sao lưu định kỳ, kiểm thử khôi phục hay định nghĩa RPO/RTO thực tế.", "Mất toàn bộ dữ liệu giao dịch tài chính/tồn kho nếu hỏng ổ cứng hoặc sự cố xóa nhầm dữ liệu.", "Live sys.databases (recovery_model_desc='SIMPLE'); workspace scan (0 backup scripts)", "P0"),
        ("RISK-SEC-003", "High", "Security / Access Control", "All 9 ERP Databases + Configs", "Missing Least-Privilege DB Accounts & Hardcoded Dev Fallback Secrets", "Tất cả 9 DB không có SQL User/Role riêng theo service (docker-compose dùng tài khoản sa cho cả 9 service; local dùng Integrated Security). Mã nguồn chứa chuỗi fallback secret mặc định (JWT, Webhook HMAC, Meilisearch, RabbitMQ, SA password trong compose) và Jwt:UseRsaSigning=false.", "Lộ một service dẫn tới toàn quyền sa trên mọi DB trên cùng SQL instance; rủi ro dùng nhầm dev secret nếu thiếu biến môi trường.", "sys.database_principals (0 custom users); docker-compose.yml; PermissionAuthorization.cs:L345; PaymentAppService.cs:L180; MeilisearchSyncService.cs:L27", "P0"),
        ("RISK-TXN-002", "High", "Data Integration", "InventoryService (Shop_InventoryDb)", "Orphaned Inventory Outbox Messages (No Relay Worker)", "Shop_InventoryDb.msg.OutboxMessages đang tồn đọng 19 bản ghi Status='Pending' tại runtime vì InventoryService không có bất kỳ BackgroundService nào đọc và phát hành Outbox.", "Các sự kiện biến động kho không bao giờ được phát hành; bảng Outbox phình to vô hạn theo thời gian.", "Runtime audit: InvPendingOutbox=19; InventoryService/Program.cs", "P1"),
        ("RISK-TXN-003", "High", "Distributed Transactions", "InventoryService -> PurchaseService & OrderService -> InventoryService", "Uncompensated Partial Failures in Synchronous HTTP Sagas", "1) CreateReceiptPoAsync gọi PurchaseService ghi nhận PO Receipt & tạo SupplierDebt TRƯỚC khi lưu InventoryDb (không có bù trừ nếu InventoryDb lỗi). 2) OrderAppService bù trừ Release/Restock dạng best-effort trong catch{} -> rủi ro kẹt tồn giữ chỗ hoặc lệch kho.", "Lệch số lượng đã nhập giữa PO/AP và Kho; kẹt QtyReserved hoặc mất tồn kho khi mạng chập chờn.", "InventoryBalanceService.cs:L140-L166; OrderAppService.cs:L139-L148,L298-L307,L420-L464", "P1"),
        ("RISK-DATA-001", "High", "Data Quality / Financial", "Shop_OrderDb & Shop_InventoryDb", "Missing Exact COGS Snapshots (13/13) & Zero-Cost Stock (11 rows)", "Tại runtime, 13/13 dòng SalesOrderLines có UnitCostSnapshot IS NULL (khiến báo cáo lãi gộp và bút toán GL rơi về hệ số ước tính 0.72 * UnitPrice); 11 dòng tồn kho có QtyOnHand > 0 nhưng AvgCost = 0.", "Sai lệch giá vốn hàng bán (COGS) và báo cáo kết quả kinh doanh (P&L) thực tế.", "Runtime integrity audit: LinesMissingExactCogs=13/13, ZeroCostWithStock=11/55675", "P1"),
        ("RISK-SEC-004", "High", "Data Protection / File Security", "Shop_IdentityDb & PlatformService", "Unencrypted MFA SecretBase32/PII & Missing Path Traversal Guard on File Download", "iam.UserMfaMethods.SecretBase32 lưu plaintext VARCHAR; PII (Phone/Email/IdentityNo/BankAccountNo) không mã hóa hoặc Dynamic Data Masking; PlatformAppService.ResolveFileForDownloadAsync chưa kiểm tra prefix Path.GetFullPath (khác với LocalEvidenceStore).", "Nếu lộ bản sao DB, kẻ tấn công có thể tạo mã TOTP hợp lệ; nguy cơ path traversal nếu StoredPath trong DB bị can thiệp.", "Shop_IdentityDb.sys.columns (SecretBase32); PlatformAppService.cs:L105-L113", "P1"),
        ("RISK-PERF-001", "Medium", "Performance & Scalability", "Shop_CatalogDb & Shop_InventoryDb", "SQL Server Express 10GB Limit, Large Unpartitioned Tables & Leading-Wildcard LIKE Search", "SQL Server 2019 Express giới hạn 10GB/DB và 1GB RAM; Shop_CatalogDb đã chiếm 328MB data + 584MB log (~103k ProductAttributeMappings, ~96k ProductImages, ~74k Variants). cat.usp_Product_GetAll sử dụng LIKE N'%' + @tok + N'%' (không dùng được B-Tree index seek) và 3 OUTER APPLY trên mỗi dòng khi Meilisearch bị tắt.", "Full Table Scan / CPU tăng cao khi catalog và đơn hàng mở rộng; nguy cơ chạm ngưỡng log/data Express.", "Live sys.database_files; SQL/Table/13_V6_MasterData_Business_Enrichment.sql:L645-L692", "P2"),
        ("RISK-GOV-001", "Medium", "Migration & Governance", "All Databases", "Ad-Hoc SQL Script Execution & Lack of Formal Versioned Migration Engine", "Hệ thống dùng deploy.manifest.json + .deploy-state.json (SHA-256) thay vì migration table chuẩn trên từng DB (chỉ Shop_IdentityDb có iam.MigrationHistory 1 dòng); xảy ra drift khi chạy thủ công 13_V6, trùng dòng manifest, còn SSMS sysdiagrams và 12_V6 có cross-DB JOIN.", "Khó kiểm soát rollback, khó tái dựng chính xác 100% môi trường mới hoặc tách các DB ra nhiều máy chủ độc lập.", "deploy.manifest.json; .deploy-state.json; 12_V6_Strict_Tenant_Industry_Isolation.sql:L54,L72", "P2"),
        ("RISK-GOV-002", "Medium", "Data Lifecycle / Retention", "All 10 Databases", "No Archiving, Retention Policy or Hard-Delete/Anonymization Workflow", "Chỉ 1 bảng duy nhất (fil.StoredFiles) có cờ IsDeleted; chưa có chính sách lưu trữ/xóa dữ liệu lịch sử (AuditLogs, OutboxMessages, InboxMessages, PaymentWebhookLogs, InventoryTxnLines) hay quy trình ẩn danh hóa PII theo yêu cầu tuân thủ.", "Phình to cơ sở dữ liệu theo thời gian và khó đáp ứng yêu cầu bảo vệ dữ liệu cá nhân (Nghị định 13/2023/NĐ-CP / GDPR).", "Schema scan across all 137 tables (1 table with IsDeleted, 0 archiving jobs)", "P2"),
        ("RISK-DATA-002", "Medium", "Multi-Store Data Integrity", "OrderService & CrmService", "Hardcoded EcosystemId in Event Payloads & Missing Organization Replica Sync", "PaymentAppService.cs:L148 & OrderAppService.cs:L386 hardcode EcosystemId = '79000000-0000-0000-0000-000000000001'; inv.Organizations là bản sao tĩnh không có luồng đồng bộ khi thêm tổ chức mới ở IdentityService.", "Sai ví điểm thưởng liên chuỗi nếu hệ thống mở rộng thêm Ecosystem thứ 2; lỗi FK khi mở cửa hàng mới ở InventoryService.", "PaymentAppService.cs:L148; OrderAppService.cs:L386; Shop_InventoryDb.inv.Organizations", "P2"),
        ("RISK-QA-001", "Low", "QA Platform Parity", "ERP.QA (Shop_QaDb)", "QA Platform SQL Adapter Incomplete (2/7 SPs) & Audit Script Drift", "SqlQaStoredProcedureClient mới bọc 2/7 SP của Shop_QaDb (mặc định dùng JsonFileQaRepository); readonly_integrity_audit.sql tham chiếu sai tên bảng cat.ProductAttributeValues.", "Chưa thể chuyển đổi toàn phần ERP.QA sang chế độ SQL Server 2022 ở production QA nếu không hoàn thiện SqlQaRepository.", "QA/src/ERP.QA.Infrastructure/QaInfrastructure.cs:L688-L718; readonly_integrity_audit.sql:L147", "P3"),
    ]

    canonical["technicalDebt"] = [
        ("TD-001", "OrderService", "Shop_OrderDb", "Dual-write không nguyên tử giữa giao dịch Payment/Return và msg.OutboxMessages", "High", "Chuyển lệnh INSERT msg.OutboxMessages vào bên trong cùng transaction của SP ord.usp_Payment_Record và ord.usp_SalesReturn_Create."),
        ("TD-002", "ERP.BuildingBlocks + All Services", "Redis 7", "HybridCacheService thiếu tích hợp StackExchangeRedis dù docker-compose đã khai báo Redis", "High", "Đăng ký AddStackExchangeRedisCache có điều kiện cấu hình cho toàn bộ 9 services để chia sẻ revocation & permission snapshot."),
        ("TD-003", "All 9 Services", "SQL Server RLS", "Thiếu DbConnection interceptor gọi sp_set_session_context('OrganizationId', ...)", "High", "Tạo TenantAwareSqlConnectionFactory trong ERP.BuildingBlocks thiết lập SESSION_CONTEXT trước mọi truy vấn và đổi RLS sang Fail-Closed + BLOCK PREDICATE."),
        ("TD-004", "InventoryService", "Shop_InventoryDb", "Chưa có OutboxRelayWorker cho Shop_InventoryDb.msg.OutboxMessages (19 Pending rows)", "Medium", "Thêm InventoryOutboxWorker hoặc loại bỏ ghi thừa nếu không có consumer, kèm cơ chế purge/archive Outbox."),
        ("TD-005", "Shop_CatalogDb & Shop_InventoryDb", "Schema Cleanliness", "Tồn tại SSMS dbo.sysdiagrams (2 bảng), 14 SP diagram và 10 SP legacy không còn được C# gọi", "Low", "Dọn dẹp đối tượng SSMS và đánh dấu/loại bỏ SP legacy sau khi rà soát không còn script phụ thuộc."),
        ("TD-006", "ERP.BuildingBlocks / RabbitMQ", "Messaging Transport", "RabbitMqEventPublisher gọi Management HTTP API thay vì AMQP client và thiếu AMQP Consumers", "Medium", "Chuyển sang AMQP client chuẩn (RabbitMQ.Client / MassTransit) kèm Dead-Letter Exchange và consumer độc lập theo từng service."),
        ("TD-007", "SQL Migration Scripts", "12_V6 & deploy.manifest.json", "Cross-DB JOIN trong 12_V6_Strict_Tenant_Industry_Isolation.sql và trùng mục 03_MultiStore trong manifest", "Medium", "Tách script dọn dữ liệu theo từng DB độc lập và khử trùng lặp trong deploy.manifest.json; đồng bộ lại .deploy-state.json."),
        ("TD-008", "OrderService / ProductService", "Cogs & Search", "Chụp UnitCostSnapshot best-effort (13/13 NULL) và Meilisearch tắt mặc định", "Medium", "Trả AvgCost trực tiếp trong response của API /issue để lưu đồng bộ vào SalesOrderLines; bật đồng bộ Meilisearch theo sự kiện CRUD."),
    ]

    # Map findings from risks + drifts for Gap Analysis
    for i, r in enumerate(canonical["risks"], 1):
        canonical["findings"].append({
            "findingId": f"FND-{i:03d}",
            "category": r[2],
            "service": r[3],
            "databaseObject": r[4],
            "currentState": r[5],
            "expectedState": f"TO-BE: Khắc phục triệt để theo chuẩn Enterprise ({r[8]}).",
            "evidence": r[7],
            "severity": r[1],
            "impact": r[6],
            "priority": r[8],
            "verificationStatus": "VERIFIED_RUNTIME" if "Runtime" in r[7] or "sys." in r[7] else "VERIFIED_SOURCE",
        })

    # -----------------------------------------------------------------------
    # 9. Database Test Cases Catalog (All 25 Required Categories!)
    # -----------------------------------------------------------------------
    test_specs = [
        ("TEST-SCH-001", "Schema Validation", "All Services", "All 10 DBs", "All 138 Tables", "BR-CAT-001", "P0", "Read-only catalog access", "Metadata snapshot JSON", "So sánh danh sách schema/table/column thực tế với canonical schema JSON", "100% bảng/cột khớp không thiếu đối tượng bắt buộc", "Yes (SQL/Python)", "runtime_metadata.json"),
        ("TEST-MAP-001", "Entity Mapping Validation", "All Services", "All 9 ERP DBs", "All 169 C# SP Calls", "BR-ORD-001", "P0", "C# Repositories + SQL catalog", "Source scan + sys.procedures", "Đối chiếu mọi tên SP và TVP được Dapper gọi trong C# với sys.procedures/sys.table_types", "0 SP gọi bị thiếu trên runtime DB (verified 0 missing)", "Yes (CI/Python)", "source_metadata.json"),
        ("TEST-PK-001", "Primary Key Test", "All Services", "All 10 DBs", "All 138 Tables", "BR-IAM-001", "P0", "sys.key_constraints", "Metadata query", "Kiểm tra 100% bảng nghiệp vụ có Primary Key và thử chèn PK trùng trên môi trường QA", "138/138 bảng có PK; chèn trùng ném lỗi 2627", "Yes (SQL)", "sys.key_constraints"),
        ("TEST-FK-001", "Foreign Key Test", "InventoryService", "Shop_InventoryDb", "inv.InventoryBalances, inv.InventoryTxnLines", "BR-INV-001", "P0", "QA isolated DB", "WarehouseId không tồn tại", "Thử ghi InventoryBalances với WarehouseId không tồn tại và kiểm tra is_not_trusted=0 cho cả 127 FK", "SQL Server từ chối vi phạm FK (547); 0 FK untrusted", "Yes (SQL)", "sys.foreign_keys"),
        ("TEST-UQ-001", "Unique Constraint Test", "ProductService", "Shop_CatalogDb", "cat.Products, cat.ProductVariants", "BR-CAT-001", "P1", "QA isolated DB", "ProductCode trùng lặp", "Gọi cat.usp_Product_Create 2 lần cùng ProductCode", "Lần 2 bị chặn với THROW 50003 / Unique violation", "Yes (xUnit/SQL)", "SQL/Table/13_V6:L798"),
        ("TEST-CK-001", "Check Constraint Test", "InventoryService", "Shop_InventoryDb", "inv.InventoryBalances", "BR-INV-001", "P0", "QA isolated DB", "QtyOnHand = -1 hoặc QtyReserved > QtyOnHand", "Kiểm tra 35 CHECK constraints toàn hệ thống và thử cập nhật vi phạm trên QA", "Bị chặn bởi CHECK constraint; 0 dòng vi phạm runtime", "Yes (SQL)", "readonly_integrity_audit.sql:L96"),
        ("TEST-DF-001", "Default Value Test", "PurchaseService", "Shop_PurchaseDb", "pur.Suppliers", "BR-PUR-003", "P2", "QA isolated DB", "Insert tối thiểu các cột NOT NULL", "Xác minh giá trị mặc định DB (LeadTimeDays=3, CooperationStatus='ACTIVE', DefaultPaymentMethod='BANK_TRANSFER')", "Các cột nhận đúng giá trị DEFAULT như spec", "Yes (SQL)", "SQL/Table/13_V6:L34-L41"),
        ("TEST-NUL-001", "Nullability Test", "AccountingService", "Shop_AccountingDb", "acc.JournalEntries, acc.JournalLines", "BR-ACC-001", "P1", "QA isolated DB", "OrganizationId=NULL hoặc AccountCode=NULL", "Thử ghi bút toán thiếu cột bắt buộc NOT NULL", "Bị chặn bởi ràng buộc NOT NULL / SP validation", "Yes (SQL)", "SQL/Table/07_V6_AccountingDb_Level4.sql"),
        ("TEST-BR-001", "Business Rule Test", "AccountingService", "Shop_AccountingDb", "acc.JournalEntries, acc.JournalLines", "BR-ACC-001", "P0", "ERP.QaAuditTests / QA DB", "Bút toán Nợ=100,000 Có=90,000", "Gọi ValidateDoubleEntryBalance & acc.usp_Journal_Post với bút toán lệch Nợ/Có", "Ném BusinessException / THROW 50002; 0 bút toán lệch trong DB", "Yes (xUnit/SQL)", "AccountingAppService.cs:L17-L36"),
        ("TEST-TXN-001", "Transaction Test", "InventoryService", "Shop_InventoryDb", "inv.InventoryDocuments, inv.InventoryTxns, inv.InventoryBalances", "BR-INV-002", "P0", "QA isolated DB", "Phiếu nhập 2 dòng trong đó dòng 2 sai UnitCost/Variant", "Gọi inv.usp_ReceiptPo_Create và kích hoạt lỗi ở dòng 2", "Toàn bộ transaction rollback (SET XACT_ABORT ON); 0 chứng từ mồ côi", "Yes (SQL)", "SQL/Func/06_InventoryReceipt_Procedures.sql"),
        ("TEST-CON-001", "Concurrency Test", "InventoryService & OrderService", "Shop_InventoryDb, Shop_OrderDb", "inv.InventoryBalances, ord.SalesOrders", "BR-INV-001, BR-ORD-002", "P0", "QA isolated DB + 20 luồng song song", "SKU tồn 5, 20 request reserve đồng thời mỗi request 1", "Bắn 20 request song song reserve + test hủy đơn trùng RowVersion", "Chỉ đúng 5 request thành công, QtyAvailable >= 0; xung đột hủy trả 50009", "Yes (k6/SQL)", "QA/automation/sql/isolated_sp_and_concurrency_suite.sql"),
        ("TEST-TNT-001", "Tenant Isolation Test", "ProductService & All Services", "Shop_CatalogDb + 8 DBs", "cat.Products, crm.Customers, pur.Suppliers", "BR-IAM-003", "P0", "Read-only SQL + JWT 2 Tenant khác nhau", "Tenant A token & Tenant B resource IDs", "Thử truy cập ID tài nguyên Tenant B bằng JWT Tenant A + chạy SELECT với SESSION_CONTEXT=NULL", "API chặn cross-tenant; ghi nhận lỗ hổng Fail-Open RLS khi SESSION_CONTEXT=NULL (hiện lộ 43,235 dòng)", "Yes (QA Probe)", "QA/src/ERP.QA.Infrastructure/QaInfrastructure.cs:L296-L307"),
        ("TEST-SEC-001", "Security Test", "IdentityService & ApiGateway", "Shop_IdentityDb", "iam.Users, iam.RefreshTokens", "BR-IAM-001, BR-IAM-002", "P0", "QA env", "Reuse revoked refresh token + truy cập /api/events qua Gateway", "Gửi lại refresh token cũ và gọi /api/events qua :5100", "Refresh reuse ném 50008 + thu hồi toàn bộ phiên; Gateway trả 403", "Yes (xUnit/API)", "ApiGateway/Program.cs:L103-L110; AuthService.cs:L241"),
        ("TEST-AUD-001", "Audit Test", "IdentityService & ERP.QA", "Shop_IdentityDb, Shop_QaDb", "iam.AuthorizationAuditLogs, aud.AuditLogs", "BR-IAM-005, BR-QA-001", "P0", "QA isolated DB", "Câu lệnh UPDATE & DELETE trên bảng Audit", "Thử UPDATE/DELETE 1 dòng trên AuthorizationAuditLogs và aud.AuditLogs", "Trigger INSTEAD OF chặn và ném lỗi (append-only)", "Yes (SQL)", "Shop_IdentityDb.sys.triggers; 01_Shop_QaDb_Schema_Tables.sql:L314"),
        ("TEST-LFC-001", "Data Lifecycle Test", "OrderService & PlatformService", "Shop_OrderDb, Shop_PlatformDb", "ord.SalesOrders, fil.StoredFiles", "BR-ORD-002, BR-PLT-001", "P1", "QA isolated DB", "Đơn RESERVED hết hạn + Soft delete file", "Chạy chu trình Created->Reserved->Shipped->Completed->Returned và SoftDeleteFileAsync", "Chuyển trạng thái hợp lệ ghi OrderStatusHistories; file đánh dấu IsDeleted=1", "Yes (Integration)", "OrderDomainRules.cs; PlatformAppService.cs:L115"),
        ("TEST-MIG-001", "Migration Test", "All Services", "All 9 ERP DBs", "deploy.manifest.json (32 scripts)", "BR-CAT-001", "P1", "Fresh empty SQL Server instance", "Chạy deploy-sql-and-seed.ps1 2 lần liên tiếp", "Xác minh tính rerunnable (idempotent) và không lỗi SQL khi chạy lần 2", "0 lỗi ở lần 1 và lần 2; mọi đối tượng tạo đầy đủ", "Yes (PowerShell)", "scripts/deploy-sql-and-seed.ps1"),
        ("TEST-BWC-001", "Backward Compatibility Test", "ProductService & PurchaseService", "Shop_CatalogDb, Shop_PurchaseDb", "cat.usp_Product_GetAll, pur.usp_Supplier_GetAll", "BR-CAT-001", "P1", "Old API client parameters", "Tập tham số V5/V6.0 không truyền tham số mới V6.4", "Gọi SP nâng cấp V6.4 chỉ truyền tham số cũ V5/V6.0 (dựa vào giá trị mặc định)", "SP thực thi thành công không lỗi thiếu tham số", "Yes (SQL)", "SQL/Table/13_V6_MasterData_Business_Enrichment.sql"),
        ("TEST-IDM-001", "Idempotency Test", "OrderService & CrmService", "Shop_OrderDb, Shop_CrmDb", "ord.SalesOrders, ord.Payments, msg.InboxMessages", "BR-ORD-001, BR-ORD-004, BR-CRM-001", "P0", "QA isolated DB", "Cùng 1 IdempotencyKey / MessageId gửi 2 lần", "Gọi CreateOrder, RecordPayment, CreateRefund, HandleOrderPaid 2 lần cùng UUID", "Lần 2 trả idempotentReplay=true / AlreadyProcessed=1, không ghi trùng", "Yes (API/SQL)", "PaymentAppService.cs:L58; 05_V5:L50"),
        ("TEST-EVT-001", "Event Integration Test", "OrderService -> CRM/Accounting/Platform", "Shop_OrderDb, Shop_CrmDb, Shop_AccountingDb", "msg.OutboxMessages -> msg.InboxMessages", "BR-CRM-001, BR-ACC-001", "P0", "Full stack QA", "Thanh toán 1 đơn hàng mới", "Chờ OutboxRelayWorker (15s) và kiểm tra điểm CRM, bút toán GL, thông báo Platform", "Tất cả 3 consumer ghi nhận đúng 1 lần kèm MessageId trong Inbox", "Yes (E2E)", "OrderBackgroundWorkers.cs:L100-L156"),
        ("TEST-DTX-001", "Distributed Transaction Test", "OrderService -> InventoryService", "Shop_OrderDb, Shop_InventoryDb", "ord.SalesOrders, inv.InventoryBalances", "BR-ORD-001", "P0", "QA stack với fault injection", "Đơn 2 dòng: dòng 1 đủ kho, dòng 2 hết kho", "Gọi POST /api/orders và kiểm tra compensation Release dòng 1", "Đơn không được tạo; QtyReserved dòng 1 được nhả về đúng ban đầu", "Yes (Integration)", "OrderAppService.cs:L92-L148"),
        ("TEST-CST-001", "Data Consistency Test", "OrderService & AccountingService", "Shop_OrderDb, Shop_AccountingDb", "ord.SalesOrderLines.UnitCostSnapshot, acc.JournalEntries", "BR-ACC-001", "P0", "Read-only SQL query", "Dữ liệu đơn hàng & bút toán Sổ cái hiện hành", "Chạy kiểm toán GL balance và kiểm tra tỷ lệ dòng thiếu UnitCostSnapshot", "0 UnbalancedHeaders, 0 HeaderVsLineMismatch; cảnh báo nếu LinesMissingExactCogs > 0", "Yes (SQL Read-Only)", "readonly_integrity_audit.sql:L72-L123"),
        ("TEST-REC-001", "Data Reconciliation Test", "PurchaseService & InventoryService", "Shop_PurchaseDb, Shop_InventoryDb", "pur.PurchaseOrderLines, pur.SupplierDebts, inv.InventoryDocuments", "BR-PUR-001", "P1", "Read-only SQL query", "Dữ liệu PO, GRN & SupplierDebts hiện hành", "Đối chiếu tổng ReceivedQty*UnitCost trên PO với tổng chứng từ nhập kho và SupplierDebts", "Sai lệch = 0 VND giữa Kho, PO và Công nợ phải trả AP", "Yes (SQL Read-Only)", "SQL/Table/05_V5:L252-L293"),
        ("TEST-PRF-001", "Performance Test", "ProductService & InventoryService", "Shop_CatalogDb, Shop_InventoryDb", "cat.Products (43k), inv.InventoryBalances (55k)", "BR-INV-001", "P1", "QA isolated env + k6", "Tìm kiếm từ khóa tiếng Việt + tải đồng thời reserve", "Đo p95 latency và kiểm tra execution plan cho cat.usp_Product_GetAll và inv.usp_InventoryBalance_GetPaged", "Ghi nhận baseline p95; phát hiện scan từ LIKE '%...%'", "Yes (k6/SQL)", "QA/automation/perf/k6-erp-enterprise-suite.js (referenced in QaInfrastructure.cs:L336)"),
        ("TEST-BKR-001", "Backup/Restore Test", "Operations / DBA", "All 9 ERP DBs", "Full + Log Backup -> Restore Drill", "BR-ACC-001", "P0", "Staging SQL Server (sau khi bật FULL recovery)", "Bản sao lưu Full + Diff + Transaction Log 9 DB", "Backup toàn bộ 9 DB và restore sang instance đích", "Restore thành công 9/9 DB, chạy readonly_integrity_audit đạt 0 lỗi toàn vẹn", "Manual / Scheduled Drill", "NOT EXECUTED (chưa cấu hình backup)"),
        ("TEST-DRF-001", "Schema Drift Test", "All Services", "All 10 DBs", "Deployed vs Migration vs Source", "BR-CAT-001", "P1", "Read-only catalog + repo scripts", "runtime_metadata.json + source_metadata.json", "Chạy docs/database/scripts/validation/validate_framework.py", "Báo cáo chính xác mọi bảng/cột/SP chênh lệch (VD DRIFT-001..DRIFT-007)", "Yes (Python CI)", "docs/database/scripts/validation/validate_framework.py"),
    ]
    for t in test_specs:
        canonical["testCases"].append({
            "testId": t[0], "category": t[1], "service": t[2], "database": t[3],
            "targetObject": t[4], "ruleId": t[5], "priority": t[6],
            "preconditions": t[7], "testData": t[8], "steps": t[9],
            "expectedResult": t[10], "automationCandidate": t[11], "evidence": t[12],
            "executionStatus": "NOT_EXECUTED (Specification Only — Read-Only Audit Executed Separately)",
        })

    # -----------------------------------------------------------------------
    # 10. Architecture Scorecard (Section 21 Formula & Weights)
    # -----------------------------------------------------------------------
    criteria = [
        ("Database Design", 15, 3.8, "VERIFIED_RUNTIME", "Database-per-Service tách bạch 9+1 DB, 100% bảng có PK, chuẩn hóa 3NF tốt kết hợp snapshot, 100% Stored Procedures & TVP; trừ điểm do 2 bảng SSMS sysdiagrams và vài cột thiếu audit/soft-delete thống nhất."),
        ("Data Integrity", 15, 3.7, "VERIFIED_RUNTIME", "127 FK + 35 CHECK + 39 UNIQUE + TT200 double-entry 0 lệch + 0 broken balance invariants; trừ điểm do 13/13 dòng đơn hàng thiếu UnitCostSnapshot và 11 dòng tồn kho AvgCost=0."),
        ("Service Isolation & Ownership", 15, 3.6, "VERIFIED_SOURCE", "Ranh giới sở hữu rõ ràng 1 DB / 1 Service, không có FK xuyên DB trong runtime app; trừ điểm do 12_V6 migration có cross-DB JOIN và inv.Organizations replica không có cơ chế đồng bộ tự động."),
        ("Security", 10, 2.5, "VERIFIED_RUNTIME", "Điểm mạnh: PBKDF2 100k, Refresh Rotation Reuse Detection, Immutable Audit Trigger, Gateway chặn /events. Trừ điểm nặng: không có least-privilege DB login (dùng sa ở compose), MFA SecretBase32 plaintext, hardcoded fallback secrets, UseRsaSigning=false, thiếu path traversal check tải file."),
        ("Multi-Tenancy", 10, 2.2, "VERIFIED_RUNTIME", "Có OrganizationId rộng rãi và TenantContextMiddleware ưu tiên JWT cho Staff; NHƯNG SQL RLS chỉ phủ 1/137 bảng (cat.Products), cấu hình Fail-Open (lộ 43,235 dòng khi NULL context), 0/10 service gọi sp_set_session_context và thiếu BLOCK PREDICATE."),
        ("Data Integration & Consistency", 10, 2.3, "VERIFIED_SOURCE", "Đã xây dựng bảng Outbox/Inbox và IdempotencyKey; NHƯNG Outbox enqueue ngoài transaction SQL, OutboxRelayWorker nuốt lỗi HTTP vẫn mark Processed, InventoryDb có 19 Outbox mồ côi không có worker, Redis & RabbitMQ chưa nối thật."),
        ("Performance", 10, 2.8, "INFERRED (Static Analysis + Catalog Sizes)", "Có 253 indexes, TVP set-based, QueryMultipleAsync giảm roundtrip; NHƯNG tìm kiếm catalog dùng LIKE '%...%' kèm 3 OUTER APPLY (Meilisearch tắt), SQL Express giới hạn 10GB/1GB RAM, chưa có execution plan / workload stats chính thức."),
        ("Migration & Operations", 5, 1.8, "VERIFIED_RUNTIME", "Script SQL rerunnable tốt qua deploy.manifest.json; NHƯNG Recovery Model=SIMPLE trên toàn bộ 9 DB, chưa có backup/restore tự động hay PITR, phát hiện drift 13_V6 với .deploy-state.json và lệch bản SQL 2019 vs 2022."),
        ("Data Governance", 5, 2.0, "VERIFIED_SOURCE", "Có quy chuẩn Rules.md và CI chặn inline T-SQL/SA password; NHƯNG thiếu chính sách Data Retention/Archiving, thiếu Data Classification & PII masking chính thức, thiếu reconciliation job xuyên service."),
        ("Testing & Documentation", 5, 3.5, "VERIFIED_SOURCE", "Có nền tảng ERP.QA chuyên biệt, ERP.UnitTests, ERP.QaAuditTests và readonly_integrity_audit.sql; trừ điểm do SqlQaStoredProcedureClient mới bọc 2/7 SP và audit script drift tên bảng ProductAttributeValues."),
    ]
    weighted_sum = sum(w * s for _, w, s, _, _ in criteria)
    total_weight = sum(w for _, w, _, _, _ in criteria)
    overall_score = round(weighted_sum / total_weight, 2)
    verified_weight = sum(w for _, w, _, st, _ in criteria if st.startswith("VERIFIED"))

    canonical["scorecard"] = {
        "formula": "Overall Score = SUM(Weight_i * MaturityScore_i) / SUM(Weight_i)  (Scale 0.00 - 5.00)",
        "totalWeightPercent": total_weight,
        "overallScore": overall_score,
        "maturityBand": "Level 2.9 — Cơ bản đến Khá về thiết kế lõi, còn lỗ hổng nghiêm trọng ở Multi-Tenancy RLS, Distributed Consistency & Backup Operations",
        "verifiedEvidenceWeightPercent": verified_weight,
        "inferredWeightPercent": total_weight - verified_weight,
        "unknownNotApplicableItems": [
            "Production Execution Plans / DMV Query Wait Stats (UNKNOWN — môi trường local không có tải production)",
            "Production Backup Retention & Offsite DR RPO/RTO SLA (UNKNOWN — chưa tồn tại cấu hình backup thực tế)",
            "Database Sharding & Read Replica Lag Metrics (NOT_APPLICABLE — kiến trúc hiện tại đơn instance SQL Server)",
        ],
        "criteria": [
            {"dimension": c[0], "weightPercent": c[1], "score": c[2], "weightedPoints": round(c[1] * c[2] / 100.0, 3), "verificationStatus": c[3], "rationale": c[4]}
            for c in criteria
        ],
    }

    # Global Totals Summary (Single Source of Truth!)
    rt_dbs = [d for d in canonical["databases"] if d["verificationStatus"] == "VERIFIED_RUNTIME"]
    qa_dbs = [d for d in canonical["databases"] if d["verificationStatus"] != "VERIFIED_RUNTIME"]
    canonical["totals"] = {
        "microservicesCount": len(canonical["services"]),
        "servicesWithDatabase": sum(1 for s in canonical["services"] if s["databaseName"]),
        "statelessServices": sum(1 for s in canonical["services"] if not s["databaseName"]),
        "nonServiceComponentsCount": len(canonical["nonServiceComponents"]),
        "nonRelationalStoresCount": len(canonical["nonRelationalStores"]),
        "databasesTotal": len(canonical["databases"]),
        "databasesRuntimeVerified": len(rt_dbs),
        "databasesMigrationVerified": len(qa_dbs),
        "schemasTotal": sum(d["schemaCount"] for d in canonical["databases"]),
        "schemasRuntime": sum(d["schemaCount"] for d in rt_dbs),
        "tablesTotal": len(canonical["tables"]),
        "tablesRuntime": sum(d["tableCount"] for d in rt_dbs),
        "tablesDomainOnly": sum(1 for t in canonical["tables"] if t["tableName"] != "sysdiagrams"),
        "columnsTotal": len(canonical["columns"]),
        "columnsRuntime": sum(d["columnCount"] for d in rt_dbs),
        "primaryKeysTotal": sum(d["pkCount"] for d in canonical["databases"]),
        "foreignKeysTotal": sum(d["fkCount"] for d in canonical["databases"]),
        "uniqueConstraintsTotal": sum(d["uniqueCount"] for d in canonical["databases"]),
        "checkConstraintsTotal": sum(d["checkCount"] for d in canonical["databases"]),
        "defaultConstraintsTotal": sum(d["defaultCount"] for d in canonical["databases"]),
        "constraintsTotal": len(canonical["constraints"]),
        "indexesTotal": len(canonical["indexes"]),
        "storedProceduresTotal": sum(d["procedureCount"] for d in canonical["databases"]),
        "viewsTotal": sum(d["viewCount"] for d in canonical["databases"]),
        "functionsTotal": sum(d["functionCount"] for d in canonical["databases"]),
        "triggersTotal": sum(d["triggerCount"] for d in canonical["databases"]),
        "tvpsTotal": sum(d["tvpCount"] for d in canonical["databases"]),
        "rlsPoliciesTotal": sum(d["rlsPolicyCount"] for d in canonical["databases"]),
        "relationshipsPhysical": sum(1 for r in canonical["relationships"] if r["kind"] == "Physical FK"),
        "relationshipsLogical": len(canonical["crossServiceReferences"]),
        "relationshipsTotal": len(canonical["relationships"]),
        "businessRulesTotal": len(canonical["businessRules"]),
        "eventsTotal": len(canonical["events"]),
        "testCasesTotal": len(canonical["testCases"]),
        "risksTotal": len(canonical["risks"]),
        "risksBySeverity": {
            sev: sum(1 for r in canonical["risks"] if r[1] == sev)
            for sev in ("Critical", "High", "Medium", "Low")
        },
        "technicalDebtTotal": len(canonical["technicalDebt"]),
        "schemaDriftsTotal": len(canonical["schemaDrifts"]),
        "findingsTotal": len(canonical["findings"]),
    }

    # Save canonical JSON to scratch
    SCRATCH.mkdir(parents=True, exist_ok=True)
    with open(SCRATCH / "canonical_metadata.json", "w", encoding="utf-8") as f:
        json.dump(canonical, f, indent=2, ensure_ascii=False)

    # Save per-service JSON schemas in docs/database/schemas/
    schemas_dir = DOCS_DB / "schemas"
    schemas_dir.mkdir(parents=True, exist_ok=True)
    for slug, sobj in svc_schemas_out.items():
        with open(schemas_dir / f"{slug}.schema.json", "w", encoding="utf-8") as f:
            json.dump(sobj, f, indent=2, ensure_ascii=False)

    # Save 7 CSV exports in docs/database/exports/
    exports_dir = DOCS_DB / "exports"
    exports_dir.mkdir(parents=True, exist_ok=True)

    def write_csv(filename: str, headers: list[str], rows: list[list]):
        with open(exports_dir / filename, "w", encoding="utf-8-sig", newline="") as f:
            w = csv.writer(f)
            w.writerow(headers)
            w.writerows(rows)

    write_csv(
        "database-inventory.csv",
        ["DatabaseId", "DatabaseName", "OwnerService", "DBMS", "DBMSVersion", "Provider", "Schemas", "DbContext", "MigrationVersion", "TableCount", "ColumnCount", "IndexCount", "FKCount", "SPCount", "DataClassification", "MultiTenancy", "Criticality", "BackupStrategy", "VerificationStatus"],
        [[d["databaseId"], d["databaseName"], d["ownerService"], d["dbms"], d["dbmsVersion"], d["provider"], "; ".join(d["schemas"]), d["dbContext"], d["migrationVersion"], d["tableCount"], d["columnCount"], d["indexCount"], d["fkCount"], d["procedureCount"], d["dataClassification"], d["multiTenancy"], d["criticality"], d["backupStrategy"], d["verificationStatus"]] for d in canonical["databases"]],
    )
    write_csv(
        "table-inventory.csv",
        ["TableId", "DatabaseName", "SchemaName", "TableName", "OwnerService", "DataClassification", "IsAggregateRoot", "PrimaryKey", "ColumnCount", "FKCount", "IndexCount", "ApproxRowCount", "TenantIsolation", "SoftDelete", "AuditFields", "ConcurrencyControl", "ContainsSensitiveData", "VerificationStatus", "KnownIssues"],
        [[t["tableId"], t["databaseName"], t["schemaName"], t["tableName"], t["ownerService"], t["dataClassification"], t["isAggregateRoot"], t["primaryKey"], t["columnCount"], t["foreignKeyCount"], t["indexCount"], "" if t["approxRowCount"] is None else t["approxRowCount"], t["tenantIsolation"], t["softDelete"], t["auditFields"], t["concurrencyControl"], t["containsSensitiveData"], t["verificationStatus"], t["knownIssues"]] for t in canonical["tables"]],
    )
    write_csv(
        "column-inventory.csv",
        ["ColumnId", "DatabaseName", "SchemaName", "TableName", "Ordinal", "ColumnName", "EntityProperty", "CLRType", "DatabaseType", "Length", "Precision", "Scale", "Nullable", "Default", "PK", "FKTarget", "Unique", "Indexed", "Generated", "Sensitive", "Description", "Validation", "Example", "Evidence"],
        [[c["columnId"], c["databaseName"], c["schemaName"], c["tableName"], c["ordinal"], c["columnName"], c["entityProperty"], c["clrType"], c["databaseType"], c["length"], c["precision"], c["scale"], c["nullable"], c["defaultValue"], c["isPk"], c["fkTarget"], c["isUnique"], c["isIndexed"], c["generated"], c["sensitive"], c["description"], c["validation"], c["example"], c["evidence"]] for c in canonical["columns"]],
    )
    write_csv(
        "relationship-inventory.csv",
        ["RelationshipId", "DatabaseName", "SourceTable", "SourceColumns", "TargetTable", "TargetColumns", "Cardinality", "Optional", "Kind", "DeleteBehavior", "Evidence", "VerificationStatus"],
        [[r["relationshipId"], r["databaseName"], r["sourceTable"], r["sourceColumns"], r["targetTable"], r["targetColumns"], r["cardinality"], r["optional"], r["kind"], r["deleteBehavior"], r["evidence"], r["verificationStatus"]] for r in canonical["relationships"]],
    )
    write_csv(
        "constraint-inventory.csv",
        ["ConstraintId", "DatabaseName", "SchemaName", "TableName", "ConstraintName", "Type", "Columns", "ReferencedTable", "ReferencedColumns", "DeleteBehavior", "UpdateBehavior", "Rule", "Evidence"],
        [[c["constraintId"], c["databaseName"], c["schemaName"], c["tableName"], c["constraintName"], c["type"], c["columns"], c["referencedTable"] or "-", c["referencedColumns"] or "-", c["deleteBehavior"] or "-", c["updateBehavior"] or "-", c["rule"], c["evidence"]] for c in canonical["constraints"]],
    )
    write_csv(
        "index-inventory.csv",
        ["IndexId", "DatabaseName", "SchemaName", "TableName", "IndexName", "IndexType", "KeyColumns", "IncludedColumns", "SortOrder", "Unique", "Filter", "QueryPurpose", "Evidence"],
        [[i["indexId"], i["databaseName"], i["schemaName"], i["tableName"], i["indexName"], i["indexType"], i["keyColumns"], i["includedColumns"], i["sortOrder"], i["isUnique"], i["filter"], i["queryPurpose"], i["evidence"]] for i in canonical["indexes"]],
    )
    write_csv(
        "business-rule-catalog.csv",
        ["RuleId", "Service", "Database", "RelatedTables", "RuleName", "Description", "Trigger", "Preconditions", "Validation", "EnforcementLayer", "ExpectedResult", "TestCaseId", "Status", "Evidence"],
        [[b["ruleId"], b["service"], b["database"], b["relatedTables"], b["ruleName"], b["description"], b["trigger"], b["preconditions"], b["validation"], b["enforcementLayer"], b["expectedResult"], b["testCaseId"], b["status"], b["evidence"]] for b in canonical["businessRules"]],
    )

    # Save valid YAML test-catalog.yaml (zero external pyyaml dependency needed — clean YAML emitter!)
    testing_dir = DOCS_DB / "testing"
    testing_dir.mkdir(parents=True, exist_ok=True)
    def yq(val: str) -> str:
        s = str(val).replace("\\", "\\\\").replace('"', '\\"').replace("\n", " ")
        return f'"{s}"'

    yaml_lines = [
        f"schemaVersion: {yq(DOC_VERSION)}",
        f"project: {yq('ERP ELITE')}",
        f"generatedAtUtc: {yq(GENERATED_UTC)}",
        f"totalTestCases: {len(canonical['testCases'])}",
        "traceabilityChain: \"Business Rule -> Database Object -> Source Code -> Test Case -> Test Evidence\"",
        "testCases:",
    ]
    for tc in canonical["testCases"]:
        yaml_lines.extend([
            f"  - testId: {yq(tc['testId'])}",
            f"    category: {yq(tc['category'])}",
            f"    service: {yq(tc['service'])}",
            f"    database: {yq(tc['database'])}",
            f"    targetObject: {yq(tc['targetObject'])}",
            f"    ruleId: {yq(tc['ruleId'])}",
            f"    priority: {yq(tc['priority'])}",
            f"    preconditions: {yq(tc['preconditions'])}",
            f"    testData: {yq(tc['testData'])}",
            f"    steps: {yq(tc['steps'])}",
            f"    expectedResult: {yq(tc['expectedResult'])}",
            f"    automationCandidate: {yq(tc['automationCandidate'])}",
            f"    executionStatus: {yq(tc['executionStatus'])}",
            f"    evidence: {yq(tc['evidence'])}",
        ])
    (testing_dir / "test-catalog.yaml").write_text("\n".join(yaml_lines) + "\n", encoding="utf-8")

    print("=== CANONICAL METADATA BUILT SUCCESSFULLY ===")
    print(json.dumps(canonical["totals"], indent=2))


if __name__ == "__main__":
    main()
