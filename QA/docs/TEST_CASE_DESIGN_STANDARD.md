# ERP ELITE — Enterprise Test Case Design Standard (v3.0)

## 1. Mandatory Test Case Anatomy
Every test case (human-authored or automatically synthesized by `ApiContractTestCaseGenerator`) MUST define:
1. **CaseCode & Title**: Unique deterministic identifier (`GEN-{MODULE}-{VERB}-{N}-{TECHNIQUE}`).
2. **Module & Requirement Reference**: Traceable to ERP Controller, SQL Constraint, or Business Rule Code (`BR-*`).
3. **Design Technique**: One of 16 standard techniques (`POSITIVE`, `NEGATIVE`, `BOUNDARY`, `EQUIVALENCE`, `DECISION_TABLE`, `STATE_TRANSITION`, `CRUD`, `INVALID_REF`, `DUPLICATE`, `AUTHORIZATION`, `TENANT_ISOLATION`, `CONCURRENCY`, `IDEMPOTENCY`, `FINANCIAL`, `INTEGRATION`, `ERROR_RECOVERY`).
4. **Validation Categories (`V01`–`V16`)**: Explicit multi-layer checklist. A test checking only `V01_HTTP` (HTTP 200) is NEVER sufficient for business verification.
5. **Preconditions & Parameterized Input Payload**: Reproducible, zero hardcoded magic assumptions.
6. **Ordered Test Steps & Expected Outcome**: Clear pass/fail criteria.
7. **Mandatory Assertions (`AssertionSpec[]`)**: Evaluated via `AdvancedAssertionEngine`; ANY failed mandatory assertion fails the test even if HTTP status is 200.
8. **Approval Status**: Ambiguous or conflict-bearing candidates are tagged `NEEDS_REVIEW` (never silently auto-approved as gospel).

## 2. Automated Generation Rules (ERP ELITE Codebase)
`ApiContractTestCaseGenerator` inspects real source artifacts:
- `API/**/*Controller*.cs`: Route templates, HTTP verbs, `[Authorize]` vs `[AllowAnonymous]`.
- `API/**/*Models*.cs`: DTO properties and DataAnnotation coverage (**Audited Finding**: `0` Data Annotations across all 10 ERP DTO files -> automatic `P0 HIGH-RISK NEGATIVE` generation for every endpoint).
- `SQL/**/*.sql`: `CHECK`, `UNIQUE`, and `CREATE UNIQUE INDEX` constraints.
- `BusinessRuleRegistryService` & `StateMachineTestingEngine`: Rules across all 10 ERP modules and invalid/concurrent/compensation transitions across all 11 ERP entities.

## 3. Deduplication & Prioritization
- Deduplication signature: `{ModuleName}|{HttpMethod}|{EndpointOrTarget}|{DesignTechnique}|{Title}`.
- **High-Risk Override**: Financial (`ORDER`, `ACCOUNTING`, `INVENTORY`), Security (`IAM`, RBAC), and Multi-Tenant Isolation tuples are ALWAYS retained during Pairwise reduction (`GeneratePairwiseWithHighRiskOverride`).

## 4. Boundary Value & Equivalence Partitioning Standard
- Precision-aware step calculation via `InputValidationPayloadLibrary.GenerateNumericBoundaries`:
  - `int` (scale 0): step = `1`
  - `decimal(18,2)` (scale 2): step = `0.01`
  - `decimal(18,4)` (scale 4): step = `0.0001`
- Always emits 6 points: `Min-step`, `Min`, `Min+step`, `Max-step`, `Max`, `Max+step`.
- String columns (`nvarchar(N)`): emits `len=min-1`, `len=min`, `len=min+1`, `len=max-1`, `len=max`, `len=max+1` (catching SQL Error `2628` truncation).
