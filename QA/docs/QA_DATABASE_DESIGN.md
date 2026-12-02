# QA DATABASE DESIGN — `Shop_QaDb` (SQL Server 2022 · 100% Stored Procedures)

> **Conventions**: Adheres strictly to `Rules.md` Section 3 — **Zero Inline T-SQL** in QA C# repositories (`CommandType.StoredProcedure` + `DynamicParameters`), `SET NOCOUNT ON; SET XACT_ABORT ON;`, `THROW 50001..50099`, rerunnable migrations, `RowVersion` optimistic concurrency, and `UPDLOCK, READPAST` job leasing.

---

## 1. Schema Partitioning (`Shop_QaDb`)

| Schema | Bounded Responsibility | Implemented Phase 2 Tables |
| :--- | :--- | :--- |
| `qac` | System Discovery & Catalog | `Projects`, `ServiceCatalog`, `ApiCatalog`, `DatabaseCatalog`, `StoredProcedureCatalog`, `FrontendCatalog`, `DiscoverySnapshots` |
| `qat` | Requirements, Plans, Suites & Cases | `Requirements`, `TestPlans`, `TestSuites`, `TestCases`, `TestCaseVersions`, `TestSuiteCases`, `Environments`, `EnvironmentPolicies`, `TestDataSets` |
| `qae` | Execution, Queue, Workers & Results | `TestRuns`, `TestExecutionAttempts`, `TestResults`, `TestAssertions`, `ExecutionJobs`, `RunnerWorkers`, `ScheduledRuns` |
| `qad` | Defect Management | `Defects`, `DefectHistory`, `DefectLinks` |
| `qaf` | Evidence & Artifacts | `EvidenceFiles` |
| `qag` | Release Baselines & Quality Gates | `QualityGatePolicies`, `QualityGateResults`, `RiskExceptions`, `ReleaseBaselines` |
| `qar` | Analytics & Coverage Snapshots | `CoverageSnapshots`, `PerformanceRuns` |
| `aud` | Immutable Security & Action Audit | `AuditLogs` (with `TR_AUD_AuditLogs_Immutable` `INSTEAD OF UPDATE, DELETE` trigger) |

---

## 2. Key Integrity & Concurrency Rules
1. **Immutable Test Case Versions (`qat.TestCaseVersions`)**: Updating a `TestCase` increments `CurrentVersion` and inserts a new immutable version row; `qae.TestRuns` references the exact snapshot/version executed so historical runs never drift.
2. **Attempt Preservation (`qae.TestExecutionAttempts`)**: Retrying a failed run creates `AttemptNo = 2` while retaining `AttemptNo = 1 (FAIL)` for flaky detection and auditability.
3. **Atomic Job Leasing (`qae.usp_Job_AcquireNext`)**: Uses `WITH (UPDLOCK, READPAST, ROWLOCK)` to claim the highest-priority `QUEUED` job (or reclaim an expired-lease job after worker crash) with zero duplicate execution.
4. **Evidence Integrity (`qaf.EvidenceFiles`)**: Stores `Sha256Hash`, `SizeBytes`, `StorageRef`, `RetentionUntilUtc`, and `IsRedacted`.
5. **Immutable Audit (`aud.AuditLogs`)**: Protected by an `INSTEAD OF UPDATE, DELETE` trigger throwing `50009`.

SQL Scripts:
- Schema & Tables: [01_Shop_QaDb_Schema_Tables.sql](./QA/sql/migrations/01_Shop_QaDb_Schema_Tables.sql)
- Stored Procedures: [02_Shop_QaDb_StoredProcedures.sql](./QA/sql/procedures/02_Shop_QaDb_StoredProcedures.sql)
