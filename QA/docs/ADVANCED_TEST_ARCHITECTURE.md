# ERP ELITE — Advanced Test Case & Validation Engine Architecture (v3.0)

> **Scope**: Enterprise Quality Engineering upgrade atop ERP ELITE QA Control Plane (`QA/src/ERP.QA.sln` & `QA/web`).
> **Core Principle**: `NO ASSERTION — NO VALIDATION | NO EXECUTION — NO RESULT | NO EVIDENCE — NO PASS | NO BUSINESS VERIFICATION — NO QUALITY CLAIM`

## 1. Layered Architecture Overview

```mermaid
flowchart TD
    UI["QA Web Dashboard v3.0 (React 19 + Vite :5273)\nExplorer | Rules & States | 19D Heatmap | Reconcile & Assertions"]
    API["ERP.QA.Api Control Plane (:5200)\nRBAC + Audit + SSE + /api/qa/advanced/*"]
    APP["ERP.QA.Application (v3.0 Engines)\nApiContractTestCaseGenerator | BusinessRuleRegistryService\nStateMachineTestingEngine | DataReconciliationEngine\nIntelligentCoverageAnalyzer | IntelligentDefectAndRegressionService"]
    DOM["ERP.QA.Domain (Pure Deterministic Engines)\nAdvancedAssertionEngine (V01-V16, 33 Operators)\nInputValidationPayloadLibrary (26 Classes + Precision BVA)\nAdvancedTestingTechniquesEngine (Pairwise, Property, Metamorphic, Differential, Bounded Fuzz)\nFinancialOracleEngine + EnvironmentGuard"]
    RUN["Allowlisted Runners (9 Adapters) + Read-Only SQL Client"]
    SUT["ERP ELITE SUT (10 Services + 16 Web Portals + 9 SQL DBs on Protected Read-Only SQL)"]
    STORE["Isolated QA State & Evidence Store (QA/artifacts + Shop_QaDb 03_Advanced_Validation.sql)"]

    UI --> API
    API --> APP
    APP --> DOM
    APP --> RUN
    RUN --> SUT
    API --> STORE
    APP --> STORE
```

## 2. Reusable Foundation (Preserved, Never Rebuilt)
- **Control Plane & Background Worker**: `ERP.QA.Api` + `QaBackgroundExecutionWorker` + SSE live event stream (`/api/qa/stream/events`).
- **Allowlisted Runner Registry (9 Real Runners)**: `xunit-dotnet`, `http-api-probe`, `financial-oracle`, `sql-readonly-assertion`, `playwright-e2e`, `business-scenario`, `security-probe`, `k6-performance`, `ai-tester-agent`.
- **Dynamic Service Discovery**: Unified single source of truth from `deploy.manifest.json`, `ApiGateway/appsettings.json`, `docker-compose.yml`, and `scripts/multi-port-web-server.mjs`.
- **EnvironmentGuard (Fail-Closed)**: Blocks `DESTRUCTIVE`, `LOAD`, `CHAOS`, and mutating write runs against protected shared SQL instance / Production-like environments.

## 3. New v3.0 Engine Modules
| Layer | File | Responsibility |
|---|---|---|
| Domain | `QA/src/ERP.QA.Domain/Entities/AdvancedValidationEntities.cs` | `ValidationCategory` (V01–V16), `AssertionOperator` (33), `BusinessRuleOrigin`, `DefectClassificationType` (8), `ReconciliationReport`, `IntelligentCoverageReport` |
| Domain | `QA/src/ERP.QA.Domain/Services/AdvancedAssertionAndPayloadEngines.cs` | Multi-layer Assertion Engine + `EvaluateEventuallyAsync`, 26-class Payload Library, Precision BVA, 5 Advanced Testing Techniques |
| Application | `QA/src/ERP.QA.Application/AdvancedValidationServices.cs` | Source-driven Test Case Generator, Versioned Business Rule Registry, 11-Entity State Machine Engine, Read-Only Cross-DB SQL Reconciliation Engine, 19-Dimension Coverage Analyzer, Defect Classifier & Regression Generator |
| SQL | `QA/sql/migrations/03_Shop_QaDb_Advanced_Validation.sql` | Isolated `Shop_QaDb` tables (`qat.*`, `qae.*`, `qar.*`) + 100% Stored Procedures |
| API | `QA/src/ERP.QA.Api/Program.cs` | 14 RBAC-protected REST endpoints under `/api/qa/advanced/*` |
| Web UI | `QA/web/src/components/AdvancedValidationViews.jsx` | 4 integrated tabs covering all 7 required advanced views connected 100% to live runtime APIs |

## 4. Safety & Non-Invasiveness Guarantees
1. **Zero ERP Production Code Edits**: `API/`, `WEB/`, `SQL/`, `scripts/` remain completely untouched.
2. **Strict Read-Only SQL Enforcement**: `DataReconciliationEngine` forces `ApplicationIntent=ReadOnly` and rejects any non-`SELECT` SQL statement before execution.
3. **No Write API Mutations against protected shared SQL instance**: Any live test requiring DB mutation (write concurrency, overselling race, SP write execution) is explicitly marked `BLOCKED` until an isolated QA database is seeded on `<ISOLATED_SQL_INSTANCE>`.
