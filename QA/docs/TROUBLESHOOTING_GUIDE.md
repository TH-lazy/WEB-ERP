# TROUBLESHOOTING GUIDE — ERP ELITE Enterprise QA Platform

## 1. Common Issues & Resolutions

### Issue: `ERR_QA_CUSTOMER_FORBIDDEN` (HTTP 403)
- **Cause**: Header `X-QA-Account-Type: CUSTOMER` or `X-QA-Role: CUSTOMER` was sent.
- **Resolution**: This is intentional security enforcement. Switch to an authorized internal QA staff identity (`QA_ARCHITECT`, `QA_LEAD`, `AUTOMATION_ENGINEER`, etc.).

### Issue: `ERR_QA_FORBIDDEN` (HTTP 403) on Release Gate or Environment Change
- **Cause**: Role lacks required permission (e.g., `MANUAL_TESTER` calling `POST /api/qa/gates/evaluate`).
- **Resolution**: Use `QA_LEAD`, `RELEASE_MANAGER`, or `QA_ARCHITECT` for gate evaluations; `QA_ARCHITECT` for environment changes.

### Issue: Test Run finishes with `BLOCKED`
- **Cause**: `EnvironmentGuard` blocked the test case because:
  - Target environment is `PRODUCTION` or `IsProductionLike = true` (such as `PROTECTED-SHARED-READONLY`), and the test case is mutating/destructive/load/chaos; OR
  - Target environment `AllowedTestTypes` does not allow the test case's `TestType`.
- **Resolution**: Register and target a verified `ISOLATED_QA` environment (e.g., Docker QA SQL `:1434`). Never bypass `EnvironmentGuard`.

### Issue: `ERR_ADAPTER_NOT_ALLOWLISTED` (HTTP 400)
- **Cause**: Test case specifies an adapter key not registered in `AllowlistedRunnerRegistry`.
- **Resolution**: Use one of the verified allowlisted adapters: `xunit-dotnet`, `http-api-probe`, `financial-oracle`, `sql-readonly-assertion`.

### Issue: `dotnet new sln` creates `.slnx` on .NET 10 SDK
- **Cause**: .NET 10 SDK defaults `dotnet new sln` to `.slnx`.
- **Resolution**: Always pass `--format sln` (`dotnet new sln -n ERP.QA -o QA/src --format sln`) so `.NET 8` Docker builds and IDEs remain 100% compatible.

### Issue: Evidence download fails with tamper error
- **Cause**: Artifact bytes under `QA/artifacts/` were modified after execution, causing SHA-256 mismatch.
- **Resolution**: Re-execute the test run to produce fresh verified evidence and investigate unauthorized filesystem modification.

### Issue: Playwright E2E or k6 Load Runner unavailable
- **Cause**: Host machine currently lacks Playwright Chromium browser binaries, `k6` binary, and running Docker Desktop daemon.
- **Resolution**: Install Playwright (`npx playwright install chromium`), install `k6`, and start Docker Desktop on a dedicated QA runner host.
