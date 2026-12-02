# QA CHANGELOG — ERP ELITE Enterprise QA Platform

## [v2.0.0-autonomous] — 2026-11-28

### Added — Autonomous QA Execution Engine, Real Runners, SSE Live Center & CLI
- **Audit & Design Docs**: Authored [QA_EXECUTION_GAP_ANALYSIS.md](./QA/docs/QA_EXECUTION_GAP_ANALYSIS.md), [QA_EXECUTION_ARCHITECTURE.md](./QA/docs/QA_EXECUTION_ARCHITECTURE.md), [QA_RUNNER_STATUS.md](./QA/docs/QA_RUNNER_STATUS.md), [QA_AUTONOMOUS_TESTER_DESIGN.md](./QA/docs/QA_AUTONOMOUS_TESTER_DESIGN.md), and [QA_STARTUP_GUIDE.md](./QA/docs/QA_STARTUP_GUIDE.md).
- **Autonomous QA Orchestrator & 6 Execution Modes**: `QUICK_SMOKE`, `FULL_SYSTEM_AUDIT`, `AUTONOMOUS_EXPLORATORY`, `MODULE_AUDIT`, `REGRESSION`, `CONTINUOUS_QA` with Pause, Resume, Cancel, Emergency Stop, and Retry Failed controls.
- **Startup Auto-Execution & Crash Recovery**: Workers auto-register `ONLINE` with real host capabilities (`Chrome/Edge`, `k6`, 9 adapters), run safe Startup ERP Health Checks, automatically recover interrupted `RUNNING`/`LEASED` runs after restart, and support safe `AutoStartSmokeTest`.
- **5 New Real Allowlisted Runner Adapters** (total 9 allowlisted adapters):
  - `playwright-e2e` (`playwright-core` driving real Chrome/Edge with `.png` screenshots, `.zip` traces, console/network logs, Headless/Headed/SlowMo).
  - `business-scenario` (chained Order-to-Cash & Procure-to-Pay cross-DB SQL + Financial Oracle reconciliation).
  - `security-probe` (live Gateway OWASP/auth + SQL Row-Level Security NULL context audit).
  - `k6-performance` (honestly reports `BLOCKED` when `k6` is absent; executes real k6 when installed).
  - `ai-tester-agent` (9-step bounded Senior Tester cycle `DISCOVER -> REVIEW` with deterministic fallback when no LLM provider is configured).
- **Live Execution Center UI (`QA/web`) + SSE Streaming**: Real-time `/api/qa/stream/events` Server-Sent Events, structured Live Execution Log Console, live progress bar (never 100% until finished), Worker Registry table, ERP Health diagnostics, and honest Idle Reason banners.
- **CLI & Turnkey Startup Scripts**: `QA/scripts/qa.ps1` (`doctor`, `discover`, `smoke`, `run`, `status`, `cancel`, `pause`, `resume`, `stop`, `report`), `QA/scripts/start-qa-platform.ps1`, and 18-criteria live verifier `QA/scripts/verify-autonomous-engine-live.mjs`.

## [v1.0.0-mvp] — 2026-11-27

### Added — Phase 0 (Audit & Baseline Discovery)
- Created comprehensive ERP ELITE V6.2 audit baseline across `QA/` (`SYSTEM_INVENTORY.md`, `REQUIREMENT_MATRIX.md`, `MASTER_TEST_PLAN.md`, `TEST_STRATEGY.md`, `TEST_DATA_PLAN.md`, `API_TEST_MATRIX.md`, `DATABASE_TEST_MATRIX.md`, `SECURITY_TEST_MATRIX.md`, `BUSINESS_TEST_CASES.md`, `FINANCIAL_TEST_CASES.md`, `BUG_REGISTER.md`, `TEST_EXECUTION_LOG.md`, `PRODUCTION_READINESS.md`).
- Cataloged 56 real defects/findings (7 Blocker, 13 Critical, 22 Major, 10 Minor, 4 Trivial) with live evidence in `QA/reports/`.
- Created Phase 0 platform assessment docs (`QA/docs/CURRENT_STATE.md`, `QA/docs/QA_GAP_ANALYSIS.md`, `QA/docs/EXISTING_TEST_AUDIT.md`).

### Added — Phase 1 (Architecture, Database, Security & ADRs)
- Authored architecture & design blueprints: `QA_ARCHITECTURE.md`, `QA_DATABASE_DESIGN.md`, `QA_SECURITY_DESIGN.md`, `QA_EXECUTION_DESIGN.md`, `QA_DEPLOYMENT_DESIGN.md`, `QA_ROADMAP.md`, `QUALITY_GATE_POLICY.md`, `QA_KNOWN_LIMITATIONS.md`, `QA_BACKLOG.md`.
- Authored ADRs:
  - `ADR-001-Modular-Monolith-Control-Plane.md`
  - `ADR-002-Environment-Guard-Fail-Closed.md`
  - `ADR-003-Storage-And-Sql-SP-Strategy.md`
  - `ADR-004-Runner-Adapter-Allowlist-Security.md`
- Designed isolated SQL Data Plane (`Shop_QaDb`):
  - `QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql` (8 schemas, immutable audit trigger)
  - `QA/sql/procedures/02_Shop_QaDb_StoredProcedures.sql` (100% Stored Procedures, `UPDLOCK, READPAST` job leasing)
- Added isolated sidecar deployment manifests (`QA/deployment/docker-compose.qa.yml`, `QA/deployment/Dockerfile.qa-dotnet`).

### Added — Phase 2 (Working End-to-End MVP Platform)
- Built independent `.NET 8` QA solution `QA/src/ERP.QA.sln` (8 projects, Release build 0 warnings / 0 errors):
  - `ERP.QA.Domain` — Entities, Fail-Closed `EnvironmentGuard`, `QaAuthEvaluator` (7 internal QA roles + hard `CUSTOMER` block), `SecretRedactor`, `QualityGateEvaluator`, `FinancialOracleEngine`, `TestRunStateMachine`, `QaMetricsCalculator`.
  - `ERP.QA.Contracts` — Strict `IRunnerAdapter` & execution request/response contracts.
  - `ERP.QA.RunnerAdapters` — Allowlisted adapters (`xunit-dotnet` with real `.trx` XML parser, `http-api-probe`, `financial-oracle`, `sql-readonly-assertion` with allowlisted read-only templates only).
  - `ERP.QA.Application` — `SystemDiscoveryService` (real workspace scanner) & `TestExecutionOrchestrator` (retry/cancel/auto-defect proposal/evidence hashing).
  - `ERP.QA.Infrastructure` — Thread-safe `JsonFileQaRepository`, SP-only `SqlQaStoredProcedureClient` (`CommandType.StoredProcedure`), and SHA-256 tamper-detecting `LocalEvidenceStore`.
  - `ERP.QA.Api` — Control Plane REST API (`:5200`) with OWASP headers, RBAC enforcement, embedded background job worker, and zero hardcoded KPIs.
  - `ERP.QA.Worker` — Independent horizontal execution worker host.
  - `ERP.QA.PlatformTests` — 9 automated self-tests verifying security, guardrails, real xUnit TRX execution, discovery, redaction, and release gates (9/9 PASS).
- Built independent React 19 + Vite QA Dashboard (`QA/web/`) covering Overview, System Catalog, Test Management, Test Execution, Defect Management, Release Gates, Environments, Audit & Evidence, and honest Phase 3–6 Roadmap status.
- Added live vertical-slice verification script `QA/scripts/verify-qa-mvp-live.mjs` (11/11 PASS against live `ERP.QA.Api :5200`).
- Added operational documentation (`INSTALLATION_GUIDE.md`, `USER_GUIDE.md`, `ADMIN_GUIDE.md`, `TEST_AUTHORING_GUIDE.md`, `RUNNER_DEVELOPMENT_GUIDE.md`, `TROUBLESHOOTING_GUIDE.md`, `CI_CD_INTEGRATION_GUIDE.md`).

### Known Unbuilt / Blocked (Honest Tracking)
- Phase 3 Playwright Chromium visual E2E runner (`BLOCKED` on host: Playwright Chromium not installed).
- Phase 4 live multi-tenant write-isolation & SQL RLS runner (requires isolated QA SQL Server + ERP microservices running).
- Phase 5 k6 Load & Docker Chaos runner (`BLOCKED` on host: `k6` not installed, Docker Desktop daemon stopped).
- Phase 6 AI QA Assistant (planned).
