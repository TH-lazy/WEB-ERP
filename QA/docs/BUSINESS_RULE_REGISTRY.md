# ERP ELITE — Versioned Business Rule Registry (10 Modules)

> **Implementation**: `BusinessRuleRegistryService` (`QA/src/ERP.QA.Application/AdvancedValidationServices.cs`)
> **API Endpoints**: `GET /api/qa/advanced/business-rules`, `GET /api/qa/advanced/business-rules/{ruleCode}/impact`
> **SQL Table & SP**: `qat.BusinessRules`, `qat.usp_BusinessRule_Upsert`

## 1. Rule Origin Classification
- `APPROVED_BUSINESS_RULE`: Confirmed enterprise requirement / business policy.
- `DOCUMENTED_RULE`: External statutory or specification rule (e.g., Circular 200 / TT200).
- `DATABASE_CONSTRAINT`: Enforced directly by SQL `CHECK` / `UNIQUE` constraints.
- `CODE_DERIVED_RULE`: Extracted from ERP microservice logic.
- `INFERRED_RULE`: Identified gap requiring business owner sign-off (`NEEDS_REVIEW`).

## 2. Registered ERP Business Rules & Confirmed Requirement Conflicts
| Rule Code | Module | Ver | Origin | Severity | Status / Conflict | Formula / Core Invariant |
|---|---|---|---|---|---|---|
| `BR-IAM-01` | IAM | 1.0 | `APPROVED_BUSINESS_RULE` | S0 | `APPROVED` | `PasswordHash LIKE 'PBKDF2$%'` |
| `BR-IAM-02` | IAM | 1.0 | `APPROVED_BUSINESS_RULE` | S0 | `APPROVED` | `AccountType=='CUSTOMER' => HTTP 403` on protected shared SQL instance/QA |
| `BR-IAM-03` | IAM | 1.1 | `CODE_DERIVED_RULE` | S0 | **CONFLICT (`BUG-DB-01`)** | SQL RLS must fail closed when `SESSION_CONTEXT('OrganizationId') IS NULL` (currently returns 43,235 rows!) |
| `BR-CAT-01` | CATALOG | 1.0 | `DATABASE_CONSTRAINT` | S1 | `APPROVED` | `UNIQUE(OrganizationId, SkuCode)` & Barcode |
| `BR-CAT-02` | CATALOG | 1.0 | `APPROVED_BUSINESS_RULE` | S0 | `APPROVED` | `UnitPrice >= 0` & server-authoritative checkout price (`BUG-FIN-01`) |
| `BR-INV-01` | INVENTORY | 1.0 | `DATABASE_CONSTRAINT` | S0 | `APPROVED` | `QtyOnHand >= 0, QtyReserved >= 0, QtyReserved <= QtyOnHand` |
| `BR-INV-02` | INVENTORY | 1.1 | `APPROVED_BUSINESS_RULE` | S0 | **CONFLICT (`BUG-FIN-05`)** | Zero-cost inbound must not dilute MWAC (`11` live stocked rows have `AvgCost=0`) |
| `BR-INV-03` | INVENTORY | 1.0 | `CODE_DERIVED_RULE` | S1 | `APPROVED` | Outbox messages drained idempotently (`18` stuck `Pending` on protected shared SQL instance) |
| `BR-ORD-01` | ORDER | 1.2 | `APPROVED_BUSINESS_RULE` | S0 | **CONFLICT (`BUG-FIN-03`)** | VAT rate unit mismatch (`0.10` fraction vs `10` percent -> `-99%` tax drift!) |
| `BR-ORD-02` | ORDER | 1.1 | `CODE_DERIVED_RULE` | S1 | **CONFLICT (`BUG-ORD-01`)** | Partial return MUST transition to `PARTIALLY_RETURNED`, not `RETURNED` |
| `BR-ORD-03` | ORDER | 1.0 | `APPROVED_BUSINESS_RULE` | S0 | **CONFLICT (`BUG-FIN-00`)** | `SalesOrderLines.UnitCostSnapshot IS NOT NULL` (`12/12` live rows are `NULL`, triggering 70% fallback COGS!) |
| `BR-PUR-01` | PURCHASE | 1.0 | `INFERRED_RULE` | S1 | **NEEDS_REVIEW (`BUG-PUR-02`)** | Strict PO state machine missing in `PurchaseService` |
| `BR-CRM-01` | CRM | 1.0 | `APPROVED_BUSINESS_RULE` | S1 | `APPROVED` | Valid `CustomerId` Guid required (catches `BUG-FE-01` hardcoded `'GOLD-9999-PM'`) |
| `BR-LOY-01` | LOYALTY | 1.0 | `APPROVED_BUSINESS_RULE` | S2 | `APPROVED` | `PointsBalance >= 0` & idempotent earn/redeem per OrderId |
| `BR-ACC-01` | ACCOUNTING | 1.0 | `DOCUMENTED_RULE` | S0 | `APPROVED` | TT200 `SUM(Debit) == SUM(Credit) > 0` |
| `BR-ACC-02` | ACCOUNTING | 1.1 | `DOCUMENTED_RULE` | S0 | **CONFLICT (`BUG-ACC-02`)** | Sales Return must reverse VAT (`3331`) + COGS/Inventory (`156/632`), currently omitted |
| `BR-PLT-01` | PLATFORM | 1.0 | `CODE_DERIVED_RULE` | S1 | `APPROVED` | Approval & Subscription RBAC + Tenant isolation |
| `BR-SET-01` | SETTINGS | 1.0 | `APPROVED_BUSINESS_RULE` | S1 | `APPROVED` | TaxRate `[0, 0.30]` bounds + secret masking in GET/logs |

## 3. Change Impact Analysis
Calling `GET /api/qa/advanced/business-rules/{ruleCode}/impact` returns:
- Impacted test case codes (`RelatedTestCases`)
- Sibling rules in the same module
- Conflict status & recommended regression suite (`REGRESSION_{MODULE}`)
