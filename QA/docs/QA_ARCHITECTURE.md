# QA PLATFORM ARCHITECTURE — ERP ELITE Enterprise Quality Engineering Platform

> **Architecture Style**: Modular Monolith Control Plane (`ERP.QA.Api`) + Independent Execution Workers (`ERP.QA.Worker`) + Dedicated Data Plane (`Shop_QaDb`) + Standalone React Dashboard (`QA/web`) — **100% decoupled from ERP ELITE production runtime**.

---

## 1. Logical & Physical Architecture Diagram

```mermaid
flowchart TB
    subgraph Users["QA Platform Personas (RBAC: 13 Roles / 26 qa.* Permissions)"]
        QAE["QA Architect / SDET / Manual Tester"]
        SEC["Security / Performance Engineer"]
        REL["Release Manager / Auditor"]
    end

    subgraph Web["QA Dashboard (QA/web — React 19 + Vite :5273)"]
        UI["Overview · Catalog · Test Mgmt · Execution · Defects · Gates · Envs · Audit"]
    end

    subgraph ControlPlane["QA Control Plane (QA/src/ERP.QA.Api — ASP.NET Core 8 :5200)"]
        AUTH["QA RBAC & Audit Middleware\n(Blocks CUSTOMER, Checks qa.* + Env Policy)"]
        DISC["01 System Discovery & Drift Scanner"]
        TM["02-04 Requirements, Cases, Suites"]
        ENV["05 Environment Guard (Fail-Closed)"]
        ORCH["07 Execution Orchestrator & State Machine"]
        DEF["18 Defect Lifecycle & Dedup"]
        GATE["21 Release Quality Gate Engine"]
        EVID["24 Evidence Store (SHA-256 + Redaction)"]
    end

    subgraph ExecutionPlane["Execution Plane (Hosted + Standalone ERP.QA.Worker)"]
        Q["Job Queue (SQL UPDLOCK,READPAST / File-Backed MVP)"]
        REG["08 Allowlisted Runner Adapter Registry"]
        AX["xUnit Dotnet + TRX Parser"]
        AA["HTTP API Semantic Runner"]
        AF["12 Financial Decimal Oracle Runner"]
        AS["10 SQL Read-Only Assertion Runner"]
        AP["13-16 Playwright / k6 Adapters (Phase 3-4)"]
    end

    subgraph DataPlane["QA Data Plane (Isolated)"]
        QADB[("SQL Server: Shop_QaDb\nSchemas: qac, qat, qae, qad, qar, qag, qaf, aud\n100% Stored Procedures")]
        ART[("Evidence Artifacts Store\nQA/artifacts/ (SHA-256)")]
    end

    subgraph SUT["System Under Test — ERP ELITE (Isolated QA/Test Targets ONLY)"]
        ERP["ApiGateway :5100 · 9 Services · 16 Web Ports · Isolated QA DBs"]
    end

    QAE & SEC & REL --> UI
    UI --> AUTH
    AUTH --> DISC & TM & ENV & ORCH & DEF & GATE & EVID
    ORCH --> Q --> REG
    REG --> AX & AA & AF & AS & AP
    ControlPlane & ExecutionPlane --> QADB & ART
    AX & AA & AF & AS & AP -. "Allowlisted & Guarded Execution ONLY" .-> ERP
```

---

## 2. Module Boundaries & Solution Layout (`QA/src/ERP.QA.sln`)

| Project | Layer | Responsibilities | Dependencies |
| :--- | :--- | :--- | :--- |
| `ERP.QA.Domain` | Domain Core | Entities, `TestRunStateMachine`, `EnvironmentGuard`, `QualityGateEvaluator`, `FinancialOracleEngine`, `ScenarioDslValidator`, `QaPermissions`, `QaMetricsCalculator`, `SecretRedactor` | Zero external I/O dependencies |
| `ERP.QA.Contracts` | Contracts | API DTOs, `IRunnerAdapter`, `NormalizedTestResult`, `FailureCategory`, `RunnerExecutionRequest` | `ERP.QA.Domain` |
| `ERP.QA.RunnerAdapters` | Adapters | `AllowlistedRunnerRegistry`, `XunitDotnetRunnerAdapter` (real `dotnet test` + TRX parser), `HttpApiProbeRunnerAdapter`, `FinancialOracleRunnerAdapter`, `SqlReadOnlyAssertionRunnerAdapter` | `ERP.QA.Contracts`, `Microsoft.Data.SqlClient` |
| `ERP.QA.Application` | Application | `IQaRepository`, `SystemDiscoveryService`, `QaPlatformService` (Cases/Suites/Envs/Runs/Defects/Gates/Dashboard), `TestExecutionOrchestrator`, `EvidenceStorageService` | `ERP.QA.Domain`, `ERP.QA.Contracts`, `ERP.QA.RunnerAdapters` |
| `ERP.QA.Infrastructure` | Infrastructure | `SqlQaRepository` (Dapper + 100% SPs against `Shop_QaDb`), `JsonFileQaRepository` (transactional local persistence when `Shop_QaDb` offline), `LocalEvidenceStore` | `ERP.QA.Application`, `Dapper`, `Microsoft.Data.SqlClient` |
| `ERP.QA.Api` | Control Plane | REST Controllers, QA RBAC/Audit Middleware, Hosted Execution Worker, OpenAPI/Swagger, `/health` | All above |
| `ERP.QA.Worker` | Execution Worker | Standalone background worker process polling queued jobs with lease/heartbeat/recovery | `ERP.QA.Application`, `ERP.QA.Infrastructure` |
| `ERP.QA.PlatformTests` | QA Self-Tests | xUnit tests verifying all 18 platform acceptance criteria, security guards, real TRX execution, Financial Oracle, Discovery, Gates | References QA projects |

---

## 3. Architectural Isolation Guarantees
1. **Zero Coupling to ERP Runtime**: `API/ERP_ELITE.sln` has ZERO references to `QA/src/`. Stopping `ERP.QA.Api` and `ERP.QA.Worker` has zero effect on ERP ELITE.
2. **No Tooling in Production**: k6, security scanners, fault injectors, and runner adapters exist exclusively under `QA/`.
3. **Fail-Closed Safety**: Every test run MUST pass `EnvironmentGuard.Validate()` and `AllowlistedRunnerRegistry.Validate()` before any external process, HTTP request, or SQL connection is opened.
