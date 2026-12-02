# ERP ELITE — Multi-Layer Validation Rule Catalog (V01–V16 & 26 Input Payload Classes)

## 1. Sixteen Mandatory Validation Layers (`ValidationCategory`)
| Code | Layer | What Is Verified | Primary Engine / Runner |
|---|---|---|---|
| `V01_HTTP` | HTTP Transport | Status code range, headers, content-type, latency | `http-api-probe`, `AdvancedAssertionEngine` |
| `V02_SCHEMA` | Contract Schema | Required JSON keys, types, nullability, envelope format | `SchemaValid`, `JsonPathEquals` |
| `V03_INPUT` | Input Validation | Rejection of all 26 negative/boundary/malformed payload classes (never HTTP 500) | `InputValidationPayloadLibrary` |
| `V04_BUSINESS_RULE` | Domain Rules | Versioned ERP business formulas, discount/tax/return/workflow rules | `BusinessRuleRegistryService` |
| `V05_DATABASE` | Database Integrity | Row count, existence, zero orphans, zero duplicates, column values | `DataReconciliationEngine` |
| `V06_TRANSACTION` | Transaction & Concurrency | Atomicity, rollback on error, RowVersion optimistic locking | `StateMachineTestingEngine`, `BeforeAfterDelta` |
| `V07_STATE_TRANSITION` | State Machine | Allowed vs disallowed entity lifecycle transitions (11 entities) | `StateMachineTestingEngine` |
| `V08_FINANCIAL` | Financial & Accounting | TT200 DR==CR, Exact COGS vs 70% fallback, MWAC, VAT rate parity | `FinancialOracleEngine`, Differential Oracle |
| `V09_INVENTORY` | Inventory Conservation | `QtyOnHand >= 0`, `QtyReserved >= 0`, `QtyReserved <= QtyOnHand`, `QtyAvailable == QtyOnHand - QtyReserved` | `InventoryConservation`, Property-Based Oracle |
| `V10_SECURITY` | AuthN / AuthZ / OWASP | JWT validation, RBAC allow/deny, Customer 403 block, security headers | `security-probe`, QA RBAC |
| `V11_TENANT_ISOLATION` | Multi-Tenant Isolation | Zero cross-tenant leakage, SQL RLS fail-closed on NULL `SESSION_CONTEXT` | `TenantIsolation`, `RECON-CAT-RLS-01` |
| `V12_EVENT` | Messaging & Outbox | Outbox drain, eventual consistency polling, idempotent `EventEffectOnce` | `EvaluateEventuallyAsync`, `RECON-EVT-OUTBOX-01` |
| `V13_CACHE` | Cache Consistency | Cache invalidation on mutation (BLOCKED while Redis offline) | Dynamic Service Discovery |
| `V14_UI` | Frontend E2E & DOM | Zero console/page errors, real API binding, visual screenshot/video evidence | `playwright-e2e` |
| `V15_AUDIT` | Audit & Compliance | Immutable QA audit log entries, PBKDF2 password hash compliance | `RECON-IAM-PBKDF2-01`, `/api/qa/audit-logs` |
| `V16_PERFORMANCE` | Latency & Throughput | Response time budgets & load profiles (k6 CLI optional / honest BLOCKED if absent) | `k6-performance` |

## 2. All 26 Shared Input Validation Payload Classes (`InputValidationPayloadLibrary`)
| Code | Category | Target Layer | Expected Rejection / Behavior |
|---|---|---|---|
| `INP-NULL` | NULL | API | HTTP 400 Required field |
| `INP-MISSING` | MissingField | API | HTTP 400 Missing required field |
| `INP-EMPTY` | EmptyString | API | HTTP 400 Non-empty required |
| `INP-WHITESPACE` | Whitespace | API | HTTP 400 Blank string rejected |
| `INP-UNICODE` | Unicode | UI | UTF-8 preserved cleanly (Vietnamese/CJK/Emoji) |
| `INP-TYPE` | InvalidDataType | API | HTTP 400 Model binding error (catches `BUG-FE-01`) |
| `INP-JSON` | InvalidJson | API | HTTP 400 Malformed JSON rejected |
| `INP-CTYPE` | InvalidContentType | API | HTTP 415 Unsupported Media Type |
| `INP-OVERFLOW` | NumericOverflow | DOMAIN | HTTP 400 Overflow rejected (never 500) |
| `INP-DEC-PREC` | DecimalPrecision | DOMAIN | Deterministic rounding (`AwayFromZero`) |
| `INP-NEG` | NegativeNumbers | DOMAIN | HTTP 400 Negative Qty/Price/Tax rejected (`BUG-FIN-01`) |
| `INP-ZERO` | ZeroValues | DOMAIN | HTTP 400 Qty=0; server catalog price enforced |
| `INP-MIN` | MinimumValues | DOMAIN | Accepted at Min; rejected at Min-step |
| `INP-MAX` | MaximumValues | DOMAIN | Accepted at Max; rejected at Max+step |
| `INP-BAD-DATE` | InvalidDate | API | HTTP 400 Invalid DateTime (`2026-02-30`) |
| `INP-LEAP-DATE` | LeapYear | DOMAIN | `2024-02-29` valid; `2025-02-29` rejected |
| `INP-BAD-REF` | InvalidReferenceId | DATABASE | HTTP 404/400 (never orphan or 500) |
| `INP-DEL-REF` | DeletedReference | DATABASE | HTTP 400/409 Inactive entity rejected |
| `INP-XTENANT-REF` | CrossTenantReference | DOMAIN | HTTP 403/404 Tenant isolation enforced |
| `INP-DUP-SKU` | DuplicateSKU | DATABASE | HTTP 409 UNIQUE constraint handled |
| `INP-DUP-BARCODE` | DuplicateBarcode | DATABASE | HTTP 409 Duplicate barcode rejected |
| `INP-DUP-IMEI` | DuplicateIMEI | DATABASE | HTTP 409 Duplicate serial rejected |
| `INP-BAD-ENUM` | InvalidEnum | API | HTTP 400 Unknown enum rejected |
| `INP-LONG-STR` | ExcessiveStringLength | DATABASE | HTTP 400 Max length (never SQL 2628) |
| `INP-UNEXPECTED` | UnexpectedFields | API | Mass-assignment fields ignored/rejected |
| `INP-BAD-STATE` | InvalidState | DOMAIN | HTTP 400/409 Terminal state violation |
