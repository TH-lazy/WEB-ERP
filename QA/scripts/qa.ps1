param(
    [Parameter(Position = 0)]
    [ValidateSet("doctor", "discover", "smoke", "run", "status", "cancel", "pause", "resume", "stop", "report", "help")]
    [string]$Command = "help",

    [string]$Module = "",
    [string]$Suite = "",
    [string]$Mode = "FULL_SYSTEM_AUDIT",
    [string]$RunId = "",
    [string]$ApiBase = "http://127.0.0.1:5200",
    [string]$User = "qa-cli",
    [string]$Role = "QA_ARCHITECT",
    [switch]$Sync,
    [switch]$Headed,
    [int]$SlowMo = 0
)

$ErrorActionPreference = "Stop"

$headers = @{
    "Content-Type"      = "application/json"
    "X-QA-User"         = $User
    "X-QA-Role"         = $Role
    "X-QA-Account-Type" = "QA_STAFF"
}

function Invoke-QaApi([string]$Method, [string]$Path, $Body = $null) {
    $uri = "$($ApiBase.TrimEnd('/'))$Path"
    if ($null -ne $Body) {
        $json = $Body | ConvertTo-Json -Depth 10
        return Invoke-RestMethod -Method $Method -Uri $uri -Headers $headers -Body $json
    }
    return Invoke-RestMethod -Method $Method -Uri $uri -Headers $headers
}

switch ($Command) {
    "doctor" {
        Write-Host "=== QA DOCTOR - Platform & Runtime Preflight ===" -ForegroundColor Cyan
        try {
            $h = Invoke-RestMethod -Method Get -Uri "$ApiBase/health" -TimeoutSec 5
            Write-Host "[OK] QA API Online: $($h.service)" -ForegroundColor Green
            Write-Host "     Online Workers: $($h.onlineWorkers) | Browser: $($h.browserDetected) | k6: $($h.k6Installed)"
            Write-Host "     Allowlisted Runners ($($h.adapters.Count)): $($h.adapters -join ', ')"
        } catch {
            Write-Host "[FAIL] QA API unreachable at $ApiBase. Run QA/scripts/start-qa-platform.ps1 first." -ForegroundColor Red
            exit 1
        }
        $sys = Invoke-QaApi "POST" "/api/qa/health/check"
        $d = $sys.data
        Write-Host "`nSystem Health: $($d.onlineCount)/$($d.totalChecked) ONLINE, $($d.offlineCount) OFFLINE/MISSING"
        foreach ($item in $d.items) {
            $color = if ($item.status -eq "ONLINE") { "Green" } else { "Yellow" }
            Write-Host ("  [{0,-13}] {1,-34} {2,-26} ({3}ms) {4}" -f $item.status, $item.componentName, $item.target, $item.latencyMs, $item.detail) -ForegroundColor $color
        }
    }
    "discover" {
        Write-Host "=== QA DISCOVER - Scanning Real ERP ELITE Workspace ===" -ForegroundColor Cyan
        $res = Invoke-QaApi "POST" "/api/qa/discovery/scan"
        $s = $res.data
        Write-Host "Services: $($s.serviceCount) | APIs: $($s.endpointCount) | Stored Procs: $($s.storedProcCount) | Routes: $($s.frontendRouteCount)" -ForegroundColor Green
        $gaps = Invoke-QaApi "GET" "/api/qa/coverage-gaps"
        Write-Host "Tables: $($gaps.data.totalTables) | Existing Tests: $($gaps.data.totalExistingTests) | High-Risk Gaps: $($gaps.data.highRiskGaps.Count)"
    }
    "smoke" {
        Write-Host "=== QA SMOKE - Triggering Safe QUICK_SMOKE Run ===" -ForegroundColor Cyan
        $res = Invoke-QaApi "POST" "/api/qa/autonomous/start" @{
            mode = "QUICK_SMOKE"
            executeSynchronously = [bool]$Sync
            headedBrowser = [bool]$Headed
            slowMoMs = $SlowMo
        }
        $run = $res.data.run
        Write-Host "RunCode: $($run.runCode) | RunId: $($run.testRunId) | State: $($run.state) | Pass=$($run.passedCount) Fail=$($run.failedCount) Blocked=$($run.blockedCount)" -ForegroundColor Green
    }
    "run" {
        $resolvedMode = $Mode.ToUpperInvariant()
        if ($resolvedMode -eq "FULL") { $resolvedMode = "FULL_SYSTEM_AUDIT" }
        elseif ($resolvedMode -eq "EXPLORATORY") { $resolvedMode = "AUTONOMOUS_EXPLORATORY" }
        elseif ($resolvedMode -eq "SMOKE") { $resolvedMode = "QUICK_SMOKE" }
        if ($Module -ne "") { $resolvedMode = "MODULE_AUDIT" }

        Write-Host "=== QA RUN - Mode=$resolvedMode Module='$Module' Suite='$Suite' ===" -ForegroundColor Cyan
        $res = Invoke-QaApi "POST" "/api/qa/autonomous/start" @{
            mode = $resolvedMode
            moduleFilter = if ($Module -ne "") { $Module } else { $null }
            suiteCode = if ($Suite -ne "") { $Suite } else { $null }
            executeSynchronously = [bool]$Sync
            headedBrowser = [bool]$Headed
            slowMoMs = $SlowMo
        }
        $run = $res.data.run
        Write-Host "RunCode: $($run.runCode) | RunId: $($run.testRunId) | State: $($run.state) | Pass=$($run.passedCount) Fail=$($run.failedCount) Blocked=$($run.blockedCount)" -ForegroundColor Green
    }
    "status" {
        $res = Invoke-QaApi "GET" "/api/qa/execution/live"
        $st = $res.data.state
        Write-Host "=== QA LIVE STATUS ===" -ForegroundColor Cyan
        Write-Host "Phase: $($st.currentPhase) | Progress: $($st.progressPercent)% | IdleReason: $($st.idleReason)"
        Write-Host "CurrentRun: $($st.currentRunCode) | Worker: $($st.activeWorkerId) | Runner: $($st.activeRunner)"
        Write-Host "Queued: $($res.data.queuedJobs) | Running: $($res.data.runningJobs) | Pass=$($st.passedTests) Fail=$($st.failedTests) Blocked=$($st.blockedTests)"
        Write-Host "Workers Online: $(($res.data.workers | Where-Object { $_.status -eq 'ONLINE' -or $_.status -eq 'BUSY' }).Count)"
        Write-Host "`nRecent Live Logs:"
        foreach ($l in ($res.data.logs | Select-Object -Last 10)) {
            Write-Host ("  [{0}] [{1}] [{2}] {3}" -f $l.timestampUtc, $l.level, $l.step, $l.message)
        }
    }
    "cancel" {
        if ($RunId -eq "") {
            $live = Invoke-QaApi "GET" "/api/qa/execution/live"
            $RunId = $live.data.state.currentRunId
        }
        if (-not $RunId) { Write-Host "No active RunId found to cancel." -ForegroundColor Yellow; exit 0 }
        $res = Invoke-QaApi "POST" "/api/qa/runs/$RunId/cancel"
        Write-Host "Cancelled RunId=$RunId -> $($res.data.state)" -ForegroundColor Yellow
    }
    "pause" {
        $res = Invoke-QaApi "POST" "/api/qa/control/pause"
        Write-Host "Scheduling PAUSED." -ForegroundColor Yellow
    }
    "resume" {
        $res = Invoke-QaApi "POST" "/api/qa/control/resume"
        Write-Host "Execution RESUMED." -ForegroundColor Green
    }
    "stop" {
        $res = Invoke-QaApi "POST" "/api/qa/control/emergency-stop"
        Write-Host "EMERGENCY STOP activated." -ForegroundColor Red
    }
    "report" {
        $res = Invoke-QaApi "GET" "/api/qa/report/summary"
        $d = $res.data
        Write-Host "=== QA EXECUTION REPORT SUMMARY ===" -ForegroundColor Cyan
        Write-Host "Latest Gate: $(if ($d.latestGate) { $d.latestGate.verdict } else { 'NOT_EVALUATED' })"
        Write-Host "Runs: $($d.totals.runs) | Pass: $($d.totals.passed) | Fail: $($d.totals.failed) | Blocked: $($d.totals.blocked) | PassRate: $($d.totals.passRatePercent)%"
        Write-Host "Open Defects: $($d.totals.defectsOpen) / Total: $($d.totals.defectsTotal)"
        $outPath = "QA/reports/qa_cli_report_latest.json"
        $d | ConvertTo-Json -Depth 10 | Set-Content -Path $outPath -Encoding UTF8
        Write-Host "Saved JSON report to $outPath" -ForegroundColor Green
    }
    default {
        Write-Host "ERP ELITE QA CLI (QA/scripts/qa.ps1)" -ForegroundColor Cyan
        Write-Host "Usage:"
        Write-Host "  .\QA\scripts\qa.ps1 doctor"
        Write-Host "  .\QA\scripts\qa.ps1 discover"
        Write-Host "  .\QA\scripts\qa.ps1 smoke [-Sync] [-Headed] [-SlowMo 250]"
        Write-Host "  .\QA\scripts\qa.ps1 run -Module OrderService [-Sync]"
        Write-Host "  .\QA\scripts\qa.ps1 run -Suite OrderToCash [-Sync]"
        Write-Host "  .\QA\scripts\qa.ps1 run -Mode full [-Sync]"
        Write-Host "  .\QA\scripts\qa.ps1 run -Mode exploratory [-Sync]"
        Write-Host "  .\QA\scripts\qa.ps1 status"
        Write-Host "  .\QA\scripts\qa.ps1 cancel [-RunId <guid>]"
        Write-Host "  .\QA\scripts\qa.ps1 pause | resume | stop"
        Write-Host "  .\QA\scripts\qa.ps1 report"
    }
}
