# ERP ELITE — Security & Multi-Tenant Validation Matrix (v3.0)

## 1. Security & RBAC Verification Matrix (`V10_SECURITY`, `V11_TENANT_ISOLATION`, `V15_AUDIT`)
| Check Code | Category | Test Scenario | Expected Behavior | Verification Evidence |
|---|---|---|---|---|
| `SEC-QA-01` | QA RBAC | `CUSTOMER` account accesses any `/api/qa/*` endpoint | HTTP `403` (`ERR_QA_CUSTOMER_FORBIDDEN`) | Live verified in AC-09 |
| `SEC-QA-02` | QA RBAC | `MANUAL_TESTER` invokes `POST /api/qa/gates/evaluate` | HTTP `403` (`ERR_QA_FORBIDDEN`) | Live verified in AC-09 |
| `SEC-QA-03` | QA RBAC | `QA_ARCHITECT` invokes `/api/qa/advanced/*` | HTTP `200` + immutable entry in `qa-audit-logs` | Live verified in AC-01..AC-16 |
| `SEC-ERP-01` | AuthN | Unauthenticated `GET /api/orders` via `ApiGateway :5100` | HTTP `401 Unauthorized` (or `503` if OrderService offline; never `200` data leak) | Live verified in AC-03 |
| `SEC-ERP-02` | Input / Injection | Malformed GUID `/api/products/not-a-valid-guid-999` + Bounded Fuzz vectors | HTTP `400/404` (never `500` stack trace or SQL error) | Live verified in AC-03 |
| `SEC-DB-01` | Multi-Tenant RLS | Query `Shop_CatalogDb.cat.Products` with `SESSION_CONTEXT('OrganizationId') IS NULL` | MUST return `0` rows (Fail-Closed) | **FAILS ON Live Read-Only SQL** (`BUG-DB-01` returns all `43,235` products!) |
| `SEC-IAM-01` | Credential Storage | Inspect `Shop_IdentityDb.iam.Users` for non-PBKDF2 hashes | `0` rows without `PBKDF2$%` prefix | Live verified via `RECON-IAM-PBKDF2-01` |
| `SEC-ENV-01` | EnvironmentGuard | Attempt `DESTRUCTIVE` / `LOAD` / `CHAOS` / `CONCURRENCY_WRITE` on protected shared SQL instance / Production | Strictly BLOCKED (`HTTP 400/403` + `IsAllowed = false`) | Live verified in AC-17 & xUnit |
| `SEC-HDR-01` | OWASP Headers | Inspect `ERP.QA.Api` HTTP responses | `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy` present | Enforced in `Program.cs` middleware |
| `SEC-REDACT-01` | Secret Safety | Log & evidence storage redaction | Bearer tokens, passwords, connection strings redacted via `SecretRedactor` | Enforced across all runners |

## 2. Automated Generation of AuthZ & Cross-Tenant Cases
For every ERP controller action decorated with `[Authorize]` (and without `[AllowAnonymous]`), `ApiContractTestCaseGenerator` automatically generates a `P0 CRITICAL` `[AuthZ + Tenant]` test case asserting both `V10_SECURITY` (`401` unauthenticated) and `V11_TENANT_ISOLATION` (`0` cross-tenant rows).
