# Data Lineage — ERP ELITE

## 1. Luồng Sinh và Chuyển hóa Dữ liệu Nghiệp vụ Chính

1. **Product Master Lineage:** `scripts/scraper` (ETL public retail data) / Admin UI → `Shop_CatalogDb.cat.Products & ProductVariants & ProductVariantPricing` → (Seed / Manual API Upsert) → `Shop_InventoryDb.inv.CatalogVariantSnapshots` → (Optional Dry-Run) → `Meilisearch:products`.
2. **Inventory Cost (MWAC) & COGS Lineage:** `Shop_PurchaseDb.pur.PurchaseOrders` (UnitCost) → `InventoryService /receipt-po` → `Shop_InventoryDb.inv.InventoryBalances.AvgCost` (MWAC) + `inv.InventoryTxnLines` → (HTTP `/avg-cost` khi Ship) → `Shop_OrderDb.ord.SalesOrderLines.UnitCostSnapshot` → `OrderPaid` Payload (`cogsAmount`) → `Shop_AccountingDb.acc.JournalLines` (TK 632 Giá vốn / TK 156 Hàng hóa).
3. **Revenue & Receivables Lineage:** `Shop_OrderDb.ord.SalesOrders` + `ord.Payments` → `OrderPaid` Event → (a) `Shop_AccountingDb.acc.JournalEntries` (TK 111/112, 511 Doanh thu, 3331 VAT) + (b) `Shop_CrmDb.crm.EcosystemLoyaltyWallets/Ledger` (Điểm thưởng) + (c) `Shop_CrmDb.crm.CustomerDebts` (Công nợ AR nếu trả 1 phần) + (d) `Shop_PlatformDb.ntf.Notifications`.
4. **Payables Lineage:** `Shop_InventoryDb.inv.InventoryDocuments` (GRN từ PO) → HTTP `/record-receipt` → `Shop_PurchaseDb.pur.PurchaseOrderLines.ReceivedQty` → `pur.SupplierDebts` (AP) → `pur.SupplierDebtPayments`.
5. **Security Identity Lineage:** `Shop_IdentityDb.iam.Users + Roles + Permissions + UserRoleScopes` → `JwtTokenService` (JWT claims `org_id`, `perm`, `wh_scope`, `sid`) → Tất cả 9 API Services & `iam.AuthorizationAuditLogs` (Immutable).
