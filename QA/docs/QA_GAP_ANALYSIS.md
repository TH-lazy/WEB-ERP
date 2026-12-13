# QA GAP ANALYSIS — ERP ELITE V6.2 vs. Enterprise QA Platform Target

| Capability Area | Current State (AS-IS) | Enterprise Target (TO-BE) | Gap Severity | Planned Phase |
| :--- | :--- | :--- | :-: | :-: |
| **QA Control Plane & DB** | None; static Markdown docs + ad-hoc scripts | Modular Monolith ASP.NET Core 8 Control Plane + `Shop_QaDb` (100% Stored Procedures, zero inline SQL) | **Critical** | Phase 2 (MVP) |
| **System Discovery & Diff** | Manual/one-off scripts; dossier drifted by +7 APIs, -17 tables | Automated source/SQL/route discovery scanner with persisted snapshots & drift detection | **High** | Phase 2 (MVP) |
| **Environment Guard** | None; manual discipline prevents hitting protected shared DB | Fail-closed `EnvironmentGuard` verifying target host/DB fingerprint, allowlist, and test-type policy | **Critical** | Phase 2 (MVP) |
| **Execution Orchestration** | Manual CLI `dotnet test` / `node` commands | Queue, worker leasing, heartbeat, timeout, cancel, bounded retry preserving prior FAIL attempts | **High** | Phase 2 (MVP) |
| **Runner Adapters & Security** | Unnormalized raw stdout; 16/74 existing unit tests fake | Allowlisted `IRunnerAdapter` framework (xUnit TRX, HTTP API, SQL Read-Only, Financial Oracle, Playwright, k6) | **Critical** | Phase 2–3 |
| **Defect & Release Gate** | Static `BUG_REGISTER.md`; manual NO-GO review | DB-backed Defect Lifecycle + Automated `QualityGateEvaluator` (`GO`/`CONDITIONAL_GO`/`NO_GO`/`INSUFFICIENT_EVIDENCE`) | **High** | Phase 2 & 5 |
| **QA Security (RBAC)** | None | Dedicated `qa.*` (26 permissions, 13 roles), customer denial, independent execution/env checks, immutable audit | **Critical** | Phase 2 (MVP) |
| **Evidence Management** | Local files in `QA/reports/` without SHA-256 verification or redaction | Evidence store with SHA-256 digest, PII/secret redaction, access control & retention policy | **High** | Phase 2 (MVP) |
| **QA Dashboard UI** | None | React 19 + Vite Enterprise Dashboard reading 100% live data from `ERP.QA.Api` (0 hardcoded KPIs) | **High** | Phase 2 (MVP) |
| **Browser E2E & Perf** | `multi-store.spec.mjs` (3 fetch calls); `k6-oversell-test.js` (GET-only!) | Playwright 16-port Chromium visual/E2E + k6 6-scenario real anti-oversell & chaos runners | **High** | Phase 3–4 |
| **AI Test Assistant** | None | Optional provider adapter generating DRAFT cases with prompt-injection & redaction guards | **Medium** | Phase 6 |
