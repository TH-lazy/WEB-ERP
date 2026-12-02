param(
    [int]$ApiPort = 5200,
    [int]$WebPort = 5273,
    [switch]$FullStack,
    [switch]$StartStandaloneWorker,
    [switch]$HeadedBrowser,
    [switch]$DisableAutoSmoke,
    [switch]$CheckOnly
)

$ErrorActionPreference = "Stop"
$WorkspaceRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$ApiUrl = "http://127.0.0.1:$ApiPort"

if ($FullStack) {
    & (Join-Path $PSScriptRoot "start-full-qa-stack.ps1") -Mode FULL_STACK -QaApiPort $ApiPort -QaWebPort $WebPort -StartStandaloneWorker:$StartStandaloneWorker -HeadedBrowser:$HeadedBrowser
    exit $LASTEXITCODE
}

function Test-PortListening([int]$Port) {
    return ($null -ne (Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue))
}

Write-Host "=== ERP ELITE Autonomous QA Platform Startup (QA_ONLY) ===" -ForegroundColor Cyan
Write-Host "Workspace: $WorkspaceRoot"
Write-Host "Tip: Use 'QA/scripts/start-full-qa-stack.ps1 -Mode FULL_STACK' (or add -FullStack) to also start all 10 ERP services + 16 Web portals." -ForegroundColor Yellow

if (-not $CheckOnly) {
    Write-Host "[1/4] Building QA Solution (Release)..." -ForegroundColor Yellow
    dotnet build "$WorkspaceRoot\QA\src\ERP.QA.sln" -c Release --nologo | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "QA solution build failed." }

    if (Test-PortListening $ApiPort) {
        Write-Host "[2/4] ERP.QA.Api already listening on :$ApiPort (skipping duplicate start)." -ForegroundColor DarkGreen
    } else {
        $apiDll = Join-Path $WorkspaceRoot "QA\src\ERP.QA.Api\bin\Release\net8.0\ERP.QA.Api.dll"
        Write-Host "[2/4] Starting ERP.QA.Api on $ApiUrl..." -ForegroundColor Yellow
        $env:QaPlatform__WorkspaceRoot = $WorkspaceRoot
        $env:QaPlatform__AutoStartSmokeTest = if ($DisableAutoSmoke) { "false" } else { "true" }
        Start-Process -FilePath "dotnet" -ArgumentList "`"$apiDll`" --urls $ApiUrl" -WorkingDirectory $WorkspaceRoot -WindowStyle Normal
    }

    if ($StartStandaloneWorker) {
        $workerDll = Join-Path $WorkspaceRoot "QA\src\ERP.QA.Worker\bin\Release\net8.0\ERP.QA.Worker.dll"
        Write-Host "[2b/4] Starting Standalone ERP.QA.Worker..." -ForegroundColor Yellow
        Start-Process -FilePath "dotnet" -ArgumentList "`"$workerDll`"" -WorkingDirectory $WorkspaceRoot -WindowStyle Normal
    }

    if (Test-PortListening $WebPort) {
        Write-Host "[3/4] QA Web Dashboard already listening on :$WebPort (skipping duplicate start)." -ForegroundColor DarkGreen
    } else {
        Write-Host "[3/4] Starting QA Web Dashboard (Vite :$WebPort)..." -ForegroundColor Yellow
        Start-Process -FilePath "npm.cmd" -ArgumentList "--prefix `"$WorkspaceRoot\QA\web`" run dev -- --port $WebPort" -WorkingDirectory $WorkspaceRoot -WindowStyle Normal
    }
}

Write-Host "[4/4] Waiting for QA Control Plane /health..." -ForegroundColor Yellow
$ready = $false
for ($i = 0; $i -lt 30; $i++) {
    try {
        $h = Invoke-RestMethod -Method Get -Uri "$ApiUrl/health" -TimeoutSec 2
        if ($h.status -eq "healthy") {
            $ready = $true
            Write-Host "[OK] QA Platform Healthy! Workers=$($h.onlineWorkers) | Runners=$($h.adapters.Count) | Browser=$($h.browserDetected)" -ForegroundColor Green
            Write-Host "     Dashboard UI: http://localhost:$WebPort" -ForegroundColor Green
            Write-Host "     Control Plane API: $ApiUrl/health" -ForegroundColor Green
            break
        }
    } catch {
        Start-Sleep -Milliseconds 500
    }
}

if (-not $ready) {
    Write-Host "[WARN] QA API did not respond at $ApiUrl/health within 15s." -ForegroundColor Red
    exit 1
}

& "$PSScriptRoot\qa.ps1" doctor -ApiBase $ApiUrl
