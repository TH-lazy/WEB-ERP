<#
.SYNOPSIS
    Launch all ERP ELITE backend microservices and frontend server(s) from deploy.manifest.json.
    Supports -MultiPort to serve all 16 Storefront (:5001..:5008) & Admin (:6001..:6008) ports from WEB/dist.
    Pure ASCII script: safe for Windows PowerShell 5.1 and PowerShell 7.
.EXAMPLE
    .\scripts\start-all-dev.ps1
    .\scripts\start-all-dev.ps1 -MultiPort
    .\scripts\start-all-dev.ps1 -Watch
    .\scripts\start-all-dev.ps1 -NoBuild
#>
param(
    [switch]$Watch,
    [switch]$NoBuild,
    [switch]$MultiPort,
    [ValidateSet("Development", "Staging", "Production")]
    [string]$Environment = "Development",
    [string[]]$OnlyServices = @()
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$manifestPath = Join-Path $root "deploy.manifest.json"
$manifest = [System.IO.File]::ReadAllText($manifestPath, [System.Text.Encoding]::UTF8) | ConvertFrom-Json

$targets = @($manifest.services)
if ($OnlyServices.Count -gt 0) {
    $targets = @($targets | Where-Object { $OnlyServices -contains $_.name })
}

$hasDotnetTargets = (@($targets | Where-Object { $_.kind -eq "dotnet" }).Count -gt 0)
if ($hasDotnetTargets -and (-not $NoBuild) -and (-not $Watch)) {
    $slnPath = Join-Path $root ($manifest.solutionPath.Replace("/", "\"))
    Write-Host "[BUILD] Pre-building unified solution once to avoid parallel DLL locks..." -ForegroundColor Cyan
    & dotnet build $slnPath --nologo -v minimal
    if ($LASTEXITCODE -ne 0) {
        throw "Unified dotnet build failed. Fix build errors before starting services."
    }
    $NoBuild = $true
}

foreach ($svc in $targets) {
    $workDir = Join-Path $root ($svc.dir.Replace("/", "\"))
    if (-not (Test-Path $workDir)) {
        Write-Warning "[START] Directory not found for $($svc.name): $workDir"
        continue
    }

    if ($svc.kind -eq "dotnet") {
        if ($Watch) {
            $runCmd = "dotnet watch run --no-launch-profile --non-interactive --urls http://localhost:$($svc.port)"
        } elseif ($NoBuild) {
            $runCmd = "dotnet run --no-launch-profile --no-build --urls http://localhost:$($svc.port)"
        } else {
            $runCmd = "dotnet run --no-launch-profile --urls http://localhost:$($svc.port)"
        }
        $cmd = "`$env:ASPNETCORE_ENVIRONMENT = '$Environment'; `$env:DOTNET_ENVIRONMENT = '$Environment'; $runCmd"
    } elseif ($svc.kind -eq "vite") {
        if ($MultiPort) {
            $multiScript = Join-Path $root "scripts\multi-port-web-server.mjs"
            $title = "ERP ELITE - Multi-Port Web (Storefront 5001..5009, Admin 6001..6009, SuperAdmin 7000)"
            Write-Host "[START] $title" -ForegroundColor Green
            Start-Process powershell -WorkingDirectory $root -ArgumentList "-ExecutionPolicy", "Bypass", "-NoExit", "-Command", "`$Host.UI.RawUI.WindowTitle = '$title'; if (-not (Test-Path 'WEB\dist\index.html')) { Push-Location WEB; npm.cmd run build; Pop-Location }; node `"$multiScript`""
            continue
        }
        $cmd = "npm.cmd run dev"
    } else {
        Write-Warning "[START] Unknown service kind '$($svc.kind)' for $($svc.name)"
        continue
    }

    $title = "ERP ELITE - $($svc.name) (:$($svc.port))"
    Write-Host "[START] $title [$Environment]" -ForegroundColor Green
    Start-Process powershell -WorkingDirectory $workDir -ArgumentList "-ExecutionPolicy", "Bypass", "-NoExit", "-Command", "`$Host.UI.RawUI.WindowTitle = '$title'; $cmd"
}

$gwPort = $manifest.gatewayPort
Write-Host ""
Write-Host "[OK] Launched $($targets.Count) ERP ELITE service(s)." -ForegroundColor Cyan
if ($MultiPort) {
    Write-Host "     Storefronts : http://localhost:5001 .. http://localhost:5009" -ForegroundColor Cyan
    Write-Host "     Admin Ports : http://localhost:6001 .. http://localhost:6009" -ForegroundColor Magenta
    Write-Host "     SuperAdmin  : http://localhost:7000" -ForegroundColor Magenta
} else {
    Write-Host "     Frontend : http://localhost:5173 (or run with -MultiPort for 16 store ports)" -ForegroundColor Cyan
}
Write-Host "     Gateway  : http://localhost:$gwPort/health" -ForegroundColor Yellow
