# ERP ELITE — Autonomous QA Execution Engine & Quality Platform (`QA/`)

An independent, zero-coupling **Enterprise Quality Engineering & Test Execution Platform** built alongside **ERP ELITE** to orchestrate multi-layer automated verification without mutating production code or protected shared databases.

---

## Architectural Design Principles

- **Zero Runtime Coupling**: Runs as an isolated `.NET 8` Control Plane (`ERP.QA.Api :5200`) + standalone Worker (`ERP.QA.Worker`) + React 19 Live Execution Dashboard (`:5273` with SSE streaming).
- **Fail-Closed `EnvironmentGuard`**: Validates target hostnames, base URLs, database fingerprints, and execution permissions *before* any runner initializes — automatically rejecting mutating, load, or chaos tests against protected shared databases (`HTTP 403 ERR_ENV_GUARD_BLOCKED`).
- **9 Allowlisted Real Runners**: No mock pass generators — executes real `xunit-dotnet`, `http-api-probe`, `financial-oracle`, `sql-readonly-assertion`, `playwright-e2e`, `business-scenario`, `security-probe`, `k6-performance`, and bounded `ai-tester-agent` workflows.
- **Tamper-Evident Evidence & Secret Redaction**: Persists SHA-256 hashed artifacts (`.trx`, `.json`, Playwright screenshots/traces) locally under gitignored `QA/reports/` & `QA/artifacts/` with automatic `SecretRedactor` scrubbing.

---

## Directory Structure

```text
QA/
├── src/         # .NET 8 Control Plane (Api, Worker, Application, Domain, Contracts, Infrastructure, RunnerAdapters)
├── web/         # React 19 + Vite Live Execution Center Dashboard (:5273, real-time SSE logs)
├── automation/  # Playwright E2E runner, ERP.QaAuditTests, Gateway probes, SQL checks & k6 suites
├── scripts/     # Turnkey startup (start-qa-platform.ps1), headless CLI (qa.ps1) & live verifiers
├── sql/         # Dedicated Shop_QaDb schema migrations & 100% Stored Procedures
├── tests/       # QA Platform Self-Test Suite (ERP.QA.PlatformTests)
└── docs/        # QA architecture, ADRs, coverage matrices, runner specs & operational guides
```

---

## Quick Start (PowerShell 5.1+ — Zero Protected DB Impact)

### Option A: Turnkey Startup

```powershell
# Auto-registers worker, checks service health, and runs safe non-destructive smoke checks
powershell -ExecutionPolicy Bypass -File QA/scripts/start-qa-platform.ps1
```

### Option B: Manual Two-Terminal Startup

```powershell
# Terminal 1 — QA Control Plane API + Background Worker (:5200)
dotnet run --project QA/src/ERP.QA.Api/ERP.QA.Api.csproj -c Release --urls http://127.0.0.1:5200

# Terminal 2 — Live Execution Center Dashboard (:5273)
cd QA/web; npm install; npm run dev
```

### Option C: Headless QA CLI

```powershell
.\QA\scripts\qa.ps1 doctor
.\QA\scripts\qa.ps1 discover
.\QA\scripts\qa.ps1 smoke -Sync
.\QA\scripts\qa.ps1 run -Suite OrderToCash -Sync
.\QA\scripts\qa.ps1 status
.\QA\scripts\qa.ps1 report
```

### Run QA Platform Self-Tests

```powershell
dotnet build QA/src/ERP.QA.sln -c Release
dotnet test QA/tests/ERP.QA.PlatformTests/ERP.QA.PlatformTests.csproj -c Release --no-build
```

---

## Key Documentation

| Topic | Document |
| :--- | :--- |
| **Execution Architecture** | [`QA/docs/QA_EXECUTION_ARCHITECTURE.md`](docs/QA_EXECUTION_ARCHITECTURE.md) |
| **Advanced Validation Engine (v3.0)** | [`QA/docs/ADVANCED_TEST_ARCHITECTURE.md`](docs/ADVANCED_TEST_ARCHITECTURE.md) |
| **Runner Capability Matrix** | [`QA/docs/QA_RUNNER_STATUS.md`](docs/QA_RUNNER_STATUS.md) |
| **Autonomous Exploratory Design** | [`QA/docs/QA_AUTONOMOUS_TESTER_DESIGN.md`](docs/QA_AUTONOMOUS_TESTER_DESIGN.md) |
| **Startup & CLI Guide** | [`QA/docs/QA_STARTUP_GUIDE.md`](docs/QA_STARTUP_GUIDE.md) |
| **Security & Environment Governance** | [`QA/docs/QA_SECURITY_DESIGN.md`](docs/QA_SECURITY_DESIGN.md) · [`QA/docs/ADMIN_GUIDE.md`](docs/ADMIN_GUIDE.md) |
| **Architecture Decision Records (ADRs)** | [`ADR-001`](docs/adr/ADR-001-Modular-Monolith-Control-Plane.md) · [`ADR-002`](docs/adr/ADR-002-Environment-Guard-Fail-Closed.md) · [`ADR-003`](docs/adr/ADR-003-Storage-And-Sql-SP-Strategy.md) · [`ADR-004`](docs/adr/ADR-004-Runner-Adapter-Allowlist-Security.md) |
