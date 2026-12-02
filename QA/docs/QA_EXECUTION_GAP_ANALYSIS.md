# QA EXECUTION GAP ANALYSIS — Audit of Existing QA Platform Implementation & Runtime

- **Audit Date**: `2026-11-28`
- **Auditor**: Principal QA Automation Architect / SDET
- **Target Inspected**: `QA` (`ERP.QA.sln`, `QA/web`, `QA/sql`, `QA/scripts`, host runtime)

---

## 1. Executive Root-Cause Verdict: Why Nothing Executes Automatically on Startup

After inspecting every source file (`Program.cs`, `QaApplicationServices.cs`, `RunnerAdapters.cs`, `QaInfrastructure.cs`, `ERP.QA.Worker/Program.cs`, `QA/web/src/App.jsx`) and probing host runtime ports/processes, the exact diagnosis is:

**The existing MVP (v1.0.0-mvp) ALREADY has a real execution engine (`TestExecutionOrchestrator` + 4 real runners), NOT fake/mock data — HOWEVER, it behaves passively like a manual QA Management Console on startup because of 7 concrete architectural & runtime gaps:**

1. **No Auto-Startup Preflight / No Worker Registration / No `AutoStartSmokeTest`**:
   - `QaBackgroundExecutionWorker` starts silently and polls `AcquireNextJobAsync()` every 2 seconds against an **empty queue**.
   - It never registers its `WorkerId`, online status, heartbeat, or installed runner capabilities into the repository or Dashboard.
   - No startup health check probes ERP microservices (`:5100..:5111`), SQL Server (`:1433`), Redis (`:6379`), RabbitMQ (`:5672`), Meilisearch (`:7700`), or 16 Web ports (`:4001..:4108`).
   - No `AutoStartSmokeTest` configuration exists to automatically trigger a safe, non-destructive smoke verification on startup.
2. **Zero Real-Time Progress Streaming (No SSE / SignalR / Structured Live Logs)**:
   - `TestExecutionOrchestrator` writes `NormalizedTestResult` only in bulk *after* all cases complete (`AddTestResultsAsync` at line 410).
   - No SSE (`/api/qa/stream/events`) or live execution log stream (`Timestamp, Level, TestRunId, WorkerId, TestCaseId, Step, Message, Result`) exists.
   - When a user triggers a run in UI, the screen shows no live phase, no active worker, no current test case/step, no elapsed timer, and no Idle Diagnostics explaining *why* nothing is running.
3. **No Autonomous QA Orchestrator or Execution Modes**:
   - Missing 6 Execution Modes (`QUICK_SMOKE`, `FULL_SYSTEM_AUDIT`, `AUTONOMOUS_EXPLORATORY`, `MODULE_AUDIT`, `REGRESSION`, `CONTINUOUS_QA`).
   - Missing One-Click "Start Full System Audit" / "Start Smoke Test" workflow that automatically chains Preflight -> Discovery -> Coverage Gap Analysis -> Risk Plan -> Job Dispatch -> Execution -> Failure Analysis -> Defect Proposal -> Quality Gate -> Final Report.
   - Missing Pause Scheduling, Resume, Emergency Stop, and Retry Failed Tests controls.
4. **Missing 4 Critical Real Runners + AI Tester Agent**:
   - **Playwright Runner**: Missing — even though BOTH `C:\Program Files\Google\Chrome\Application\chrome.exe` and `C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe` ARE installed on this host!
   - **Business Scenario Runner**: Missing (no chained multi-step O2C / Financial / SQL cross-service runner).
   - **Security Runner**: Missing (no live OWASP / RBAC / Rate-limit / Chunked-body / SQL RLS runner).
   - **Performance Runner (`k6`)**: Missing adapter (and `k6` CLI is not installed on host, requiring honest `RUNNER_NOT_INSTALLED` reporting).
   - **AI Tester Agent**: Missing (`DISCOVER -> UNDERSTAND -> PLAN -> VALIDATE -> ACT -> OBSERVE -> ASSERT -> RECORD -> REVIEW`).
5. **Cross-Process State & Crash Recovery Gap**:
   - `JsonFileQaRepository` loads `qa-state.json` only once in its constructor; an external `ERP.QA.Worker` process would read stale memory and miss jobs enqueued by `ERP.QA.Api`.
   - Interrupted `RUNNING` / `LEASED` jobs after a worker/API crash are not recovered automatically on startup.
6. **No QA CLI or Turnkey Startup Script**:
   - Missing `qa` CLI (`qa doctor`, `qa discover`, `qa smoke`, `qa run`, `qa status`, `qa cancel`, `qa report`) and unified startup script (`QA/scripts/start-qa-platform.ps1`).
7. **Target ERP Runtime Environment Offline on Host**:
   - Host port audit on `2026-11-28` confirmed:
     - **ONLINE**: SQL Server `ADMIN` (`:1433`), Chrome & Edge browsers installed.
     - **OFFLINE**: ERP microservices (`:5100..:5111`), ERP 16-port SPA (`:4001..:4108`), Redis (`:6379`), RabbitMQ (`:5672`), Meilisearch (`:7700`), Docker Desktop daemon, `k6`.

---

## 2. Component-by-Component Implementation Audit Matrix

| Component | Current Status | Runtime Verified? | Exact Finding / Gap |
| :--- | :---: | :---: | :--- |
| **QA Backend (`ERP.QA.Api`)** | IMPLEMENTED | YES (11/11) | REST CRUD + Sync/Async runs work; missing SSE stream, Worker Registry API, Health/Preflight API, Autonomous Orchestrator modes, Pause/Resume/Emergency Stop/Retry Failed |
| **QA Frontend (`QA/web`)** | IMPLEMENTED (Basic) | YES (`vite build`) | Has 9 views with real data; missing **Live Execution Center**, One-Click Smoke/Full Audit buttons, real-time SSE log console, Worker Status cards, System Health panel, Idle Reason banner |
| **QA Database (`Shop_QaDb` SQL + JSON)** | PARTIAL | JSON: YES / SQL: DDL Ready | `JsonFileQaRepository` does not reload cross-process writes & lacks `Workers`, `LiveLogs`, `SystemHealth`, `CoverageGaps`, `OrchestratorState` persistence |
| **Execution Engine (`TestExecutionOrchestrator`)** | PARTIAL | YES (Sync) | Executes cases sequentially & creates defects/SHA-256 evidence; lacks phase hooks, live log emission, step telemetry, pause/resume/emergency-stop, automatic plan building |
| **Background Workers (`Api` + `Worker`)** | PARTIAL | NOT LIVE-REGISTERED | Loops on queue every 2s, but has NO worker registration, NO heartbeat, NO capability reporting, NO startup recovery of interrupted jobs |
| **Job Queue** | PARTIAL | Unit-tested | `AcquireNextJobAsync` exists in memory/JSON; no queue depth/running count exposed to UI; no lease recovery on restart |
| **Worker Registration** | MISSING | NO | Not implemented anywhere in Domain/API/UI |
| **Runner Adapters (4 existing / 4 missing)** | PARTIAL | 4/8 YES | `xunit-dotnet`, `http-api-probe`, `financial-oracle`, `sql-readonly-assertion` work; missing `playwright-e2e`, `business-scenario`, `security-probe`, `k6-performance` |
| **Test Discovery (`SystemDiscoveryService`)** | PARTIAL | YES | Scans Services, APIs, SPs, Routes; missing Tables, Existing xUnit/Playwright tests, Background Workers, Event Contracts, Permissions, and **Coverage Gap mapping** |
| **Test Scheduler (`CONTINUOUS_QA`)** | MISSING | NO | No cron/interval scheduler with pause/resume/resource caps |
| **Existing Test Cases (Seeded)** | PARTIAL | YES (5 cases) | Only 5 seeded cases + 1 suite (`SUITE-MVP-SMOKE`); missing Playwright, API live, Business Scenario, Security, and Exploratory cases |
| **Test Data Factory** | MISSING | NO | No deterministic `TestRunId`-scoped fixture generator/cleaner for isolated test runs |
| **Environment Configuration** | PARTIAL | YES (2 envs) | `LOCAL-QA-ISOLATED` (`:5100`) & `ADMIN-SHARED-READONLY` seeded; missing explicit Web 16-port URLs and Gateway probe target config |
| **Evidence Storage (`LocalEvidenceStore`)** | IMPLEMENTED | YES (SHA-256) | Works with tamper check; needs Playwright screenshot/trace/console/network artifact types |
| **Real-time Logging & SSE/SignalR** | MISSING | NO | Zero streaming infrastructure |
| **Docker & Startup Scripts** | PARTIAL | Docker Offline | `docker-compose.qa.yml` authored; missing local turnkey startup script & `qa` CLI |
| **Dependency Injection** | IMPLEMENTED | YES | Clean DI in `ERP.QA.Api` & `ERP.QA.Worker`, needs new orchestrator/agent/runner registrations |

---

## 3. Remediation Scope (Executed Immediately in This Phase)
Every gap above that can be solved cleanly inside `QA/` (without modifying ERP production code or mutating `ADMIN` DB) will now be engineered, built, started, and verified live with real artifacts, screenshots, Playwright trace, and SQL evidence.
