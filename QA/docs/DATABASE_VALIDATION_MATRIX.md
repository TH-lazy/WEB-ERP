# ERP ELITE — Database & Cross-DB Reconciliation Matrix (v3.0)

> **Safety Constraint**: Shared SQL Server hosts all 9 ERP databases (`Shop_IdentityDb`, `Shop_CatalogDb`, `Shop_InventoryDb`, `Shop_OrderDb`, `Shop_PurchaseDb`, `Shop_CrmDb`, `Shop_SettingsDb`, `Shop_PlatformDb`, `Shop_AccountingDb`).
> **Strict Rule**: `DataReconciliationEngine` enforces `ApplicationIntent=ReadOnly` and `SELECT`-only queries. Zero writes, zero resets, zero DDL against protected shared SQL instance.

## 1. Live Cross-DB Read-Only Reconciliation Checks (`POST /api/qa/advanced/reconcile`)
| Check Code | Domain | Target Table | SQL Invariant Verified | Linked ERP Bug |
|---|---|---|---|---|
| `RECON-ACC-GL-01` | `FINANCIAL` | `Shop_AccountingDb.acc.JournalEntries` | `TotalDebit <> TotalCredit` count == `0` | TT200 Double-Entry |
| `RECON-INV-BAL-01` | `INVENTORY` | `Shop_InventoryDb.inv.InventoryBalances` | `QtyOnHand < 0 OR QtyReserved < 0 OR QtyReserved > QtyOnHand` count == `0` | `BR-INV-01` |
| `RECON-INV-MWAC-01` | `FINANCIAL` | `Shop_InventoryDb.inv.InventoryBalances` | `AvgCost = 0 AND QtyOnHand > 0` count == `0` | **`BUG-FIN-05`** |
| `RECON-ORD-COGS-01` | `FINANCIAL` | `Shop_OrderDb.ord.SalesOrderLines` | `UnitCostSnapshot IS NULL` count == `0` | **`BUG-FIN-00`** |
| `RECON-ORD-ORPHAN-01` | `CROSS_DB` | `Shop_OrderDb.ord.SalesOrderLines` | Orphan lines without parent `SalesOrders` == `0` | Referential Integrity |
| `RECON-ORD-DUP-01` | `SQL_DELTA` | `Shop_OrderDb.ord.SalesOrders` | Duplicate `OrderNumber` count == `0` | Uniqueness |
| `RECON-EVT-OUTBOX-01` | `EVENT` | `Shop_InventoryDb.msg.OutboxMessages` | `Status = 'Pending'` backlog == `0` (with eventual consistency polling) | **`BUG-DB-03`** |
| `RECON-IAM-PBKDF2-01` | `AUDIT` | `Shop_IdentityDb.iam.Users` | `PasswordHash NOT LIKE 'PBKDF2$%'` count == `0` | `BR-IAM-01` |
| `RECON-CAT-RLS-01` | `CROSS_DB` | `Shop_CatalogDb.cat.Products` | Rows visible when `SESSION_CONTEXT('OrganizationId') IS NULL` == `0` | **`BUG-DB-01`** |

## 2. Isolated QA Database Migration (`Shop_QaDb`)
`QA/sql/migrations/03_Shop_QaDb_Advanced_Validation.sql` defines 6 isolated QA tables (`qat.BusinessRules`, `qat.GeneratedTestCases`, `qae.AssertionResults`, `qat.StateTransitionMatrices`, `qae.ReconciliationReports`, `qar.CoverageSnapshots`) and 100% Stored Procedures (`qat.usp_BusinessRule_Upsert`, `qae.usp_AssertionResult_Record`, `qae.usp_Reconciliation_Save`, `qar.usp_CoverageSnapshot_Save`).

## 3. Blocked Write-DB Validations (Honest Disclosure)
Direct Stored Procedure write-mutation tests (e.g., `ord.usp_Order_Return_Create`, concurrent reservation lock tests, rollback atomicity tests) are **BLOCKED** against protected shared SQL instance by `EnvironmentGuard` until an isolated QA copy of the 9 ERP databases is restored on `<ISOLATED_SQL_INSTANCE>` (currently verified ONLINE with `0` user DBs).
