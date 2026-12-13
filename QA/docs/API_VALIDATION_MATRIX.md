# ERP ELITE — API Validation Matrix (v3.0)

> **Source Audit Finding**: Across all 10 ERP DTO files (`API/**/*Models*.cs`), **`0` ASP.NET Data Annotations** (`[Required]`, `[Range]`, `[MaxLength]`, `[StringLength]`, `[RegularExpression]`, `[EmailAddress]`) exist! Validation relies exclusively on ad-hoc controller checks and downstream SQL constraints.

## 1. Automated Contract Coverage Strategy
`ApiContractTestCaseGenerator` parses all ERP `*Controller*.cs` and `*Models*.cs` files to synthesize 4 mandatory test classes per endpoint:
1. **POSITIVE (`V01`, `V02`, `V04`)**: Valid contract payload, HTTP 2xx, JSON schema & business invariants.
2. **NEGATIVE (`V01`, `V03`, `V05`)**: Negative numbers (`-50`), invalid GUID (`NOT-A-GUID`, catches `BUG-FE-01`), malformed JSON, mass-assignment probes (`isAdmin: true`) -> MUST return `400/401/403/422` and NEVER `500` or unintended DB writes.
3. **BOUNDARY (`V01`, `V03`, `V04`)**: Precision-aware `Min-1`, `Min`, `Min+1`, `Max-1`, `Max`, `Max+1` (`decimal(18,2)`, `int`, `nvarchar(200)` -> catches SQL Error `2628`).
4. **AUTHORIZATION & TENANT ISOLATION (`V01`, `V10`, `V11`)**: Unauthenticated -> `401`; Customer on protected shared SQL instance/Staff/QA -> `403`; Cross-Tenant `OrganizationId` -> `403/404` & `0` leaked rows.

## 2. Critical API Validation Rules by Service
| Service | Port | High-Risk Endpoints | Mandatory Negative & Boundary Probes |
|---|---|---|---|
| `ApiGateway` | `5100` | `/api/products/{id}`, `/api/orders`, `/api/accounting/*` | Invalid GUID path (`not-a-guid` -> 400/404), Unauth protected route -> 401, Rate limit & OWASP headers |
| `IdentityService` | `5101` | `/api/auth/login`, `/api/auth/refresh`, `/api/users` | Empty credentials, revoked refresh token replay, Customer role elevation |
| `ProductService` | `5102` | `/api/products`, `/api/products/{id}`, `/api/variants` | Duplicate SKU (`409`), Negative price (`-1`), Oversized name (`len=256`), Non-GUID ID |
| `InventoryService` | `5165` | `/api/inventory/reserve`, `/api/inventory/receive`, `/api/inventory/transfer` | Qty <= 0, Zero UnitCost inbound (`BUG-FIN-05`), Reserve > QtyOnHand |
| `OrderService` | `5103` | `/api/orders`, `/api/orders/{id}/return`, `/api/payments` | Negative Qty/Discount/Tax (`BUG-FIN-01`), VAT unit (`0.10` vs `10%`, `BUG-FIN-03`), Hardcoded non-GUID customer (`BUG-FE-01`) |
| `PurchaseService` | `5104` | `/api/purchase-orders`, `/api/goods-receipts` | `DRAFT -> RECEIVED` state jump (`BUG-PUR-02`), Over-receipt > OrderedQty |
| `CrmService` | `5105` | `/api/customers`, `/api/loyalty/*` | Negative points redemption, Invalid GUID customer ID, Cross-tenant customer read |
| `AccountingService` | `5108` | `/api/journals`, `/api/reports/*` | Unbalanced DR != CR journal, Sales return missing VAT/COGS (`BUG-ACC-02`) |
| `PlatformService` | `5107` | `/api/approvals`, `/api/subscriptions` | Double-approve idempotency, Suspended tenant mutation |
| `SettingsService` | `5106` | `/api/settings/*` | TaxRate < 0 or > 30%, Secret field leakage in GET response |

## 3. Happy-Path-Only Policy
Per Section 15 (`IntelligentCoverageAnalyzer`), an API with only a Positive/Smoke test is explicitly classified in `ApisHappyPathOnly` and `ApisMissingNegativeTests` and is **NEVER** reported as Fully Covered.
