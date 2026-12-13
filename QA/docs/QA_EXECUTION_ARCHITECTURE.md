# QA EXECUTION ARCHITECTURE — Autonomous QA Execution Engine (v2.0)

## 1. High-Level Runtime Architecture

```mermaid
flowchart LR
    UI["QA Web Dashboard :5273\n(Live Execution Center + SSE)"] -->|REST + SSE| API["ERP.QA.Api :5200\n(Autonomous Orchestrator + Control Plane)"]
    CLI["QA CLI (qa.ps1)\ndoctor|discover|smoke|run|status|cancel|report"] -->|REST| API
    API <-->|File-Locked Cross-Process Sync| STATE[("QA State + Evidence Store\n(JSON / Shop_QaDb SPs + SHA-256)")]
    API --> HUB["LiveExecutionHub\n(Ring Buffer + SSE Channels)"]
    HUB -->|text/event-stream| UI

    subgraph Workers["Autonomous Workers (Embedded + Standalone)"]
        W1["QaBackgroundExecutionWorker\n(Auto-Register + Heartbeat + Lease Recovery)"]
        W2["ContinuousQaSchedulerWorker\n(Interval / Pause / Resume)"]
    end

    W1 --> ORCH["AutonomousQaOrchestrator\n(20-Step Lifecycle & 6 Modes)"]
    W2 --> ORCH

    subgraph Runners["Allowlisted Real Runners (Zero Raw Shell / Zero Mock Results)"]
        R1["xunit-dotnet (dotnet test + TRX)"]
        R2["http-api-probe (Real HTTP + Semantic JSON)"]
        R3["playwright-e2e (Real Chrome/Edge + Trace + Screenshot)"]
        R4["sql-readonly-assertion (Real SQL Server Read-Only)"]
        R5["business-scenario (Chained Multi-Step ERP Flow)"]
        R6["financial-oracle (TT200 GL / Exact COGS / MWAC)"]
        R7["security-probe (OWASP / RBAC / Chunked / RLS)"]
        R8["k6-performance (Real k6 CLI when installed)"]
        R9["ai-tester-agent (9-Step Bounded Exploratory Agent)"]
    end

    ORCH --> Runners
    Runners --> SUT["ERP ELITE Targets\n(Gateway / Services / 16 Web Ports / SQL Read-Only)"]
```

## 2. Startup Lifecycle (Zero Silent Idle)
When `ERP.QA.Api` (or `ERP.QA.Worker`) starts:
1. **Worker Self-Registration**: Publishes `WorkerRegistration` (`WorkerId`, `Status=ONLINE`, `HostName`, `ProcessId`, `Capabilities`, `BrowserPath`, `K6Available`, `LastHeartbeatUtc`).
2. **Interrupted Job Recovery**: Scans `Jobs` and `TestRuns` for stale `LEASED` / `RUNNING` / `PREPARING` items whose worker process crashed or lease expired; marks stale jobs `RECOVERED_QUEUED` (up to `MaxRetries`) or `INTERRUPTED` without losing prior attempt results.
3. **Startup System Health & Blocker Check**: Safely probes SQL Server (protected shared SQL), Redis (`:6379`), RabbitMQ (`:5672`), Meilisearch (`:7700`), ERP ApiGateway (`:5100` / `:5199`), ERP microservices (`:5101..:5111`), and ERP Web Storefront/Admin ports (`:4001..:4108`), persisting real latency and exact offline blockers.
4. **Optional `AutoStartSmokeTest`**: Configurable via `QaPlatform:AutoStartSmokeTest` (default `true` for safe non-destructive `QUICK_SMOKE` targeting verified local/read-only environments only — NEVER runs destructive/load/chaos/active security scans on Production).
5. **Idle Reason Diagnostics**: Computes exact honest Idle Reason (`ACTIVE_RUNNING`, `PAUSED_BY_OPERATOR`, `EMERGENCY_STOPPED`, `QUEUE_EMPTY`, `NO_ACTIVE_WORKERS`, `ENVIRONMENT_UNAVAILABLE`, `RUNNER_NOT_INSTALLED`, etc.) and streams it to the Dashboard.

## 3. Six Execution Modes
| Mode | Purpose | Allowed Operations |
| :--- | :--- | :--- |
| `QUICK_SMOKE` | Fast health, DB connectivity, xUnit baseline, safe API/Gateway probe, Web port check | Strictly non-destructive |
| `FULL_SYSTEM_AUDIT` | Complete approved suite across Discovery, Unit, API, SQL, Financial, Security, Business Scenario, and Playwright UI | Guarded per-case by `EnvironmentGuard` |
| `AUTONOMOUS_EXPLORATORY` | Invokes `AiTesterAgent` (`DISCOVER -> ... -> REVIEW`) with strict step/time/request budgets | Read-only / safe UI navigation + allowlisted tools only |
| `MODULE_AUDIT` | Filters discovery & test cases to a selected microservice or business module (e.g., `OrderService`, `ACCOUNTING`, `WEB_SPA`) | Guarded by `EnvironmentGuard` |
| `REGRESSION` | Targets high-risk critical flows (`P0` / `CRITICAL`), recently failed cases, and verified defect checks | Guarded by `EnvironmentGuard` |
| `CONTINUOUS_QA` | Scheduled periodic non-destructive execution with Pause/Resume/Cancel/Resource caps | Safe suites only |

## 4. Real-Time Observability (SSE + Structured Logs)
- Endpoint: `GET /api/qa/stream/events` (`Content-Type: text/event-stream`).
- Live snapshot endpoint: `GET /api/qa/execution/live` (returns `OrchestratorControlState`, `IdleReason`, `ActiveRun`, `CurrentPhase`, `CurrentRunner`, `CurrentMicroservice`, `CurrentTestCase`, `CurrentStep`, `ProgressPercent`, `ElapsedMs`, `QueuedJobs`, `RunningJobs`, `Workers`, `SystemHealth`, `RecentLogs`).
- Every execution step emits a real `LiveExecutionLogEntry`:
  `{ timestampUtc, level, testRunId, workerId, testCaseId, step, message, result }`.
- Progress NEVER shows 100% until `run.State` transitions to a terminal state (`COMPLETED` / `CANCELLED` / `INFRASTRUCTURE_ERROR`).
