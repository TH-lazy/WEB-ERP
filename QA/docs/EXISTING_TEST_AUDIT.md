# EXISTING TEST AUDIT — ERP ELITE V6.2

> **Verified Execution**: `dotnet test API/TESTS/ERP.UnitTests/ERP.UnitTests.csproj -c Release` -> **74/74 Passed in 2.44s** (2026-11-27).

## 1. File-by-File Quality Assessment

| Test File | Test Count | Genuine Tests | Tautological / Mirror Tests | Critical Audit Findings |
| :--- | :-: | :-: | :-: | :--- |
| `API/TESTS/ERP.UnitTests/CoreDomainAndAlgorithmsTests.cs` | 41 | 33 | **8** | `ExactCogsCalculation`, `LoyaltyClawback`, `SupplierApDebt`, `OrderEarnedPoints`, `AccountingIncomeStatement`, `MultiLevelWorkflow`, `SaasSubscriptionQuota`, `OfflineHandheldQueue` NEVER invoke any production class — they compute arithmetic on local variables inside the test body! |
| `API/TESTS/ERP.UnitTests/SystemHardeningTests.cs` | 10 | 2 | **8** | `S03–S10` declare private local mirror helpers (`CanExecuteLoyaltyTransaction`, `RedactCostFields`, `IsGatewayInternalEventRoute`, etc.) inside the test file instead of calling real `LoyaltyController`, `ProductsController`, `OrdersController`, `InventoryBalanceController`, or `ApiGateway`. Masked `BUG-GW-01`, `BUG-SEC-06`, `BUG-SEC-07`, `BUG-SEC-10`. |
| `API/TESTS/ERP.UnitTests/IamSecurityAuditTests.cs` | 18 | 18 | 0 | Genuine unit tests of `JwtTokenService`, `PermissionAuthorizationHandler`, `PermissionEvaluator`, `TotpHelper`, `InternalServiceTokenHelper`. However, `T11_T12` manually injects cache snapshot, hiding real cache-invalidation inversion (`BUG-SEC-02`). |
| `API/TESTS/ERP.UnitTests/FormulaPricingAndCategoryTests.cs` | 5 | 5 | 0 | Genuine unit tests of `FormulaPricingEngine`. Missing integration test with `OrderDomainRules` (missed 100× VAT mismatch `BUG-FIN-03`). |
| `tests/e2e/multi-store.spec.mjs` | 4 | 4 | 0 | Uses Node `fetch()` only (no Playwright browser), covers 2/16 ports, not integrated into CI. |
| `tests/load/k6-oversell-test.js` | 2 | 0 | **2 (Misleading)** | Named "Anti-Overselling Load Test", yet ONLY sends `GET /api/products/paged` and `GET /health` — zero checkout/reserve concurrency! |
| **TOTAL (xUnit)** | **74** | **58 (78.4%)** | **16 (21.6%)** | **High False-Confidence Risk** |

## 2. Independent QA Audit Suite Added (`QA/automation/dotnet/ERP.QaAuditTests`)
- **23/23 real tests** directly invoking real production classes/controllers/middleware (`OrderDomainRules`, `FormulaPricingEngine`, `AccountingAppService`, `TenantContextMiddleware`, `PermissionAuthorizationHandler`, `DynamicPermissionPolicyProvider`, `PaymentAppService`, `InventoryBalanceController`, `PaymentsController`, `CustomersController`, `WorkflowsController`, `AuthController`, `PlatformAppService`, `JwtTokenService`, `PermissionEvaluator`) — proving 15 distinct defects with zero mocks/mirrors.
