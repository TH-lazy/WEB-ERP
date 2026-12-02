# QUALITY GATE POLICY — ERP ELITE Release Validation

> **Policy Version**: `QGP-v1.0` | **Enforcement Engine**: `ERP.QA.Domain.Services.QualityGateEvaluator`

## 1. Decision Outcomes
- **`GO`**: All mandatory gate rules pass AND zero critical tests are `NOT_RUN`/`BLOCKED` AND zero open `S0`/`S1` defects exist.
- **`CONDITIONAL_GO`**: Zero open `S0` defects, zero financial/tenant/inventory failures, and any minor/major threshold deviation has an approved, unexpired `RiskException` (excluding non-waivable rules).
- **`NO_GO`**: Any open `S0 (Blocker)` or `S1 (Critical)` defect, OR any failed Security / Multi-Tenant / Financial Reconciliation / Inventory Integrity test, OR execution pass rate below policy threshold.
- **`INSUFFICIENT_EVIDENCE`**: One or more required critical tests / suites are `NOT_RUN`, `BLOCKED`, or lack verified evidence (prevents false `GO` when environment is incomplete!).

## 2. Non-Waivable Rules (Cannot Be Overridden by Risk Exception)
1. `RULE-SEC-TENANT`: Zero open cross-tenant data leak or BOLA/IDOR vulnerabilities.
2. `RULE-FIN-RECON`: Zero open financial fraud, VAT miscalculation, or unbalanced GL / double-posting defects.
3. `RULE-INV-OVERSELL`: Zero overselling or stock-card data loss defects.
4. `RULE-PROD-GUARD`: Destructive/load/chaos tests must never target production.

## 3. Standard Metric Formulas (`QaMetricsCalculator`)
- `ExecutionPassRate = Passed / (Passed + Failed)` — returns `null` (`N/A`) when `Passed + Failed == 0`. `BLOCKED`, `SKIPPED`, `NOT_RUN`, `ERROR` are reported separately and NEVER inflate pass rate.
- `RequirementCoverage = RequirementsWithLinkedTests / TotalRequirementsInScope`.
- `VerifiedRequirementCoverage = RequirementsWithPassingEvidence / TotalRequirementsInScope`.
