# Data Ownership & Source of Truth Matrix — ERP ELITE

## 1. Sơ đồ Quyền Sở hữu Dữ liệu

```mermaid
flowchart TB
    subgraph SOT["Source of Truth (Write Owners)"]
        O_IAM["IdentityService<br/>Users, Organizations, Ecosystems, Roles, Permissions, Sessions, SecurityAudit"]
        O_CFG["SettingsService<br/>SettingDefinitions, 5-Level Settings, FeatureFlags"]
        O_CAT["ProductService<br/>Products, Variants, Categories, Brands, Units, PricingFormulas"]
        O_INV["InventoryService<br/>Warehouses, InventoryBalances, Ledger Txns, Serials, Lots"]
        O_ORD["OrderService<br/>SalesOrders, Payments, Refunds, Shipments, Returns, Invoices"]
        O_PUR["PurchaseService<br/>Suppliers, PurchaseOrders, SupplierDebts (AP)"]
        O_CRM["CrmService<br/>Customers, LoyaltyWallets, EcosystemWallets, CustomerDebts (AR)"]
        O_PLT["PlatformService<br/>Notifications, StoredFiles, Plans, Subscriptions, Approvals"]
        O_ACC["AccountingService<br/>ChartOfAccounts (TT200), JournalEntries, JournalLines (GL)"]
        O_QA["ERP.QA<br/>TestCases, Suites, Runs, Jobs, Results, Defects, QualityGates"]
    end

    subgraph REP["Local Replicas / Snapshots (Read Consumers)"]
        R_ORG["Shop_InventoryDb.inv.Organizations<br/>(Static Seed Replica — No Live Sync)"]
        R_CAT["Shop_InventoryDb.inv.CatalogVariantSnapshots<br/>(74,294 rows — Manual/API Upsert)"]
        R_COGS["Shop_OrderDb.ord.SalesOrderLines.UnitCostSnapshot<br/>(Best-Effort HTTP AvgCost Snapshot)"]
        R_MEILI["Meilisearch products Index<br/>(Optional Dry-Run Read Index)"]
    end

    O_IAM -. "Seed / Logical OrgId" .-> R_ORG
    O_CAT -. "Seed / API Snapshot Sync" .-> R_CAT
    O_CAT -. "Optional Dry-Run Push" .-> R_MEILI
    O_INV -. "GET /avg-cost (Best-Effort)" .-> R_COGS
```

## 2. Phân loại Nhóm Dữ liệu Thực tế (12 Nhóm Chuẩn)

| Nhóm dữ liệu | Đại diện thực tế trong ERP ELITE | Owner Service |
|---|---|---|
| **Master Data** | `iam.Organizations`, `iam.Ecosystems`, `cat.Products`, `cat.ProductVariants`, `cat.Categories`, `cat.Brands`, `inv.Warehouses`, `pur.Suppliers`, `crm.Customers` | Identity, Product, Inventory, Purchase, CRM |
| **Reference Data** | `cat.Units`, `cat.Attributes`, `inv.DocumentStatusLkp`, `inv.DocumentTypeLkp`, `inv.ReservationStatusLkp`, `inv.InventoryReasonCodes`, `pur.SupplierCategories`, `crm.CustomerGroups`, `acc.ChartOfAccounts` | Product, Inventory, Purchase, CRM, Accounting |
| **Transaction Data** | `ord.SalesOrders`, `ord.Payments`, `ord.Shipments`, `ord.SalesReturns`, `inv.InventoryDocuments`, `inv.InventoryTxns`, `inv.InventoryBalances`, `pur.PurchaseOrders`, `pur.SupplierDebts`, `crm.CustomerDebts`, `acc.JournalEntries` | Order, Inventory, Purchase, CRM, Accounting |
| **Configuration Data** | `cfg.SettingDefinitions`, `cfg.System/Tenant/Branch/UserSettings`, `cfg.FeatureFlags`, `cfg.TenantFeatures`, `sub.Plans`, `wf.WorkflowDefinitions`, `cat.PricingFormulas` | Settings, Platform, Product |
| **Security Data** | `iam.Users`, `iam.Roles`, `iam.Permissions`, `iam.UserSessions`, `iam.RefreshTokens`, `iam.UserMfaMethods`, `iam.UserRecoveryCodes`, `iam.SecurityPolicies` | IdentityService |
| **Audit Data** | `iam.AuthorizationAuditLogs` (Immutable), `aud.AuditLogs` (QA Immutable), `cfg.SettingAuditLogs`, `ord.OrderStatusHistories`, `wf.ApprovalActions` | Identity, ERP.QA, Settings, Order, Platform |
| **Integration Data** | `msg.OutboxMessages` (Identity, Inventory, Order), `msg.InboxMessages` (Inventory, Order, CRM, Platform, Accounting), `ord.PaymentWebhookLogs` | Identity, Inventory, Order, CRM, Platform, Accounting |
| **Analytical Data** | Truy vấn tổng hợp trực tiếp trên OLTP (`ord.usp_Report_SalesAndCogs`, `inv.usp_Report_InventoryValuation`, `acc.usp_Report_TrialBalance`) — **Chưa có DW riêng** | Order, Inventory, Accounting |
| **Cache Data** | `IMemoryCache` nội bộ (`iam:revoked_sid:*`, `iam:perm:*`, `cfg:definitions`, `cfg:eff:*`, `cfg:features:*`) — **Redis chưa kết nối** | Identity, Settings, Product |
| **Read Model / Replica** | `inv.CatalogVariantSnapshots` (74,294 rows), `inv.ProductUnitConversionSnapshots`, `inv.Organizations` (11 rows), `Meilisearch products` (optional) | InventoryService (Replica), ProductService (Search) |
| **Temporary Data** | `iam.PasswordResetTokens` (TTL 15m), `inv.InventoryReservationHeaders` (hết hạn theo `ExpiresAtUtc`), `qae.ExecutionJobs` (Lease 60s) | Identity, Inventory, ERP.QA |
| **Historical Data** | `iam.PasswordHistories`, `cat.ProductVariantPricing`, `qat.TestCaseVersions`, `cfg.SettingVersions` | Identity, Product, ERP.QA, Settings |

## 3. Phân tích Xung đột Quyền Sở hữu & Ranh giới Dữ liệu (Data Ownership Conflict Report)

| Conflict ID | Dữ liệu / Bảng | Mô tả Xung đột / Rủi ro | Mức độ | Bằng chứng |
|---|---|---|---|---|
| OWN-001 | `inv.Organizations` vs `iam.Organizations` | `InventoryService` duy trì bảng bản sao cục bộ `inv.Organizations` (11 dòng) có FK nội bộ từ `InventoryBalances`/`Warehouses`, nhưng KHÔNG có sự kiện đồng bộ từ `IdentityService` khi tạo Organization mới. | Medium | `Shop_InventoryDb.sys.foreign_keys` |
| OWN-002 | `inv.CatalogVariantSnapshots` vs `cat.ProductVariants` | 74,294 dòng bản sao được nạp qua seed/API thủ công (`inv.usp_CatalogSnapshot_Upsert`); `ProductService` không phát Outbox event khi đổi tên/SKU/ngừng kinh doanh sản phẩm. | Medium | `05_V5:L495`, `ProductService/Program.cs` |
| OWN-003 | Cross-DB SQL Mutation trong Migration `12_V6` | Script `12_V6_Strict_Tenant_Industry_Isolation.sql` chạy trong `Shop_InventoryDb` nhưng JOIN đọc trực tiếp `Shop_CatalogDb.cat.Products` để xóa/ẩn dữ liệu — vi phạm ranh giới ownership ở tầng migration. | Medium | `SQL/Table/12_V6_Strict_Tenant_Industry_Isolation.sql:L54,L72` |
| OWN-004 | `dbo.sysdiagrams` (Unowned System Tables) | 2 bảng `dbo.sysdiagrams` tại `Shop_CatalogDb` & `Shop_InventoryDb` không thuộc quyền sở hữu của bất kỳ service/domain nào (do SSMS sinh ra). | Low | `runtime_metadata.json` |

## 4. Ma trận Quyền Sở hữu Dữ liệu Đầy đủ (136 Bảng Nghiệp vụ)

| Entity | Database | Table | Owner Service | Create Owner | Update Owner | Delete Owner | Read Consumers | Replica Consumers | Classification & Status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| AuditLog | Shop_IdentityDb | iam.AuditLogs | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Audit Data (VERIFIED_RUNTIME) |
| AuthorizationAuditLog | Shop_IdentityDb | iam.AuthorizationAuditLogs | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Audit Data (VERIFIED_RUNTIME) |
| DataScope | Shop_IdentityDb | iam.DataScopes | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| Ecosystem | Shop_IdentityDb | iam.Ecosystems | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Master Data (Tenant Group) (VERIFIED_RUNTIME) |
| LoginAuditLog | Shop_IdentityDb | iam.LoginAuditLogs | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Audit Data (VERIFIED_RUNTIME) |
| Menu | Shop_IdentityDb | iam.Menus | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| MigrationHistory | Shop_IdentityDb | iam.MigrationHistory | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Metadata / Versioning (VERIFIED_RUNTIME) |
| Module | Shop_IdentityDb | iam.Modules | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| OrganizationIndustrie | Shop_IdentityDb | iam.OrganizationIndustries | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| Organization | Shop_IdentityDb | iam.Organizations | IdentityService | IdentityService | IdentityService | IdentityService | All 9 ERP Services (JWT org_id) | InventoryService (inv.Organizations — static seed) | Master Data (Tenant Root) (VERIFIED_RUNTIME) |
| PasswordHistorie | Shop_IdentityDb | iam.PasswordHistories | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Security / Historical Data (VERIFIED_RUNTIME) |
| PasswordResetToken | Shop_IdentityDb | iam.PasswordResetTokens | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Security / Temporary Data (VERIFIED_RUNTIME) |
| Permission | Shop_IdentityDb | iam.Permissions | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Security Data (VERIFIED_RUNTIME) |
| RefreshToken | Shop_IdentityDb | iam.RefreshTokens | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Security / Token Data (VERIFIED_RUNTIME) |
| Resource | Shop_IdentityDb | iam.Resources | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| RoleDataScope | Shop_IdentityDb | iam.RoleDataScopes | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| RolePermission | Shop_IdentityDb | iam.RolePermissions | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Security Data (VERIFIED_RUNTIME) |
| Role | Shop_IdentityDb | iam.Roles | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Security Data (VERIFIED_RUNTIME) |
| SecurityPolicie | Shop_IdentityDb | iam.SecurityPolicies | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Security Configuration (VERIFIED_RUNTIME) |
| UserBranche | Shop_IdentityDb | iam.UserBranches | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| UserDataScope | Shop_IdentityDb | iam.UserDataScopes | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| UserMfaMethod | Shop_IdentityDb | iam.UserMfaMethods | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Security Data (Restricted) (VERIFIED_RUNTIME) |
| UserPermission | Shop_IdentityDb | iam.UserPermissions | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Security Data (VERIFIED_RUNTIME) |
| UserRecoveryCode | Shop_IdentityDb | iam.UserRecoveryCodes | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Security Data (Restricted) (VERIFIED_RUNTIME) |
| UserRole | Shop_IdentityDb | iam.UserRoles | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Security Data (VERIFIED_RUNTIME) |
| UserRoleScope | Shop_IdentityDb | iam.UserRoleScopes | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| User | Shop_IdentityDb | iam.Users | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Security & Master Data (PII) (VERIFIED_RUNTIME) |
| UserSession | Shop_IdentityDb | iam.UserSessions | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Security / Session Data (VERIFIED_RUNTIME) |
| UserTenant | Shop_IdentityDb | iam.UserTenants | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| UserWarehouse | Shop_IdentityDb | iam.UserWarehouses | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| OutboxMessage | Shop_IdentityDb | msg.OutboxMessages | IdentityService | IdentityService | IdentityService | IdentityService | Same Service | None | Integration Data (Outbox) (VERIFIED_RUNTIME) |
| BranchSetting | Shop_SettingsDb | cfg.BranchSettings | SettingsService | SettingsService | SettingsService | SettingsService | Same Service | None | Configuration Data (VERIFIED_RUNTIME) |
| FeatureFlag | Shop_SettingsDb | cfg.FeatureFlags | SettingsService | SettingsService | SettingsService | SettingsService | Same Service | None | Configuration Data (VERIFIED_RUNTIME) |
| SettingAuditLog | Shop_SettingsDb | cfg.SettingAuditLogs | SettingsService | SettingsService | SettingsService | SettingsService | Same Service | None | Audit Data (VERIFIED_RUNTIME) |
| SettingDefinition | Shop_SettingsDb | cfg.SettingDefinitions | SettingsService | SettingsService | SettingsService | SettingsService | Same Service | None | Configuration Data (VERIFIED_RUNTIME) |
| SettingGroup | Shop_SettingsDb | cfg.SettingGroups | SettingsService | SettingsService | SettingsService | SettingsService | Same Service | None | Reference / Configuration Data (VERIFIED_RUNTIME) |
| SettingVersion | Shop_SettingsDb | cfg.SettingVersions | SettingsService | SettingsService | SettingsService | SettingsService | Same Service | None | Configuration Data (VERIFIED_RUNTIME) |
| SystemSetting | Shop_SettingsDb | cfg.SystemSettings | SettingsService | SettingsService | SettingsService | SettingsService | Same Service | None | Configuration Data (VERIFIED_RUNTIME) |
| TenantFeature | Shop_SettingsDb | cfg.TenantFeatures | SettingsService | SettingsService | SettingsService | SettingsService | Same Service | None | Configuration Data (VERIFIED_RUNTIME) |
| TenantSetting | Shop_SettingsDb | cfg.TenantSettings | SettingsService | SettingsService | SettingsService | SettingsService | Same Service | None | Configuration Data (VERIFIED_RUNTIME) |
| UserSetting | Shop_SettingsDb | cfg.UserSettings | SettingsService | SettingsService | SettingsService | SettingsService | Same Service | None | Configuration Data (VERIFIED_RUNTIME) |
| Attribute | Shop_CatalogDb | cat.Attributes | ProductService | ProductService | ProductService | ProductService | Same Service | None | Reference Data (VERIFIED_RUNTIME) |
| AttributeValue | Shop_CatalogDb | cat.AttributeValues | ProductService | ProductService | ProductService | ProductService | Same Service | None | Reference Data (VERIFIED_RUNTIME) |
| Brand | Shop_CatalogDb | cat.Brands | ProductService | ProductService | ProductService | ProductService | Same Service | None | Master Data (VERIFIED_RUNTIME) |
| Categorie | Shop_CatalogDb | cat.Categories | ProductService | ProductService | ProductService | ProductService | Same Service | None | Master Data (VERIFIED_RUNTIME) |
| PriceSchedule | Shop_CatalogDb | cat.PriceSchedules | ProductService | ProductService | ProductService | ProductService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| PricingFormula | Shop_CatalogDb | cat.PricingFormulas | ProductService | ProductService | ProductService | ProductService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| ProductAttributeMapping | Shop_CatalogDb | cat.ProductAttributeMappings | ProductService | ProductService | ProductService | ProductService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| ProductImage | Shop_CatalogDb | cat.ProductImages | ProductService | ProductService | ProductService | ProductService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| Product | Shop_CatalogDb | cat.Products | ProductService | ProductService | ProductService | ProductService | OrderService, PurchaseService, WEB | InventoryService (inv.CatalogVariantSnapshots), Meilisearch | Master Data (VERIFIED_RUNTIME) |
| ProductUnitConversion | Shop_CatalogDb | cat.ProductUnitConversions | ProductService | ProductService | ProductService | ProductService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| ProductVariantAttributeMapping | Shop_CatalogDb | cat.ProductVariantAttributeMappings | ProductService | ProductService | ProductService | ProductService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| ProductVariantAttributeValue | Shop_CatalogDb | cat.ProductVariantAttributeValues | ProductService | ProductService | ProductService | ProductService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| ProductVariantImage | Shop_CatalogDb | cat.ProductVariantImages | ProductService | ProductService | ProductService | ProductService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| ProductVariantPricing | Shop_CatalogDb | cat.ProductVariantPricing | ProductService | ProductService | ProductService | ProductService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| ProductVariant | Shop_CatalogDb | cat.ProductVariants | ProductService | ProductService | ProductService | ProductService | OrderService, PurchaseService, WEB | InventoryService (inv.CatalogVariantSnapshots), Meilisearch | Master Data (VERIFIED_RUNTIME) |
| Unit | Shop_CatalogDb | cat.Units | ProductService | ProductService | ProductService | ProductService | Same Service | None | Reference Data (VERIFIED_RUNTIME) |
| CatalogVariantSnapshot | Shop_InventoryDb | inv.CatalogVariantSnapshots | InventoryService | InventoryService | InventoryService | InventoryService | Same Service | None | Read Model / Replica Data (VERIFIED_RUNTIME) |
| DocumentStatusLkp | Shop_InventoryDb | inv.DocumentStatusLkp | InventoryService | InventoryService | InventoryService | InventoryService | Same Service | None | Reference Data (Lookup) (VERIFIED_RUNTIME) |
| DocumentTypeLkp | Shop_InventoryDb | inv.DocumentTypeLkp | InventoryService | InventoryService | InventoryService | InventoryService | Same Service | None | Reference Data (Lookup) (VERIFIED_RUNTIME) |
| InventoryBalance | Shop_InventoryDb | inv.InventoryBalances | InventoryService | InventoryService | InventoryService | InventoryService | OrderService (/avg-cost, /reserve), WEB | OrderService (ord.SalesOrderLines.UnitCostSnapshot) | Transaction Data (VERIFIED_RUNTIME) |
| InventoryDocumentLine | Shop_InventoryDb | inv.InventoryDocumentLines | InventoryService | InventoryService | InventoryService | InventoryService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| InventoryDocument | Shop_InventoryDb | inv.InventoryDocuments | InventoryService | InventoryService | InventoryService | InventoryService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| InventoryLot | Shop_InventoryDb | inv.InventoryLots | InventoryService | InventoryService | InventoryService | InventoryService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| InventoryReasonCode | Shop_InventoryDb | inv.InventoryReasonCodes | InventoryService | InventoryService | InventoryService | InventoryService | Same Service | None | Reference Data (VERIFIED_RUNTIME) |
| InventoryReservationHeader | Shop_InventoryDb | inv.InventoryReservationHeaders | InventoryService | InventoryService | InventoryService | InventoryService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| InventoryReservationLine | Shop_InventoryDb | inv.InventoryReservationLines | InventoryService | InventoryService | InventoryService | InventoryService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| InventoryTxnLine | Shop_InventoryDb | inv.InventoryTxnLines | InventoryService | InventoryService | InventoryService | InventoryService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| InventoryTxn | Shop_InventoryDb | inv.InventoryTxns | InventoryService | InventoryService | InventoryService | InventoryService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| Organization | Shop_InventoryDb | inv.Organizations | InventoryService | InventoryService | InventoryService | InventoryService | Same Service | None | Master Data (Tenant Root) (VERIFIED_RUNTIME) |
| ProductUnitConversionSnapshot | Shop_InventoryDb | inv.ProductUnitConversionSnapshots | InventoryService | InventoryService | InventoryService | InventoryService | Same Service | None | Read Model / Replica Data (VERIFIED_RUNTIME) |
| ReservationStatusLkp | Shop_InventoryDb | inv.ReservationStatusLkp | InventoryService | InventoryService | InventoryService | InventoryService | Same Service | None | Reference Data (Lookup) (VERIFIED_RUNTIME) |
| SerialItem | Shop_InventoryDb | inv.SerialItems | InventoryService | InventoryService | InventoryService | InventoryService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| StockAdjustment | Shop_InventoryDb | inv.StockAdjustments | InventoryService | InventoryService | InventoryService | InventoryService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| StocktakeHeader | Shop_InventoryDb | inv.StocktakeHeaders | InventoryService | InventoryService | InventoryService | InventoryService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| StocktakeLine | Shop_InventoryDb | inv.StocktakeLines | InventoryService | InventoryService | InventoryService | InventoryService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| StockTransfer | Shop_InventoryDb | inv.StockTransfers | InventoryService | InventoryService | InventoryService | InventoryService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| StorageLocation | Shop_InventoryDb | inv.StorageLocations | InventoryService | InventoryService | InventoryService | InventoryService | Same Service | None | Master Data (VERIFIED_RUNTIME) |
| Warehouse | Shop_InventoryDb | inv.Warehouses | InventoryService | InventoryService | InventoryService | InventoryService | Same Service | None | Master Data (VERIFIED_RUNTIME) |
| InboxMessage | Shop_InventoryDb | msg.InboxMessages | InventoryService | InventoryService | InventoryService | InventoryService | Same Service | None | Integration Data (Inbox) (VERIFIED_RUNTIME) |
| OutboxMessage | Shop_InventoryDb | msg.OutboxMessages | InventoryService | InventoryService | InventoryService | InventoryService | Same Service | None | Integration Data (Outbox) (VERIFIED_RUNTIME) |
| InboxMessage | Shop_OrderDb | msg.InboxMessages | OrderService | OrderService | OrderService | OrderService | Same Service | None | Integration Data (Inbox) (VERIFIED_RUNTIME) |
| OutboxMessage | Shop_OrderDb | msg.OutboxMessages | OrderService | OrderService | OrderService | OrderService | Same Service | None | Integration Data (Outbox) (VERIFIED_RUNTIME) |
| OrderPromotion | Shop_OrderDb | ord.OrderPromotions | OrderService | OrderService | OrderService | OrderService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| OrderStatusHistorie | Shop_OrderDb | ord.OrderStatusHistories | OrderService | OrderService | OrderService | OrderService | Same Service | None | Audit / Historical Data (VERIFIED_RUNTIME) |
| PaymentRefund | Shop_OrderDb | ord.PaymentRefunds | OrderService | OrderService | OrderService | OrderService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| Payment | Shop_OrderDb | ord.Payments | OrderService | OrderService | OrderService | OrderService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| PaymentWebhookLog | Shop_OrderDb | ord.PaymentWebhookLogs | OrderService | OrderService | OrderService | OrderService | Same Service | None | Integration / Audit Data (VERIFIED_RUNTIME) |
| SalesInvoice | Shop_OrderDb | ord.SalesInvoices | OrderService | OrderService | OrderService | OrderService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| SalesOrderLine | Shop_OrderDb | ord.SalesOrderLines | OrderService | OrderService | OrderService | OrderService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| SalesOrder | Shop_OrderDb | ord.SalesOrders | OrderService | OrderService | OrderService | OrderService | CrmService, AccountingService, PlatformService (via OrderPaid/Returned) | Event payload snapshots | Transaction Data (VERIFIED_RUNTIME) |
| SalesReturnLine | Shop_OrderDb | ord.SalesReturnLines | OrderService | OrderService | OrderService | OrderService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| SalesReturn | Shop_OrderDb | ord.SalesReturns | OrderService | OrderService | OrderService | OrderService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| ShipmentLine | Shop_OrderDb | ord.ShipmentLines | OrderService | OrderService | OrderService | OrderService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| Shipment | Shop_OrderDb | ord.Shipments | OrderService | OrderService | OrderService | OrderService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| PurchaseOrderLine | Shop_PurchaseDb | pur.PurchaseOrderLines | PurchaseService | PurchaseService | PurchaseService | PurchaseService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| PurchaseOrder | Shop_PurchaseDb | pur.PurchaseOrders | PurchaseService | PurchaseService | PurchaseService | PurchaseService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| SupplierCategorie | Shop_PurchaseDb | pur.SupplierCategories | PurchaseService | PurchaseService | PurchaseService | PurchaseService | Same Service | None | Reference Data (VERIFIED_RUNTIME) |
| SupplierDebtPayment | Shop_PurchaseDb | pur.SupplierDebtPayments | PurchaseService | PurchaseService | PurchaseService | PurchaseService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| SupplierDebt | Shop_PurchaseDb | pur.SupplierDebts | PurchaseService | PurchaseService | PurchaseService | PurchaseService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| Supplier | Shop_PurchaseDb | pur.Suppliers | PurchaseService | PurchaseService | PurchaseService | PurchaseService | Same Service | None | Master Data (VERIFIED_RUNTIME) |
| CustomerDebt | Shop_CrmDb | crm.CustomerDebts | CrmService | CrmService | CrmService | CrmService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| CustomerGroup | Shop_CrmDb | crm.CustomerGroups | CrmService | CrmService | CrmService | CrmService | Same Service | None | Reference Data (VERIFIED_RUNTIME) |
| Customer | Shop_CrmDb | crm.Customers | CrmService | CrmService | CrmService | CrmService | Same Service | None | Master Data (PII) (VERIFIED_RUNTIME) |
| EcosystemLoyaltyLedger | Shop_CrmDb | crm.EcosystemLoyaltyLedger | CrmService | CrmService | CrmService | CrmService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| EcosystemLoyaltyWallet | Shop_CrmDb | crm.EcosystemLoyaltyWallets | CrmService | CrmService | CrmService | CrmService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| LoyaltyTxn | Shop_CrmDb | crm.LoyaltyTxns | CrmService | CrmService | CrmService | CrmService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| LoyaltyWallet | Shop_CrmDb | crm.LoyaltyWallets | CrmService | CrmService | CrmService | CrmService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| InboxMessage | Shop_CrmDb | msg.InboxMessages | CrmService | CrmService | CrmService | CrmService | Same Service | None | Integration Data (Inbox) (VERIFIED_RUNTIME) |
| StoredFile | Shop_PlatformDb | fil.StoredFiles | PlatformService | PlatformService | PlatformService | PlatformService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| InboxMessage | Shop_PlatformDb | msg.InboxMessages | PlatformService | PlatformService | PlatformService | PlatformService | Same Service | None | Integration Data (Inbox) (VERIFIED_RUNTIME) |
| Notification | Shop_PlatformDb | ntf.Notifications | PlatformService | PlatformService | PlatformService | PlatformService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| Plan | Shop_PlatformDb | sub.Plans | PlatformService | PlatformService | PlatformService | PlatformService | Same Service | None | Master / Configuration Data (VERIFIED_RUNTIME) |
| TenantSubscription | Shop_PlatformDb | sub.TenantSubscriptions | PlatformService | PlatformService | PlatformService | PlatformService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| ApprovalAction | Shop_PlatformDb | wf.ApprovalActions | PlatformService | PlatformService | PlatformService | PlatformService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| ApprovalRequest | Shop_PlatformDb | wf.ApprovalRequests | PlatformService | PlatformService | PlatformService | PlatformService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| WorkflowDefinition | Shop_PlatformDb | wf.WorkflowDefinitions | PlatformService | PlatformService | PlatformService | PlatformService | Same Service | None | Configuration Data (VERIFIED_RUNTIME) |
| ChartOfAccount | Shop_AccountingDb | acc.ChartOfAccounts | AccountingService | AccountingService | AccountingService | AccountingService | Same Service | None | Reference / Master Data (TT200) (VERIFIED_RUNTIME) |
| JournalEntrie | Shop_AccountingDb | acc.JournalEntries | AccountingService | AccountingService | AccountingService | AccountingService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| JournalLine | Shop_AccountingDb | acc.JournalLines | AccountingService | AccountingService | AccountingService | AccountingService | Same Service | None | Transaction Data (VERIFIED_RUNTIME) |
| InboxMessage | Shop_AccountingDb | msg.InboxMessages | AccountingService | AccountingService | AccountingService | AccountingService | Same Service | None | Integration Data (Inbox) (VERIFIED_RUNTIME) |
| DiscoverySnapshot | Shop_QaDb | qac.DiscoverySnapshots | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | Same Service | None | Historical / Audit Data (VERIFIED_MIGRATION) |
| ServiceCatalog | Shop_QaDb | qac.ServiceCatalog | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | Same Service | None | Reference Data (VERIFIED_MIGRATION) |
| Requirement | Shop_QaDb | qat.Requirements | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | Same Service | None | Transaction Data (VERIFIED_MIGRATION) |
| Environment | Shop_QaDb | qat.Environments | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | Same Service | None | Transaction Data (VERIFIED_MIGRATION) |
| TestCase | Shop_QaDb | qat.TestCases | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | Same Service | None | Transaction Data (VERIFIED_MIGRATION) |
| TestCaseVersion | Shop_QaDb | qat.TestCaseVersions | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | Same Service | None | Historical / Audit Data (VERIFIED_MIGRATION) |
| TestSuite | Shop_QaDb | qat.TestSuites | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | Same Service | None | Transaction Data (VERIFIED_MIGRATION) |
| TestSuiteCase | Shop_QaDb | qat.TestSuiteCases | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | Same Service | None | Transaction Data (VERIFIED_MIGRATION) |
| TestRun | Shop_QaDb | qae.TestRuns | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | Same Service | None | Transaction Data (VERIFIED_MIGRATION) |
| ExecutionJob | Shop_QaDb | qae.ExecutionJobs | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | Same Service | None | Transaction Data (VERIFIED_MIGRATION) |
| TestResult | Shop_QaDb | qae.TestResults | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | Same Service | None | Transaction Data (VERIFIED_MIGRATION) |
| Defect | Shop_QaDb | qad.Defects | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | Same Service | None | Transaction Data (VERIFIED_MIGRATION) |
| EvidenceFile | Shop_QaDb | qaf.EvidenceFiles | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | Same Service | None | Transaction Data (VERIFIED_MIGRATION) |
| QualityGateResult | Shop_QaDb | qag.QualityGateResults | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | Same Service | None | Transaction Data (VERIFIED_MIGRATION) |
| AuditLog | Shop_QaDb | aud.AuditLogs | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | ERP.QA (Api + Worker) | Same Service | None | Audit Data (VERIFIED_MIGRATION) |
