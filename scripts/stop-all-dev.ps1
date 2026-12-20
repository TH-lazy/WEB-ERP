<#
.SYNOPSIS
    Stop all running ERP ELITE local backend services and frontend dev server cleanly.
    Pure ASCII script: safe for Windows PowerShell 5.1 and PowerShell 7.
#>
param(
    [switch]$Quiet
)

$ErrorActionPreference = "SilentlyContinue"
$root = Split-Path -Parent $PSScriptRoot
$manifestPath = Join-Path $root "deploy.manifest.json"
$manifest = [System.IO.File]::ReadAllText($manifestPath, [System.Text.Encoding]::UTF8) | ConvertFrom-Json

$ports = @($manifest.services | ForEach-Object { [int]$_.port }) + @(5001, 5002, 5003, 5004, 5005, 5006, 5007, 5008, 5009, 6001, 6002, 6003, 6004, 6005, 6006, 6007, 6008, 6009, 7000)
$procNames = @($manifest.services | Where-Object { $_.kind -eq "dotnet" } | ForEach-Object { $_.processName })

$stopped = 0

# 1. Stop matching .NET service executables by exact process name
foreach ($pname in $procNames) {
    Get-Process -Name $pname -ErrorAction SilentlyContinue | ForEach-Object {
        Stop-Process -Id $_.Id -Force -ErrorAction SilentlyContinue
        $stopped++
        if (-not $Quiet) { Write-Host "[STOP] Killed process $pname (PID $($_.Id))" -ForegroundColor Yellow }
    }
}

# 2. Stop any listener on manifest ports belonging to this workspace (dotnet / node / powershell wrappers)
$conns = Get-NetTCPConnection -State Listen -ErrorAction SilentlyContinue | Where-Object { $ports -contains $_.LocalPort }
$pidsToCheck = @($conns | Select-Object -ExpandProperty OwningProcess -Unique)
foreach ($procId in $pidsToCheck) {
    if ($procId -le 4) { continue }
    $p = Get-Process -Id $procId -ErrorAction SilentlyContinue
    if (-not $p) { continue }
    if ($p.ProcessName -in @("dotnet", "node", "powershell", "pwsh") -or ($procNames -contains $p.ProcessName)) {
        Stop-Process -Id $procId -Force -ErrorAction SilentlyContinue
        $stopped++
        if (-not $Quiet) { Write-Host "[STOP] Killed listener $($p.ProcessName) (PID $procId)" -ForegroundColor Yellow }
    }
}

# 3. Close ERP ELITE dev PowerShell windows launched by start-all-dev.ps1
Get-Process -Name "powershell", "pwsh" -ErrorAction SilentlyContinue | Where-Object {
    $_.Id -ne $PID -and $_.MainWindowTitle -like "ERP ELITE - *"
} | ForEach-Object {
    Stop-Process -Id $_.Id -Force -ErrorAction SilentlyContinue
    $stopped++
    if (-not $Quiet) { Write-Host "[STOP] Closed dev window '$($_.MainWindowTitle)' (PID $($_.Id))" -ForegroundColor Yellow }
}

if (-not $Quiet) {
    if ($stopped -eq 0) {
        Write-Host "[STOP] No running ERP ELITE local services found." -ForegroundColor DarkGray
    } else {
        Write-Host "[OK] Stopped $stopped ERP ELITE process(es)." -ForegroundColor Green
    }
}
