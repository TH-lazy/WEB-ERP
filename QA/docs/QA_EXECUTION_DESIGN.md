# QA EXECUTION & ORCHESTRATION DESIGN

## 1. Execution State Machine (`TestRunStateMachine`)
```mermaid
stateDiagram-v2
    [*] --> CREATED
    CREATED --> QUEUED
    CREATED --> CANCELLED
    QUEUED --> PREPARING
    QUEUED --> CANCELLED
    PREPARING --> RUNNING
    PREPARING --> INFRASTRUCTURE_ERROR
    PREPARING --> CANCELLED
    RUNNING --> FINALIZING
    RUNNING --> CANCELLED
    RUNNING --> TIMED_OUT
    RUNNING --> INTERRUPTED
    RUNNING --> INFRASTRUCTURE_ERROR
    FINALIZING --> COMPLETED
    FINALIZING --> INFRASTRUCTURE_ERROR
```
- **Normalized Result Statuses**: `PASS`, `FAIL`, `BLOCKED`, `SKIPPED`, `NOT_RUN`, `NOT_APPLICABLE`, `ERROR`.
- **Failure Categories**: `ASSERTION_FAILURE`, `BUSINESS_RULE_FAILURE`, `DATA_INTEGRITY_FAILURE`, `SECURITY_FAILURE`, `PERFORMANCE_FAILURE`, `CONTRACT_FAILURE`, `UI_FAILURE`, `INFRASTRUCTURE_ERROR`, `TEST_CONFIGURATION_ERROR`, `TEST_DATA_ERROR`, `TIMEOUT`, `UNKNOWN`.

## 2. Worker Leasing, Recovery & Idempotency
- Workers register with capability tags (`xunit`, `api`, `sql`, `financial`, `playwright`, `k6`).
- Jobs are claimed via atomic lease (`LeaseExpiresAtUtc = UtcNow + 60s`), renewed via heartbeat every 15s.
- **Worker Crash Recovery**: If a worker dies mid-run, expired leases (`LeaseExpiresAtUtc < UtcNow`) are safely transitioned to `INTERRUPTED` or re-queued up to `MaxRetries` with a **new `AttemptNo`**, preserving the previous attempt record verbatim.
- **Bounded Retry & Flaky Detection**: Retrying never overwrites prior `FAIL` attempts. If Attempt 1 = `FAIL` and Attempt 2 = `PASS` on identical `CommitHash` + `EnvironmentId`, the run item is flagged `IsFlaky = true`.
- **Cancellation & Timeout**: Every adapter execution receives a linked `CancellationTokenSource` combining explicit user cancel (`/api/qa/runs/{id}/cancel`) and `TimeoutSeconds` budget.
