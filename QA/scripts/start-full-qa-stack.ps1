param(
    [ValidateSet("QA_ONLY", "FULL_STACK", "ATTACH_EXISTING", "SMOKE", "FULL_SYSTEM_AUDIT")]
    [string]$Mode = "FULL_STACK",

    [int]$QaApiPort = 5200,
    [int]$QaWebPort = 5273,
    [string]$AttachGatewayUrl = "http://127.0.0.1:5100",
    [string]$AttachWebUrl = "http://127.0.0.1:5001",
    [switch]$StartStandaloneWorker,
    [switch]$HeadedBrowser,
    [int]$SlowMoMs = 300,
    [switch]$NoBuild,
    [switch]$StopAll
)

$ErrorActionPreference = "Stop"
$WorkspaceRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$QaApiUrl = "http://127.0.0.1:$QaApiPort"
$ManifestPath = Join-Path $WorkspaceRoot "deploy.manifest.json"
$Manifest = [System.IO.File]::ReadAllText($ManifestPath, [System.Text.Encoding]::UTF8) | ConvertFrom-Json

function Test-PortListening([int]$Port) {
    $c = Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue
    return ($null -ne $c)
}

function Wait-HttpReady([string]$Url, [int]$TimeoutSeconds = 25) {
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        try {
            $r = Invoke-WebRequest -Uri $Url -TimeoutSec 2 -UseBasicParsing -ErrorAction Stop
            if ($r.StatusCode -ge 200 -and $r.StatusCode -lt 500) { return $true }
        } catch {
            Start-Sleep -Milliseconds 500
        }
    }
    return $false
}

if ($StopAll) {
    Write-Host "=== Stopping Full QA + ERP Dev Stack ===" -ForegroundColor Yellow
    if (Test-Path (Join-Path $WorkspaceRoot "scripts\stop-all-dev.ps1")) {
        & (Join-Path $WorkspaceRoot "scripts\stop-all-dev.ps1")
    }
    foreach ($p in @($QaApiPort, $QaWebPort)) {
        Get-NetTCPConnection -LocalPort $p -State Listen -ErrorAction SilentlyContinue | ForEach-Object {
            if ($_.OwningProcess -gt 4) {
                Stop-Process -Id $_.OwningProcess -Force -ErrorAction SilentlyContinue
                Write-Host "[STOP] Stopped QA process PID=$($_.OwningProcess) on port $p" -ForegroundColor Yellow
            }
        }
    }
    exit 0
}

Write-Host "=== ERP ELITE FULL QA STACK LAUNCHER (Mode: $Mode) ===" -ForegroundColor Cyan
Write-Host "Workspace : $WorkspaceRoot"
Write-Host "Safety    : SQL Server '$($Manifest.sqlServer)' is READ-ONLY protected (0 DB resets / 0 schema mutations)." -ForegroundColor Yellow

# Step 1 & 2: Check SQL Server connectivity (Read-Only)
Write-Host "`n[1/9] Checking SQL Server ($($Manifest.sqlServer))..." -ForegroundColor Cyan
$sqlListening = Test-PortListening 1433
Write-Host ("      SQL Server :1433 => {0}" -f $(if ($sqlListening) { "ONLINE" } else { "OFFLINE" })) -ForegroundColor $(if ($sqlListening) { "Green" } else { "Red" })

# Step 3: Check optional Docker infra (Redis, RabbitMQ, Meilisearch) - never crashes if Docker Desktop is stopped
Write-Host "[2/9] Checking Infra (Redis :6379, RabbitMQ :5672, Meilisearch :7700)..." -ForegroundColor Cyan
foreach ($infra in @(@{Name="Redis";Port=6379}, @{Name="RabbitMQ";Port=5672}, @{Name="Meilisearch";Port=7700})) {
    $up = Test-PortListening $infra.Port
    Write-Host ("      {0,-12} :{1} => {2}" -f $infra.Name, $infra.Port, $(if ($up) { "ONLINE" } else { "OFFLINE (optional in local dev)" })) -ForegroundColor $(if ($up) { "Green" } else { "Yellow" })
}

# Step 4, 5, 6: Start ERP Microservices & 16-Port Storefront/Admin if Mode requires FULL_STACK / SMOKE / FULL_SYSTEM_AUDIT
if ($Mode -in @("FULL_STACK", "SMOKE", "FULL_SYSTEM_AUDIT")) {
    $dotnetServices = @($Manifest.services | Where-Object { $_.kind -eq "dotnet" })

    if (-not $NoBuild) {
        Write-Host "`n[3/9] Building ERP ELITE Solution (Release) once..." -ForegroundColor Cyan
        $erpSln = Join-Path $WorkspaceRoot ($Manifest.solutionPath.Replace("/", "\"))
        & dotnet build $erpSln -c Release --nologo -v minimal
        if ($LASTEXITCODE -ne 0) { throw "ERP_ELITE.sln build failed." }
    }

    Write-Host "[4/9] Starting ERP Microservices from deploy.manifest.json (skipping already-running ports)..." -ForegroundColor Cyan
    foreach ($svc in $dotnetServices) {
        $port = [int]$svc.port
        if (Test-PortListening $port) {
            Write-Host ("      [SKIP] {0,-20} already listening on :{1}" -f $svc.name, $port) -ForegroundColor DarkGreen
            continue
        }
        $svcDir = Join-Path $WorkspaceRoot ($svc.dir.Replace("/", "\"))
        $dllPath = Join-Path $svcDir ("bin\Release\net8.0\{0}.dll" -f $svc.name)
        if (-not (Test-Path $dllPath)) {
            $dllPath = Join-Path $svcDir ("bin\Debug\net8.0\{0}.dll" -f $svc.name)
        }
        if (Test-Path $dllPath) {
            Start-Process -FilePath "dotnet" -ArgumentList "`"$dllPath`" --urls http://127.0.0.1:$port" -WorkingDirectory $svcDir -WindowStyle Minimized
            Write-Host ("      [START] {0,-19} -> http://127.0.0.1:{1}" -f $svc.name, $port) -ForegroundColor Green
        } else {
            Write-Warning "      [WARN] Compiled DLL not found for $($svc.name) at $dllPath"
        }
    }

    Write-Host "[5/9] Waiting for ERP ApiGateway (http://127.0.0.1:$($Manifest.gatewayPort)/health)..." -ForegroundColor Cyan
    $gwReady = Wait-HttpReady "http://127.0.0.1:$($Manifest.gatewayPort)/health" 25
    Write-Host ("      ApiGateway :$($Manifest.gatewayPort) => {0}" -f $(if ($gwReady) { "READY" } else { "DEGRADED/TIMEOUT" })) -ForegroundColor $(if ($gwReady) { "Green" } else { "Yellow" })

    Write-Host "[6/9] Starting ERP 16-Port Storefront (:5001..:5008) & Admin (:6001..:6008)..." -ForegroundColor Cyan
    if (Test-PortListening 5001) {
        Write-Host "      [SKIP] Multi-port ERP Web already listening on :5001..:6008" -ForegroundColor DarkGreen
    } else {
        $distIndex = Join-Path $WorkspaceRoot "WEB\dist\index.html"
        if (-not (Test-Path $distIndex)) {
            Write-Host "      Building WEB/dist first..." -ForegroundColor Yellow
            & npm.cmd --prefix (Join-Path $WorkspaceRoot "WEB") run build
        }
        $multiScript = Join-Path $WorkspaceRoot "scripts\multi-port-web-server.mjs"
        Start-Process -FilePath "node" -ArgumentList "`"$multiScript`"" -WorkingDirectory $WorkspaceRoot -WindowStyle Minimized
        $webReady = Wait-HttpReady "http://127.0.0.1:5001/" 15
        Write-Host ("      16-Port ERP Web (:5001..:6008) => {0}" -f $(if ($webReady) { "READY" } else { "TIMEOUT" })) -ForegroundColor $(if ($webReady) { "Green" } else { "Yellow" })
    }
} elseif ($Mode -eq "ATTACH_EXISTING") {
    Write-Host "`n[3-6/9] ATTACH_EXISTING mode: using Gateway=$AttachGatewayUrl Web=$AttachWebUrl" -ForegroundColor Cyan
} else {
    Write-Host "`n[3-6/9] QA_ONLY mode: skipping ERP service startup." -ForegroundColor DarkGray
}

# Step 7 & 8: Start QA Control Plane + Workers + QA Dashboard (no duplicates!)
Write-Host "`n[7/9] Building & Starting QA Control Plane (:$QaApiPort) and Dashboard (:$QaWebPort)..." -ForegroundColor Cyan
if (-not $NoBuild) {
    & dotnet build (Join-Path $WorkspaceRoot "QA\src\ERP.QA.sln") -c Release --nologo -v minimal
    if ($LASTEXITCODE -ne 0) { throw "ERP.QA.sln build failed." }
}

if (Test-PortListening $QaApiPort) {
    Write-Host "      [SKIP] ERP.QA.Api already listening on :$QaApiPort" -ForegroundColor DarkGreen
} else {
    $qaApiDll = Join-Path $WorkspaceRoot "QA\src\ERP.QA.Api\bin\Release\net8.0\ERP.QA.Api.dll"
    $env:QaPlatform__WorkspaceRoot = $WorkspaceRoot
    $env:QaPlatform__AutoStartSmokeTest = if ($Mode -in @("SMOKE", "FULL_SYSTEM_AUDIT")) { "false" } else { "true" }
    Start-Process -FilePath "dotnet" -ArgumentList "`"$qaApiDll`" --urls $QaApiUrl" -WorkingDirectory $WorkspaceRoot -WindowStyle Minimized
    Write-Host "      [START] ERP.QA.Api -> $QaApiUrl" -ForegroundColor Green
}

if ($StartStandaloneWorker) {
    $workerDll = Join-Path $WorkspaceRoot "QA\src\ERP.QA.Worker\bin\Release\net8.0\ERP.QA.Worker.dll"
    Start-Process -FilePath "dotnet" -ArgumentList "`"$workerDll`"" -WorkingDirectory $WorkspaceRoot -WindowStyle Minimized
    Write-Host "      [START] Standalone ERP.QA.Worker launched" -ForegroundColor Green
}

if (Test-PortListening $QaWebPort) {
    Write-Host "      [SKIP] QA Dashboard already listening on :$QaWebPort" -ForegroundColor DarkGreen
} else {
    Start-Process -FilePath "npm.cmd" -ArgumentList "--prefix `"$WorkspaceRoot\QA\web`" run dev -- --port $QaWebPort" -WorkingDirectory $WorkspaceRoot -WindowStyle Minimized
    Write-Host "      [START] QA Dashboard -> http://localhost:$QaWebPort" -ForegroundColor Green
}

$qaUp = Wait-HttpReady "$QaApiUrl/health" 25
if (-not $qaUp) { throw "ERP.QA.Api failed to become healthy at $QaApiUrl/health" }

# Step 9: Dynamic Discovery + QA Doctor + Auto-Trigger Execution if requested
Write-Host "`n[8/9] Running QA Doctor & Dynamic System Discovery..." -ForegroundColor Cyan
& (Join-Path $PSScriptRoot "qa.ps1") doctor -ApiBase $QaApiUrl
& (Join-Path $PSScriptRoot "qa.ps1") discover -ApiBase $QaApiUrl

if ($Mode -eq "SMOKE" -or $Mode -eq "FULL_SYSTEM_AUDIT" -or $Mode -eq "FULL_STACK") {
    $runMode = if ($Mode -eq "FULL_SYSTEM_AUDIT") { "FULL_SYSTEM_AUDIT" } else { "QUICK_SMOKE" }
    Write-Host "`n[9/9] Dispatching Real Autonomous Test Run (Mode=$runMode, Headed=$HeadedBrowser, SlowMo=${SlowMoMs}ms)..." -ForegroundColor Cyan
    $headers = @{ "Content-Type" = "application/json"; "X-QA-User" = "stack-launcher"; "X-QA-Role" = "QA_ARCHITECT"; "X-QA-Account-Type" = "QA_STAFF" }
    $body = @{
        mode = $runMode
        executeSynchronously = $false
        headedBrowser = [bool]$HeadedBrowser
        slowMoMs = $SlowMoMs
        gatewayBaseUrlOverride = if ($Mode -eq "ATTACH_EXISTING") { $AttachGatewayUrl } else { "http://127.0.0.1:$($Manifest.gatewayPort)" }
        webBaseUrlOverride = if ($Mode -eq "ATTACH_EXISTING") { $AttachWebUrl } else { "http://127.0.0.1:5001" }
    } | ConvertTo-Json
    $res = Invoke-RestMethod -Method Post -Uri "$QaApiUrl/api/qa/autonomous/start" -Headers $headers -Body $body
    $run = $res.data.run
    Write-Host "`n=== QA STACK ONLINE & EXECUTING ===" -ForegroundColor Green
    Write-Host "  QA Dashboard (Live Execution Center) : http://localhost:$QaWebPort" -ForegroundColor Green
    Write-Host "  QA Control Plane API                 : $QaApiUrl/health" -ForegroundColor Green
    Write-Host "  ERP ApiGateway                       : http://127.0.0.1:$($Manifest.gatewayPort)/health" -ForegroundColor Cyan
    Write-Host "  ERP 8 Storefronts / 8 Admin Portals  : http://localhost:5001..5008 | http://localhost:6001..6008" -ForegroundColor Cyan
    Write-Host "  Active TestRunId                     : $($run.testRunId)" -ForegroundColor Yellow
    Write-Host "  Active RunCode                       : $($run.runCode) ($($run.state))" -ForegroundColor Yellow
    Write-Host "  Watch progress via CLI               : .\QA\scripts\qa.ps1 status" -ForegroundColor White
} else {
    Write-Host "`n=== QA PLATFORM READY ===" -ForegroundColor Green
    Write-Host "  QA Dashboard : http://localhost:$QaWebPort" -ForegroundColor Green
    Write-Host "  QA API       : $QaApiUrl/health" -ForegroundColor Green
}
