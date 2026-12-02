# ERP ELITE — Autonomous QA Execution Engine & Enterprise QA Platform (v2.0)

An independent, autonomous Quality Engineering & Test Execution Platform running alongside **ERP ELITE V6.2** with zero runtime coupling to ERP production services and zero mutations on shared Production databases.

## Structure
- `QA/src/` — `.NET 8` Autonomous Control Plane (`ERP.QA.Api` `:5200`), Background & Standalone Workers (`ERP.QA.Worker`), 9 Allowlisted Real Runner Adapters (`ERP.QA.RunnerAdapters`), Autonomous Orchestrator (`ERP.QA.Application`), Domain/Contracts/Infrastructure (`ERP.QA.sln`)
- `QA/web/` — React 19 + Vite **Live Execution Center** & QA Dashboard (`:5273` -> `ERP.QA.Api :5200`, SSE streaming)
- `QA/automation/` — Real Playwright Chrome/Edge Runner (`playwright-runner/`), Independent ERP Audit Suite (`ERP.QaAuditTests`), Gateway live probe, 16-port audit, SQL suites, k6 enterprise suite
- `QA/scripts/` — Turnkey Startup (`start-qa-platform.ps1`), QA CLI (`qa.ps1`), Live End-to-End Verifiers (`verify-autonomous-engine-live.mjs`, `verify-qa-mvp-live.mjs`)
- `QA/sql/` — Dedicated `Shop_QaDb` schema migrations (`01_Shop_QaDb_Schema_Tables.sql`) & 100% Stored Procedures (`02_Shop_QaDb_StoredProcedures.sql`)
- `QA/tests/` — QA Platform Self-Test Suite (`ERP.QA.PlatformTests`, 9/9 PASS)
- `QA/docs/` — Gap Analysis, Execution Architecture, Runner Status, Autonomous AI Tester Design, Startup Guide, Persistent Tracker, Verification Report, ADRs, and Operational Guides
- `QA/reports/` & `QA/artifacts/` — Machine-readable `.trx`, `.json`, `.png` screenshots, `.zip` Playwright traces, SQL evidence, SHA-256 artifacts

## Quick Start (PowerShell 5.1+ — Zero Production DB Impact)
```powershell
# Option A: Turnkey one-command startup (auto-registers worker, checks ERP health, runs safe AutoStartSmokeTest)
powershell -ExecutionPolicy Bypass -File QA/scripts/start-qa-platform.ps1

# Option B: Manual two-terminal startup
# Terminal 1 — QA Control Plane API + Autonomous Worker (:5200)
dotnet run --project QA/src/ERP.QA.Api/ERP.QA.Api.csproj -c Release --urls http://127.0.0.1:5200

# Terminal 2 — QA Live Execution Center Dashboard (:5273)
cd QA/web; npm run dev

# Option C: Headless QA CLI (no browser required)
.\QA\scripts\qa.ps1 doctor
.\QA\scripts\qa.ps1 discover
.\QA\scripts\qa.ps1 smoke -Sync
.\QA\scripts\qa.ps1 run -Suite OrderToCash -Sync
.\QA\scripts\qa.ps1 run -Mode exploratory -Sync
.\QA\scripts\qa.ps1 status
.\QA\scripts\qa.ps1 report
```

## Key Documentation
- Execution Gap Audit: `QA/docs/QA_EXECUTION_GAP_ANALYSIS.md`
- Autonomous Architecture: `QA/docs/QA_EXECUTION_ARCHITECTURE.md`
- Runner Matrix: `QA/docs/QA_RUNNER_STATUS.md`
- AI Senior Tester Design: `QA/docs/QA_AUTONOMOUS_TESTER_DESIGN.md`
- Startup & CLI Guide: `QA/docs/QA_STARTUP_GUIDE.md`
- Verification Report: `QA/docs/QA_VERIFICATION_REPORT.md`
- Persistent Tracker: `QA/docs/QA_IMPLEMENTATION_TRACKER.md`
