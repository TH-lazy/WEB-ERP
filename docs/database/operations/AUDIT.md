# Audit Coverage Matrix — ERP ELITE

## 1. Cơ chế Audit Hiện tại
- **Immutable Security Audit:** `Shop_IdentityDb.iam.AuthorizationAuditLogs` (26 dòng runtime, bảo vệ bởi Trigger `iam.TR_IAM_AuthAuditLogs_Immutable`) và `Shop_QaDb.aud.AuditLogs` (bảo vệ bởi `aud.TR_AUD_AuditLogs_Immutable`).
- **Domain History Tables:** `cfg.SettingAuditLogs`, `ord.OrderStatusHistories`, `wf.ApprovalActions`, `ord.PaymentWebhookLogs`.
- **Distributed TraceId:** `CorrelationIdMiddleware` gắn `X-Correlation-Id` cho mọi HTTP request, nhưng chỉ một số ít bảng (`AuthorizationAuditLogs`, `OutboxMessages`, `TestRuns`, `aud.AuditLogs`) lưu cột `CorrelationId` xuống DB.

## 2. Ma trận Bao phủ Audit (136 Bảng Nghiệp vụ)

| Database.Table | Create Audit | Update Audit | Delete Audit | Actor | Timestamp | TraceId | Verification |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Shop_IdentityDb.iam.AuditLogs | Yes | No | No | No | UTC DATETIME2 | Yes | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.AuthorizationAuditLogs | Yes | No | No | No | UTC DATETIME2 | Yes | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.DataScopes | No | No | Deactivate (IsActive) | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.Ecosystems | Yes | No | Deactivate (IsActive) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.LoginAuditLogs | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.Menus | Yes | No | Deactivate (IsActive) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.MigrationHistory | No | No | No | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.Modules | Yes | No | Deactivate (IsActive) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.OrganizationIndustries | No | No | Deactivate (IsActive) | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.Organizations | Yes | No | Deactivate (IsActive) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.PasswordHistories | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.PasswordResetTokens | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.Permissions | Yes | No | Deactivate (IsActive) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.RefreshTokens | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.Resources | Yes | No | Deactivate (IsActive) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.RoleDataScopes | No | Yes | Deactivate (IsActive) | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.RolePermissions | No | No | Deactivate (IsActive) | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.Roles | Yes | Yes | Deactivate (IsActive) | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.SecurityPolicies | Yes | Yes | Deactivate (IsActive) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.UserBranches | No | No | Deactivate (IsActive) | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.UserDataScopes | No | Yes | Deactivate (IsActive) | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.UserMfaMethods | Yes | Yes | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.UserPermissions | No | No | Deactivate (IsActive) | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.UserRecoveryCodes | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.UserRoles | Yes | Yes | Deactivate (IsActive) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.UserRoleScopes | No | No | Deactivate (IsActive) | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.Users | Yes | Yes | Deactivate (IsActive) | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.UserSessions | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.UserTenants | No | No | Deactivate (IsActive) | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.iam.UserWarehouses | No | No | Deactivate (IsActive) | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_IdentityDb.msg.OutboxMessages | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_SettingsDb.cfg.BranchSettings | No | Yes | No | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_SettingsDb.cfg.FeatureFlags | No | No | Deactivate (IsActive) | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_SettingsDb.cfg.SettingAuditLogs | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_SettingsDb.cfg.SettingDefinitions | No | No | No | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_SettingsDb.cfg.SettingGroups | No | No | Deactivate (IsActive) | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_SettingsDb.cfg.SettingVersions | No | No | No | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_SettingsDb.cfg.SystemSettings | No | Yes | No | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_SettingsDb.cfg.TenantFeatures | No | Yes | No | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_SettingsDb.cfg.TenantSettings | No | Yes | No | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_SettingsDb.cfg.UserSettings | No | Yes | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_CatalogDb.cat.Attributes | Yes | Yes | Deactivate (IsActive) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_CatalogDb.cat.AttributeValues | Yes | Yes | Deactivate (IsActive) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_CatalogDb.cat.Brands | Yes | Yes | Deactivate (IsActive) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_CatalogDb.cat.Categories | Yes | Yes | Deactivate (IsActive) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_CatalogDb.cat.PriceSchedules | Yes | Yes | Deactivate (IsActive) | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_CatalogDb.cat.PricingFormulas | Yes | Yes | Deactivate (IsActive) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_CatalogDb.cat.ProductAttributeMappings | Yes | Yes | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_CatalogDb.cat.ProductImages | Yes | Yes | Deactivate (IsActive) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_CatalogDb.cat.Products | Yes | Yes | Deactivate (IsActive) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_CatalogDb.cat.ProductUnitConversions | Yes | Yes | Deactivate (IsActive) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_CatalogDb.cat.ProductVariantAttributeMappings | Yes | Yes | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_CatalogDb.cat.ProductVariantAttributeValues | Yes | Yes | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_CatalogDb.cat.ProductVariantImages | Yes | Yes | Deactivate (IsActive) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_CatalogDb.cat.ProductVariantPricing | Yes | Yes | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_CatalogDb.cat.ProductVariants | Yes | Yes | Deactivate (IsActive) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_CatalogDb.cat.Units | Yes | Yes | Deactivate (IsActive) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_InventoryDb.inv.CatalogVariantSnapshots | Yes | Yes | Deactivate (IsActive) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_InventoryDb.inv.DocumentStatusLkp | No | No | No | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_InventoryDb.inv.DocumentTypeLkp | No | No | Deactivate (IsActive) | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_InventoryDb.inv.InventoryBalances | Yes | Yes | No | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_InventoryDb.inv.InventoryDocumentLines | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_InventoryDb.inv.InventoryDocuments | Yes | Yes | No | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_InventoryDb.inv.InventoryLots | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_InventoryDb.inv.InventoryReasonCodes | Yes | No | Deactivate (IsActive) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_InventoryDb.inv.InventoryReservationHeaders | Yes | Yes | No | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_InventoryDb.inv.InventoryReservationLines | Yes | Yes | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_InventoryDb.inv.InventoryTxnLines | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_InventoryDb.inv.InventoryTxns | Yes | No | No | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_InventoryDb.inv.Organizations | Yes | Yes | Deactivate (IsActive) | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_InventoryDb.inv.ProductUnitConversionSnapshots | Yes | Yes | Deactivate (IsActive) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_InventoryDb.inv.ReservationStatusLkp | No | No | No | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_InventoryDb.inv.SerialItems | Yes | Yes | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_InventoryDb.inv.StockAdjustments | Yes | No | No | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_InventoryDb.inv.StocktakeHeaders | Yes | Yes | No | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_InventoryDb.inv.StocktakeLines | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_InventoryDb.inv.StockTransfers | Yes | No | No | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_InventoryDb.inv.StorageLocations | Yes | Yes | Deactivate (IsActive) | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_InventoryDb.inv.Warehouses | Yes | Yes | Deactivate (IsActive) | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_InventoryDb.msg.InboxMessages | No | No | No | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_InventoryDb.msg.OutboxMessages | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_OrderDb.msg.InboxMessages | No | No | No | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_OrderDb.msg.OutboxMessages | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_OrderDb.ord.OrderPromotions | No | No | No | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_OrderDb.ord.OrderStatusHistories | No | No | No | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_OrderDb.ord.PaymentRefunds | Yes | No | No | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_OrderDb.ord.Payments | Yes | No | No | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_OrderDb.ord.PaymentWebhookLogs | No | No | No | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_OrderDb.ord.SalesInvoices | No | No | No | Yes | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_OrderDb.ord.SalesOrderLines | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_OrderDb.ord.SalesOrders | Yes | Yes | No | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_OrderDb.ord.SalesReturnLines | No | No | No | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_OrderDb.ord.SalesReturns | Yes | No | No | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_OrderDb.ord.ShipmentLines | No | No | No | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_OrderDb.ord.Shipments | Yes | No | No | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_PurchaseDb.pur.PurchaseOrderLines | No | No | No | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_PurchaseDb.pur.PurchaseOrders | Yes | No | No | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_PurchaseDb.pur.SupplierCategories | Yes | No | Deactivate (IsActive) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_PurchaseDb.pur.SupplierDebtPayments | No | No | No | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_PurchaseDb.pur.SupplierDebts | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_PurchaseDb.pur.Suppliers | Yes | No | Deactivate (IsActive) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_CrmDb.crm.CustomerDebts | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_CrmDb.crm.CustomerGroups | No | No | Deactivate (IsActive) | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_CrmDb.crm.Customers | Yes | No | Deactivate (IsActive) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_CrmDb.crm.EcosystemLoyaltyLedger | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_CrmDb.crm.EcosystemLoyaltyWallets | No | Yes | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_CrmDb.crm.LoyaltyTxns | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_CrmDb.crm.LoyaltyWallets | No | Yes | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_CrmDb.msg.InboxMessages | No | No | No | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_PlatformDb.fil.StoredFiles | Yes | No | Soft (IsDeleted) | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_PlatformDb.msg.InboxMessages | No | No | No | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_PlatformDb.ntf.Notifications | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_PlatformDb.sub.Plans | No | No | Deactivate (IsActive) | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_PlatformDb.sub.TenantSubscriptions | No | Yes | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_PlatformDb.wf.ApprovalActions | No | No | No | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_PlatformDb.wf.ApprovalRequests | Yes | Yes | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_PlatformDb.wf.WorkflowDefinitions | No | No | Deactivate (IsActive) | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_AccountingDb.acc.ChartOfAccounts | No | No | Deactivate (IsActive) | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_AccountingDb.acc.JournalEntries | Yes | No | No | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_AccountingDb.acc.JournalLines | No | No | No | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_AccountingDb.msg.InboxMessages | No | No | No | No | No | HTTP Header Only | VERIFIED_RUNTIME |
| Shop_QaDb.qac.DiscoverySnapshots | No | No | No | No | No | HTTP Header Only | VERIFIED_MIGRATION |
| Shop_QaDb.qac.ServiceCatalog | No | No | Deactivate (IsActive) | No | No | HTTP Header Only | VERIFIED_MIGRATION |
| Shop_QaDb.qat.Requirements | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_MIGRATION |
| Shop_QaDb.qat.Environments | No | Yes | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_MIGRATION |
| Shop_QaDb.qat.TestCases | Yes | Yes | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_MIGRATION |
| Shop_QaDb.qat.TestCaseVersions | Yes | No | No | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_MIGRATION |
| Shop_QaDb.qat.TestSuites | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_MIGRATION |
| Shop_QaDb.qat.TestSuiteCases | No | No | No | No | No | HTTP Header Only | VERIFIED_MIGRATION |
| Shop_QaDb.qae.TestRuns | Yes | No | No | No | UTC DATETIME2 | Yes | VERIFIED_MIGRATION |
| Shop_QaDb.qae.ExecutionJobs | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_MIGRATION |
| Shop_QaDb.qae.TestResults | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_MIGRATION |
| Shop_QaDb.qad.Defects | Yes | Yes | No | Yes | UTC DATETIME2 | HTTP Header Only | VERIFIED_MIGRATION |
| Shop_QaDb.qaf.EvidenceFiles | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_MIGRATION |
| Shop_QaDb.qag.QualityGateResults | Yes | No | No | No | UTC DATETIME2 | HTTP Header Only | VERIFIED_MIGRATION |
| Shop_QaDb.aud.AuditLogs | Yes | No | No | No | UTC DATETIME2 | Yes | VERIFIED_MIGRATION |
