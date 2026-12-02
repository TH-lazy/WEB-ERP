<#
.SYNOPSIS
    Automated quality & deployment-safety gate for ERP ELITE.
    Pure ASCII script: safe for Windows PowerShell 5.1 and PowerShell 7.
.EXAMPLE
    .\scripts\verify-project.ps1
    .\scripts\verify-project.ps1 -Quick
#>
param(
    [switch]$Quick
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$failures = @()

function Add-Failure {
    param([string]$Gate, [string]$Message)
    $script:failures += "[$Gate] $Message"
    Write-Host "  [FAIL] [$Gate] $Message" -ForegroundColor Red
}

Write-Host "=== ERP ELITE - Project & Deploy Verification ===" -ForegroundColor Cyan

# Gate 1: PowerShell Scripts Pure-ASCII & Syntax Check
Write-Host "[1/6] Checking scripts/*.ps1 (Pure ASCII + Parser)..." -ForegroundColor Cyan
$psFiles = Get-ChildItem -Path (Join-Path $root "scripts") -Filter "*.ps1"
foreach ($f in $psFiles) {
    $bytes = [System.IO.File]::ReadAllBytes($f.FullName)
    $startIdx = 0
    if ($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF) {
        $startIdx = 3
    }
    $hasNonAscii = $false
    for ($i = $startIdx; $i -lt $bytes.Length; $i++) {
        if ($bytes[$i] -gt 127) {
            $hasNonAscii = $true
            break
        }
    }
    if ($hasNonAscii) {
        Add-Failure "PS1-ASCII" "$($f.Name) contains non-ASCII characters (risk of PowerShell 5.1 BOM parse crash). Move Unicode paths/strings to deploy.manifest.json."
    }

    $tokens = $null
    $errs = $null
    [System.Management.Automation.Language.Parser]::ParseFile($f.FullName, [ref]$tokens, [ref]$errs) | Out-Null
    if ($errs.Count -gt 0) {
        foreach ($e in $errs) {
            Add-Failure "PS1-SYNTAX" "$($f.Name) line $($e.Extent.StartLineNumber): $($e.Message)"
        }
    }
}

# Gate 2: deploy.manifest.json Integrity
Write-Host "[2/6] Checking deploy.manifest.json integrity..." -ForegroundColor Cyan
$manifestPath = Join-Path $root "deploy.manifest.json"
$manifest = $null
if (-not (Test-Path $manifestPath)) {
    Add-Failure "MANIFEST" "Missing deploy.manifest.json at project root."
} else {
    try {
        $manifest = [System.IO.File]::ReadAllText($manifestPath, [System.Text.Encoding]::UTF8) | ConvertFrom-Json
        foreach ($b in $manifest.sqlBootstrap) {
            $p = Join-Path $root $b.script
            if (-not (Test-Path $p)) { Add-Failure "MANIFEST" "Missing SQL bootstrap file: $($b.script)" }
        }
        foreach ($s in $manifest.sqlScripts) {
            $p = Join-Path $root $s
            if (-not (Test-Path $p)) { Add-Failure "MANIFEST" "Missing SQL script: $s" }
        }
        $forbidden = @($manifest.forbiddenPorts)
        $seenPorts = @{}
        foreach ($svc in $manifest.services) {
            $p = Join-Path $root $svc.dir
            if (-not (Test-Path $p)) { Add-Failure "MANIFEST" "Missing service directory for $($svc.name): $($svc.dir)" }
            if ($forbidden -contains [int]$svc.port) { Add-Failure "MANIFEST" "Service $($svc.name) uses forbidden port $($svc.port)." }
            if ($seenPorts.ContainsKey([int]$svc.port)) { Add-Failure "MANIFEST" "Duplicate port $($svc.port) between $($seenPorts[[int]$svc.port]) and $($svc.name)." }
            $seenPorts[[int]$svc.port] = $svc.name
        }
    } catch {
        Add-Failure "MANIFEST" "Invalid JSON in deploy.manifest.json: $($_.Exception.Message)"
    }
}

# Gate 3: Gateway Port Consistency across Config Files
Write-Host "[3/6] Checking Gateway port consistency..." -ForegroundColor Cyan
if ($null -ne $manifest) {
    $gwPort = [int]$manifest.gatewayPort
    $portChecks = @(
        @{ Path = "WEB/.env"; Pattern = "VITE_API_BASE_URL=http://localhost:$gwPort\b" },
        @{ Path = "WEB/src/services/apiClient.js"; Pattern = "http://localhost:$gwPort\b" },
        @{ Path = "API/API_GATEWAY/ApiGateway/appsettings.json"; Pattern = "`"Urls`":\s*`"http://localhost:$gwPort`"" },
        @{ Path = "docker-compose.yml"; Pattern = "`"$gwPort`:8080`"" }
    )
    foreach ($chk in $portChecks) {
        $full = Join-Path $root $chk.Path
        if (-not (Test-Path $full)) {
            Add-Failure "PORT-SYNC" "Missing file: $($chk.Path)"
            continue
        }
        $text = [System.IO.File]::ReadAllText($full, [System.Text.Encoding]::UTF8)
        if ($text -notmatch $chk.Pattern) {
            Add-Failure "PORT-SYNC" "$($chk.Path) does not match gatewayPort $gwPort from deploy.manifest.json."
        }
    }
}

# Gate 4: Zero Inline T-SQL Rule (Rules.md)
Write-Host "[4/6] Checking Zero Inline T-SQL rule across API/**/*.cs..." -ForegroundColor Cyan
$csFiles = Get-ChildItem -Path (Join-Path $root "API") -Recurse -Filter "*.cs" | Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' }
$sqlHits = $csFiles | Select-String -Pattern '(?i)\b(SELECT\s+.+\s+FROM|INSERT\s+INTO|UPDATE\s+[a-z0-9_.\[\]]+\s+SET|DELETE\s+FROM|MERGE\s+INTO)\b'
if ($sqlHits) {
    foreach ($h in $sqlHits) {
        Add-Failure "ZERO-INLINE-SQL" "$($h.Filename):$($h.LineNumber): $($h.Line.Trim())"
    }
}

if (-not $Quick) {
    # Gate 5: Backend Build & Unit Tests
    Write-Host "[5/6] Running dotnet build & dotnet test..." -ForegroundColor Cyan
    $slnPath = Join-Path $root $manifest.solutionPath
    & dotnet build $slnPath --nologo -v minimal
    if ($LASTEXITCODE -ne 0) { Add-Failure "DOTNET-BUILD" "dotnet build failed." }

    $testPath = Join-Path $root $manifest.testProjectPath
    & dotnet test $testPath --no-build --nologo --verbosity minimal
    if ($LASTEXITCODE -ne 0) { Add-Failure "DOTNET-TEST" "dotnet test failed." }

    # Gate 6: Frontend Lint & Build
    Write-Host "[6/6] Running WEB npm run lint & npm run build..." -ForegroundColor Cyan
    Push-Location (Join-Path $root $manifest.frontendDir)
    try {
        & npm run lint
        if ($LASTEXITCODE -ne 0) { Add-Failure "WEB-LINT" "npm run lint failed." }
        & npm run build
        if ($LASTEXITCODE -ne 0) { Add-Failure "WEB-BUILD" "npm run build failed." }
    } finally {
        Pop-Location
    }
} else {
    Write-Host "[5/6] Skipped dotnet build/test (-Quick)" -ForegroundColor DarkGray
    Write-Host "[6/6] Skipped WEB lint/build (-Quick)" -ForegroundColor DarkGray
}

Write-Host ""
if ($failures.Count -gt 0) {
    Write-Host "=== VERIFICATION FAILED ($($failures.Count) issue(s)) ===" -ForegroundColor Red
    exit 1
}

Write-Host "=== ALL VERIFICATION GATES PASSED ===" -ForegroundColor Green
exit 0
