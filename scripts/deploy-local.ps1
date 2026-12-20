<#
.SYNOPSIS
    All-in-one self-healing local deployer & optional live auto-sync watcher for ERP ELITE.
    Pure ASCII script: safe for Windows PowerShell 5.1 and PowerShell 7.
.EXAMPLE
    # Standard full smart sync (Stop stale -> Apply changed SQL -> Build -> Start all -> Health check)
    .\scripts\deploy-local.ps1

    # Live Auto-Redeploy mode (dotnet watch for API + Vite HMR for WEB + auto-apply changed SQL files)
    .\scripts\deploy-local.ps1 -Watch

    # Force full SQL re-run + run xUnit tests
    .\scripts\deploy-local.ps1 -ForceSql -Test
#>
param(
    [string]$Server = "",
    [string]$User = $env:ERP_SQL_USER,
    [PSCredential]$Credential,
    [switch]$Integrated,
    [switch]$ForceSql,
    [switch]$SkipSql,
    [switch]$SkipBuild,
    [switch]$Test,
    [switch]$Watch,
    [switch]$MultiPort,
    [ValidateSet("Development", "Staging", "Production")]
    [string]$Environment = "Development",
    [switch]$StopOnly
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$manifestPath = Join-Path $root "deploy.manifest.json"
$manifest = [System.IO.File]::ReadAllText($manifestPath, [System.Text.Encoding]::UTF8) | ConvertFrom-Json

Write-Host "============================================================" -ForegroundColor Cyan
Write-Host "  $($manifest.projectName) - Local Auto-Deployer" -ForegroundColor Cyan
Write-Host "============================================================" -ForegroundColor Cyan

# Step 0: Stop stale ERP processes cleanly (prevents DLL lock errors)
& (Join-Path $PSScriptRoot "stop-all-dev.ps1")
if ($StopOnly) { exit 0 }

# Step 1: Preflight config consistency check (Gateway port & forbidden ports)
$gwPort = [int]$manifest.gatewayPort
$expectedUrl = "http://localhost:$gwPort"
$webEnvPath = Join-Path $root "WEB\.env"
if (Test-Path $webEnvPath) {
    $envText = [System.IO.File]::ReadAllText($webEnvPath, [System.Text.Encoding]::UTF8)
    if ($envText -notmatch [regex]::Escape("VITE_API_BASE_URL=$expectedUrl")) {
        Write-Warning "[SYNC] Updating WEB/.env to VITE_API_BASE_URL=$expectedUrl"
        [System.IO.File]::WriteAllText($webEnvPath, "VITE_API_BASE_URL=$expectedUrl`n", [System.Text.UTF8Encoding]::new($false))
    }
}

# Check for non-ERP port conflicts before starting
$manifestPorts = @($manifest.services | ForEach-Object { [int]$_.port })
$conflicts = Get-NetTCPConnection -State Listen -ErrorAction SilentlyContinue | Where-Object { $manifestPorts -contains $_.LocalPort }
if ($conflicts) {
    foreach ($c in $conflicts) {
        $p = Get-Process -Id $c.OwningProcess -ErrorAction SilentlyContinue
        Write-Warning "[PORT] Port $($c.LocalPort) is still in use by '$($p.ProcessName)' (PID $($c.OwningProcess))."
    }
    throw "Port conflict detected. Free the conflicting port(s) or update deploy.manifest.json."
}

# Step 2: Smart SQL sync (hash-tracked: only re-runs changed SQL unless -ForceSql)
if (-not $SkipSql) {
    $sqlArgs = @{ OnlyChanged = (-not $ForceSql); Force = [bool]$ForceSql }
    if (-not [string]::IsNullOrWhiteSpace($Server)) { $sqlArgs["Server"] = $Server }
    if (-not [string]::IsNullOrWhiteSpace($User)) { $sqlArgs["User"] = $User }
    if ($null -ne $Credential) { $sqlArgs["Credential"] = $Credential }
    if ($Integrated) { $sqlArgs["Integrated"] = $true }
    & (Join-Path $PSScriptRoot "deploy-sql-and-seed.ps1") @sqlArgs
}

# Step 3: Build Backend (.NET 8) & optional Unit Tests
$slnPath = Join-Path $root ($manifest.solutionPath.Replace("/", "\"))
if (-not $SkipBuild) {
    Write-Host "[BUILD] Building $($manifest.solutionPath)..." -ForegroundColor Cyan
    & dotnet build $slnPath --nologo -v minimal
    if ($LASTEXITCODE -ne 0) { throw "dotnet build failed." }
}

if ($Test) {
    $testProj = Join-Path $root ($manifest.testProjectPath.Replace("/", "\"))
    Write-Host "[TEST] Running unit tests..." -ForegroundColor Cyan
    & dotnet test $testProj --no-build --nologo --verbosity minimal
    if ($LASTEXITCODE -ne 0) { throw "dotnet test failed." }
}

# Step 4: Sync Frontend dependencies only if package-lock.json changed or node_modules missing
$webDir = Join-Path $root ($manifest.frontendDir.Replace("/", "\"))
$lockPath = Join-Path $webDir "package-lock.json"
$nodeModulesPath = Join-Path $webDir "node_modules"
$statePath = Join-Path $root $(if ($manifest.stateFile) { $manifest.stateFile } else { ".deploy-state.json" })
$needNpmInstall = -not (Test-Path $nodeModulesPath)
if ((Test-Path $lockPath) -and (Test-Path $statePath)) {
    try {
        $st = [System.IO.File]::ReadAllText($statePath, [System.Text.Encoding]::UTF8) | ConvertFrom-Json
        $lockHash = (Get-FileHash -Path $lockPath -Algorithm SHA256).Hash
        if ($st.webLockHash -ne $lockHash) { $needNpmInstall = $true }
    } catch { $needNpmInstall = $true }
}
if ($needNpmInstall) {
    Write-Host "[WEB] Installing/updating npm dependencies..." -ForegroundColor Cyan
    Push-Location $webDir
    try {
        & npm.cmd install
        if ($LASTEXITCODE -ne 0) { throw "npm install failed." }
    } finally {
        Pop-Location
    }
    if ((Test-Path $lockPath) -and (Test-Path $statePath)) {
        try {
            $stObj = [System.IO.File]::ReadAllText($statePath, [System.Text.Encoding]::UTF8) | ConvertFrom-Json
            $stObj | Add-Member -NotePropertyName "webLockHash" -NotePropertyValue (Get-FileHash -Path $lockPath -Algorithm SHA256).Hash -Force
            [System.IO.File]::WriteAllText($statePath, ($stObj | ConvertTo-Json -Depth 5), [System.Text.UTF8Encoding]::new($false))
        } catch {}
    }
}

if ($MultiPort -and (-not $SkipBuild)) {
    Write-Host "[WEB] Building WEB/dist for 16-port Multi-Store server..." -ForegroundColor Cyan
    Push-Location $webDir
    try {
        & npm.cmd run build
        if ($LASTEXITCODE -ne 0) { throw "WEB npm run build failed." }
    } finally {
        Pop-Location
    }
}

# Step 5: Launch all services
$startArgs = @{ Environment = $Environment }
if ($Watch) {
    $startArgs["Watch"] = $true
} else {
    $startArgs["NoBuild"] = $true
}
if ($MultiPort) {
    $startArgs["MultiPort"] = $true
}
& (Join-Path $PSScriptRoot "start-all-dev.ps1") @startArgs

# Step 6: Wait & Verify Gateway Health + All Backend Listening Ports
$healthUrl = "http://localhost:$gwPort/health"
$backendServices = @($manifest.services | Where-Object { $_.kind -eq "dotnet" })
Write-Host "[VERIFY] Waiting for API Gateway ($healthUrl) and $($backendServices.Count) backend service(s)..." -ForegroundColor Yellow
$gwReady = $false
$allBackendUp = $false
$listeningPorts = @()
for ($i = 0; $i -lt 30; $i++) {
    Start-Sleep -Seconds 1
    if (-not $gwReady) {
        try {
            $res = Invoke-RestMethod -Uri $healthUrl -TimeoutSec 2
            if ($res.status -eq "healthy") {
                $gwReady = $true
            }
        } catch {}
    }
    $listeningPorts = @(Get-NetTCPConnection -State Listen -ErrorAction SilentlyContinue | Select-Object -ExpandProperty LocalPort -Unique)
    $downCount = @($backendServices | Where-Object { $listeningPorts -notcontains [int]$_.port }).Count
    if ($gwReady -and $downCount -eq 0) {
        $allBackendUp = $true
        break
    }
}

Write-Host ""
Write-Host "=== LIVE SERVICE STATUS (Environment: $Environment) ===" -ForegroundColor Cyan
$downServices = @()
foreach ($svc in $manifest.services) {
    if ($MultiPort -and $svc.kind -eq "vite") {
        $up = $listeningPorts -contains 7000
        $statusText = if ($up) { "UP  " } else { "DOWN" }
        $color = if ($up) { "Green" } else { "Red" }
        Write-Host ("  [{0}] {1,-18} http://localhost:5001..5009, 6001..6009, 7000" -f $statusText, $svc.name) -ForegroundColor $color
        if (-not $up) { $downServices += "$($svc.name) (:7000)" }
        continue
    }
    $up = $listeningPorts -contains [int]$svc.port
    $statusText = if ($up) { "UP  " } else { "DOWN" }
    $color = if ($up) { "Green" } else { "Red" }
    Write-Host ("  [{0}] {1,-18} http://localhost:{2}" -f $statusText, $svc.name, $svc.port) -ForegroundColor $color
    if (-not $up) { $downServices += "$($svc.name) (:$($svc.port))" }
}

if ($gwReady -and $allBackendUp) {
    Write-Host ""
    Write-Host "[OK] API Gateway and all $($backendServices.Count) backend microservices are HEALTHY." -ForegroundColor Green
    if ($MultiPort) {
        Write-Host "[OK] Storefronts : http://localhost:5001 .. http://localhost:5009" -ForegroundColor Green
        Write-Host "[OK] Admin ERP   : http://localhost:6001 .. http://localhost:6009" -ForegroundColor Green
        Write-Host "[OK] SuperAdmin  : http://localhost:7000" -ForegroundColor Green
    } else {
        Write-Host "[OK] Open Storefront : http://localhost:5173" -ForegroundColor Green
        Write-Host "[OK] Open Admin ERP  : http://localhost:5173/admin/login" -ForegroundColor Green
    }
} else {
    Write-Warning "One or more services did not become ready within 30s: $($downServices -join ', '). Check their PowerShell windows for startup logs."
}

# Step 7: Optional live SQL & manifest auto-sync watcher (-Watch)
if ($Watch) {
    Write-Host ""
    Write-Host "============================================================" -ForegroundColor Magenta
    Write-Host "  AUTO-SYNC WATCHER ACTIVE (Press Ctrl+C to exit)" -ForegroundColor Magenta
    Write-Host "  - API (*.cs/*.json) : auto-reloaded via dotnet watch" -ForegroundColor Magenta
    Write-Host "  - WEB (*.jsx/*.css) : auto-reloaded via Vite HMR" -ForegroundColor Magenta
    Write-Host "  - SQL (*.sql)       : auto-applied on save every 2s" -ForegroundColor Magenta
    Write-Host "============================================================" -ForegroundColor Magenta

    $sqlHashes = @{}
    function Get-TrackedSqlFiles {
        $m = [System.IO.File]::ReadAllText($manifestPath, [System.Text.Encoding]::UTF8) | ConvertFrom-Json
        $list = @()
        foreach ($b in $m.sqlBootstrap) { $list += $b.script.Replace("\", "/") }
        foreach ($s in $m.sqlScripts) { $list += $s.Replace("\", "/") }
        return $list
    }

    foreach ($rel in (Get-TrackedSqlFiles)) {
        $full = Join-Path $root ($rel.Replace("/", "\"))
        if (Test-Path $full) { $sqlHashes[$rel] = (Get-FileHash -Path $full -Algorithm SHA256).Hash }
    }
    $manifestHash = (Get-FileHash -Path $manifestPath -Algorithm SHA256).Hash

    while ($true) {
        Start-Sleep -Seconds 2
        try {
            $curManifestHash = (Get-FileHash -Path $manifestPath -Algorithm SHA256).Hash
            if ($curManifestHash -ne $manifestHash) {
                $manifestHash = $curManifestHash
                Write-Host "[WATCH] deploy.manifest.json changed! Checking for new SQL scripts..." -ForegroundColor Cyan
                $sqlArgs = @{ OnlyChanged = $true }
                if (-not [string]::IsNullOrWhiteSpace($Server)) { $sqlArgs["Server"] = $Server }
                if (-not [string]::IsNullOrWhiteSpace($User)) { $sqlArgs["User"] = $User }
                if ($null -ne $Credential) { $sqlArgs["Credential"] = $Credential }
                if ($Integrated) { $sqlArgs["Integrated"] = $true }
                & (Join-Path $PSScriptRoot "deploy-sql-and-seed.ps1") @sqlArgs
                foreach ($rel in (Get-TrackedSqlFiles)) {
                    $full = Join-Path $root ($rel.Replace("/", "\"))
                    if (Test-Path $full) { $sqlHashes[$rel] = (Get-FileHash -Path $full -Algorithm SHA256).Hash }
                }
                continue
            }

            foreach ($rel in (Get-TrackedSqlFiles)) {
                $full = Join-Path $root ($rel.Replace("/", "\"))
                if (-not (Test-Path $full)) { continue }
                $h = (Get-FileHash -Path $full -Algorithm SHA256).Hash
                if ($sqlHashes[$rel] -ne $h) {
                    Write-Host "[WATCH] Detected SQL change: $rel -> auto-applying..." -ForegroundColor Yellow
                    $singleArgs = @{ SingleFile = $rel }
                    if (-not [string]::IsNullOrWhiteSpace($Server)) { $singleArgs["Server"] = $Server }
                    if (-not [string]::IsNullOrWhiteSpace($User)) { $singleArgs["User"] = $User }
                    if ($null -ne $Credential) { $singleArgs["Credential"] = $Credential }
                    if ($Integrated) { $singleArgs["Integrated"] = $true }
                    try {
                        & (Join-Path $PSScriptRoot "deploy-sql-and-seed.ps1") @singleArgs
                        $sqlHashes[$rel] = $h
                    } catch {
                        Write-Warning "[WATCH] Failed to apply $rel : $($_.Exception.Message)"
                    }
                }
            }
        } catch {
            Write-Warning "[WATCH] Watcher loop warning: $($_.Exception.Message)"
        }
    }
}
