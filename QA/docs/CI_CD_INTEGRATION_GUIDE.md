# CI/CD INTEGRATION GUIDE — Automated Quality Gates

## 1. Pipeline Integration Pattern
The QA Platform exposes headless REST APIs so GitHub Actions, Azure DevOps, or GitLab CI can execute verification suites and enforce automated Release Quality Gates without manual intervention.

## 2. Recommended Pipeline Stages
1. **Stage 1 — Static & Unit Verification (PR Gate)**:
   - Run `scripts/verify-project.ps1 -Quick`
   - Trigger QA Platform `SUITE-BASELINE-MVP` against `LOCAL-WORKSPACE-UNIT`
2. **Stage 2 — Isolated QA Integration & DB SP Gate (Main Branch)**:
   - Spin up isolated QA Docker stack (`QA/deployment/docker-compose.qa.yml`)
   - Deploy ERP DB schemas/SPs into isolated QA SQL (`:1434`)
   - Trigger API, Financial Oracle, and DB SP suites via `POST /api/qa/runs`
3. **Stage 3 — Release Gate Verdict (Release Tag)**:
   - Call `POST /api/qa/gates/evaluate` with `requiredCriticalCaseCodes`
   - Fail pipeline if `data.verdict != "GO"` (exit non-zero on `NO_GO` or `INSUFFICIENT_EVIDENCE`)

## 3. Sample GitHub Actions / PowerShell Step
```powershell
$headers = @{
  "Content-Type"       = "application/json"
  "X-QA-User"          = "ci-pipeline"
  "X-QA-Role"          = "RELEASE_MANAGER"
  "X-QA-Account-Type"  = "QA_STAFF"
}

$gate = Invoke-RestMethod -Method Post `
  -Uri "http://127.0.0.1:5200/api/qa/gates/evaluate" `
  -Headers $headers `
  -Body (@{
    releaseTag = $env:RELEASE_TAG
    minPassRatePercent = 95
    requiredCriticalCaseCodes = @("ERP-UNIT-EXISTING", "ERP-FIN-GL-001", "ERP-DB-GL-BAL-001")
  } | ConvertTo-Json)

Write-Host "Release Gate Verdict: $($gate.data.verdict)"
if ($gate.data.verdict -ne "GO") {
  Write-Error "Release blocked by QA Quality Gate: $($gate.data.reasons -join '; ')"
  exit 1
}
```

## 4. Artifact Upload
Archive the following evidence files on every CI run:
- `QA/reports/qa_platform_self_tests.trx`
- `QA/reports/qa_audit_dotnet_results.trx`
- `QA/reports/qa_platform_live_mvp_verification.json`
- `QA/artifacts/` (SHA-256 verified run artifacts)
