# RUNNER DEVELOPMENT GUIDE — Extending ERP QA Platform Safely

## 1. Architecture Contract (`ERP.QA.Contracts`)
Every test runner adapter implements `IRunnerAdapter`:
```csharp
public interface IRunnerAdapter
{
    string AdapterKey { get; }
    string TestType { get; }
    bool SupportsDestructive { get; }
    Task<RunnerExecutionOutcome> ExecuteAsync(RunnerExecutionContext context, CancellationToken ct);
}
```

## 2. Security Checklist for New Adapters (ADR-004)
Before registering a new adapter in DI (`ERP.QA.Api/Program.cs` and `ERP.QA.Worker/Program.cs`):
1. **No Raw Shell Execution**: Never invoke `cmd.exe /c`, `powershell -Command`, or `/bin/sh -c` with user-controlled strings. Use `ProcessStartInfo.ArgumentList` with fixed executable names.
2. **Input Allowlisting**: Validate paths (must resolve inside `WorkspaceRoot`), reject shell metacharacters, and reject arbitrary SQL strings.
3. **Destructive Flag Accuracy**: Set `SupportsDestructive = true` if the adapter can mutate database rows, send write HTTP requests (`POST`/`PUT`/`DELETE`), or inject faults — this automatically engages `EnvironmentGuard` fail-closed protection.
4. **Secret Redaction**: Pass all stdout/stderr/HTTP transcripts through `SecretRedactor.Redact()` before returning `Artifacts` or `Summary`.
5. **Cancellation & Timeout**: Respect `CancellationToken` and kill child processes (`process.Kill(entireProcessTree: true)`) on timeout or cancellation.
6. **Normalized Output**: Return honest `TestResultStatus` (`PASS`, `FAIL`, `BLOCKED`, `SKIPPED`) and accurate `FailureClassification` (`PRODUCT_BUG`, `TEST_BUG`, `INFRA_ERROR`, `ENVIRONMENT_BLOCKED`).

## 3. Planned Phase 3–5 Adapters
- `playwright-e2e` (Phase 3): Runs allowlisted Playwright specs against `QA/automation/e2e/` and stores screenshots/traces.
- `k6-load` (Phase 5): Executes allowlisted k6 scripts (`QA/automation/perf/k6-erp-enterprise-suite.js`) ONLY on `ISOLATED_QA` environments and parses JSON summary thresholds.
- `chaos-fault` (Phase 5): Docker container restart / Redis / RabbitMQ fault injection strictly gated to isolated Docker compose stacks.
