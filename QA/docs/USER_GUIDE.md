# USER GUIDE — ERP ELITE Enterprise QA Platform

## 1. Access & Role Model
The QA Platform is strictly for internal engineering, QA, and release staff (`QA_STAFF`). ERP `CUSTOMER` accounts are unconditionally rejected with `HTTP 403 ERR_QA_CUSTOMER_FORBIDDEN`.

Supported QA roles:
- `QA_ARCHITECT` — Full control (discovery, cases, suites, execution, environments, defects, quality gates, audit).
- `QA_LEAD` — Test plans, execution, defect verification, release gate evaluation.
- `AUTOMATION_ENGINEER` — Test authoring, suites, execution, defect triage.
- `MANUAL_TESTER` — View/create cases, run safe tests, log defects (cannot evaluate Release Gates or modify Environments).
- `DEVELOPER` — View dashboard, cases, runs, evidence, defects, and update defect status (cannot mark `VERIFIED` or approve gates).
- `RELEASE_MANAGER` — View dashboards/reports and evaluate Release Gates.
- `READ_ONLY_AUDITOR` — Read-only access to dashboards, reports, evidence, and audit logs.

## 2. Core Workflows
### A. System Discovery
1. Navigate to **System Catalog**.
2. Click **Scan Workspace Now** (`POST /api/qa/discovery/scan`).
3. Inspect discovered ERP services, REST endpoints, Stored Procedures, and React routes.

### B. Authoring Test Cases & Suites
1. Navigate to **Test Management**.
2. Create a test case linked to an **allowlisted Runner Adapter** (`xunit-dotnet`, `http-api-probe`, `financial-oracle`, `sql-readonly-assertion`).
3. Every save creates an immutable version snapshot (`TestCaseVersionRecord`) for audit traceability.

### C. Executing Tests Safely
1. Navigate to **Test Execution**.
2. Choose a **Suite** and a **Target Environment**.
3. Click **Run Now** (`POST /api/qa/runs`).
4. `EnvironmentGuard` validates every test case before execution:
   - Mutating / Destructive / Load / Chaos runs targeting Production or Protected Shared DBs (`PROTECTED-SHARED-READONLY`) are **fail-closed `BLOCKED`**.
   - Real runner outputs (e.g., `.trx` XML, JSON findings) are saved to `QA/artifacts/` with SHA-256 digests.
5. Click **Inspect** on any run to view normalized results (`PASS` / `FAIL` / `BLOCKED` / `SKIPPED`), failure classification, and download verified evidence.

### D. Defect Triage & Auto-Proposals
- High-severity (`CRITICAL`/`HIGH`) failures automatically propose deduplicated defects keyed by deterministic fingerprint (`SHA-256` of module + case + message).
- Use **Defect Management** to triage (`TRIAGED`) and verify (`VERIFIED`, requires `QA_LEAD` or `QA_ARCHITECT`).

### E. Evaluating Release Quality Gates
1. Navigate to **Release Gates**.
2. Specify Release Tag, minimum Pass Rate %, and comma-separated required critical test case codes.
3. Click **Compute Verdict**:
   - `NO_GO`: Open `S0_BLOCKER` or `S1_CRITICAL` defects exist, or pass rate is below threshold.
   - `INSUFFICIENT_EVIDENCE`: Any required critical case has no executed `PASS` evidence.
   - `GO`: All mandatory checks passed with verified evidence and zero blocking defects.
