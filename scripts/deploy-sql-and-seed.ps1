<#
.SYNOPSIS
    Deploy all SQL DDL, Indexes, Seeds, Upgrades and Stored Procedures from deploy.manifest.json.
    Pure ASCII script: immune to UTF-8 BOM issues in Windows PowerShell 5.1 and PowerShell 7.
.EXAMPLE
    .\scripts\deploy-sql-and-seed.ps1
    .\scripts\deploy-sql-and-seed.ps1 -OnlyChanged
    .\scripts\deploy-sql-and-seed.ps1 -Server "localhost" -Credential (Get-Credential)
#>
param(
    [string]$Server = "",
    [string]$User = $env:ERP_SQL_USER,
    [PSCredential]$Credential,
    [switch]$Integrated,
    [switch]$OnlyChanged,
    [switch]$Force,
    [string]$SingleFile = ""
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$manifestPath = Join-Path $root "deploy.manifest.json"

if (-not (Test-Path $manifestPath)) {
    throw "Missing deploy.manifest.json at $manifestPath"
}

$manifestJson = [System.IO.File]::ReadAllText($manifestPath, [System.Text.Encoding]::UTF8)
$manifest = $manifestJson | ConvertFrom-Json

if ([string]::IsNullOrWhiteSpace($Server)) {
    $Server = if ($env:ERP_SQL_SERVER) { $env:ERP_SQL_SERVER } elseif ($manifest.sqlServer) { $manifest.sqlServer } else { "localhost" }
}

$sqlUser = $User
$sqlSecret = $null

if ($null -ne $Credential) {
    $sqlUser = $Credential.UserName
    $sqlSecret = $Credential.GetNetworkCredential().Password
} elseif (-not $Integrated -and -not [string]::IsNullOrWhiteSpace($sqlUser)) {
    if (-not [string]::IsNullOrWhiteSpace($env:ERP_SQL_PASSWORD)) {
        $sqlSecret = $env:ERP_SQL_PASSWORD
    } else {
        $sec = Read-Host -Prompt "Enter SQL password for user '$sqlUser' on server '$Server'" -AsSecureString
        $bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec)
        try {
            $sqlSecret = [Runtime.InteropServices.Marshal]::PtrToStringAuto($bstr)
        } finally {
            [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
        }
    }
}

$useIntegrated = $Integrated -or [string]::IsNullOrWhiteSpace($sqlUser)

$statePath = Join-Path $root $(if ($manifest.stateFile) { $manifest.stateFile } else { ".deploy-state.json" })
$state = @{ sqlHashes = @{}; webLockHash = ""; lastSqlDeployUtc = "" }
if (Test-Path $statePath) {
    try {
        $loaded = [System.IO.File]::ReadAllText($statePath, [System.Text.Encoding]::UTF8) | ConvertFrom-Json
        if ($loaded.sqlHashes) {
            $loaded.sqlHashes.PSObject.Properties | ForEach-Object { $state.sqlHashes[$_.Name] = $_.Value }
        }
        if ($loaded.webLockHash) { $state.webLockHash = $loaded.webLockHash }
        if ($loaded.lastSqlDeployUtc) { $state.lastSqlDeployUtc = $loaded.lastSqlDeployUtc }
    } catch {
        Write-Warning "Could not parse existing $statePath; resetting deploy state."
    }
}

function Save-DeployState {
    $state.lastSqlDeployUtc = (Get-Date).ToUniversalTime().ToString("o")
    $json = $state | ConvertTo-Json -Depth 5
    [System.IO.File]::WriteAllText($statePath, $json, [System.Text.UTF8Encoding]::new($false))
}

function Get-FileSha256 {
    param([string]$Path)
    return (Get-FileHash -Path $Path -Algorithm SHA256).Hash
}

function Invoke-SqlCmdFile {
    param(
        [string]$FilePath,
        [string]$Database = ""
    )
    $argsList = @("-S", $Server, "-I", "-b", "-f", "65001")
    if (-not [string]::IsNullOrWhiteSpace($Database)) {
        $argsList += @("-d", $Database)
    }
    if ($useIntegrated) {
        $argsList += "-E"
    } else {
        $argsList += @("-U", $sqlUser, "-P", $sqlSecret)
    }
    $argsList += @("-i", $FilePath)
    & sqlcmd @argsList
    if ($LASTEXITCODE -ne 0) {
        throw "SQL execution failed: $FilePath"
    }
}

function Invoke-SqlCmdQuery {
    param([string]$Query)
    $argsList = @("-S", $Server, "-I", "-b", "-f", "65001", "-Q", $Query)
    if ($useIntegrated) {
        $argsList += "-E"
    } else {
        $argsList += @("-U", $sqlUser, "-P", $sqlSecret)
    }
    & sqlcmd @argsList
    if ($LASTEXITCODE -ne 0) {
        throw "SQL query failed: $Query"
    }
}

function Record-SchemaMigrationHistory {
    param([string]$ScriptRelPath, [string]$Sha256Hash)
    $safePath = $ScriptRelPath.Replace("'", "''")
    $safeHash = $Sha256Hash.Replace("'", "''")
    $recQuery = "IF DB_ID(N'Shop_PlatformDb') IS NOT NULL AND OBJECT_ID(N'Shop_PlatformDb.dbo.SchemaMigrationHistory', N'U') IS NOT NULL INSERT INTO Shop_PlatformDb.dbo.SchemaMigrationHistory (ScriptPath, Sha256Hash, VersionTag) VALUES (N'$safePath', '$safeHash', 'V19.0');"
    try {
        Invoke-SqlCmdQuery -Query $recQuery | Out-Null
    } catch {
        Write-Warning "Could not record SchemaMigrationHistory for $ScriptRelPath"
    }
}

$executedCount = 0
$skippedCount = 0

if (-not [string]::IsNullOrWhiteSpace($SingleFile)) {
    $normRel = $SingleFile.Replace("\", "/")
    $full = Join-Path $root ($normRel.Replace("/", "\"))
    if (-not (Test-Path $full)) {
        throw "SQL file not found: $SingleFile"
    }
    $dbTarget = ""
    foreach ($b in $manifest.sqlBootstrap) {
        if ($b.script.Replace("\", "/") -ieq $normRel) {
            $dbTarget = $b.database
        }
    }
    Write-Host "[SQL] Applying changed file: $normRel" -ForegroundColor Cyan
    Invoke-SqlCmdFile -FilePath $full -Database $dbTarget
    $state.sqlHashes[$normRel] = Get-FileSha256 -Path $full
    Save-DeployState
    Write-Host "[OK] Applied single SQL file successfully." -ForegroundColor Green
    exit 0
}

foreach ($boot in $manifest.sqlBootstrap) {
    $rel = $boot.script.Replace("\", "/")
    $full = Join-Path $root ($rel.Replace("/", "\"))
    if (-not (Test-Path $full)) {
        Write-Warning "[SQL] Missing bootstrap file: $rel"
        continue
    }

    $hash = Get-FileSha256 -Path $full
    $unchanged = $OnlyChanged -and (-not $Force) -and ($state.sqlHashes.ContainsKey($rel)) -and ($state.sqlHashes[$rel] -eq $hash)

    if ($unchanged) {
        $skippedCount++
        continue
    }

    if ($boot.createIfMissing -and -not [string]::IsNullOrWhiteSpace($boot.database)) {
        Write-Host "[SQL] Ensuring database $($boot.database) exists..." -ForegroundColor Cyan
        Invoke-SqlCmdQuery -Query "IF DB_ID('$($boot.database)') IS NULL CREATE DATABASE [$($boot.database)];"
    }

    Write-Host "[SQL] Running bootstrap: $rel" -ForegroundColor Cyan
    Invoke-SqlCmdFile -FilePath $full -Database $boot.database
    $state.sqlHashes[$rel] = $hash
    $executedCount++
}

$cascadeFromChange = $false
foreach ($rawRel in $manifest.sqlScripts) {
    $rel = $rawRel.Replace("\", "/")
    $full = Join-Path $root ($rel.Replace("/", "\"))
    if (-not (Test-Path $full)) {
        Write-Warning "[SQL] Skipped (not found): $rel"
        continue
    }

    $hash = Get-FileSha256 -Path $full
    $unchanged = $OnlyChanged -and (-not $Force) -and (-not $cascadeFromChange) -and ($state.sqlHashes.ContainsKey($rel)) -and ($state.sqlHashes[$rel] -eq $hash)

    if ($unchanged) {
        $skippedCount++
        continue
    }

    # DEF-LIVE-001: Once an earlier script changes, cascade subsequent rerunnable scripts so newer SP upgrades are never downgraded
    if (-not $Force -and $OnlyChanged) {
        $cascadeFromChange = $true
    }

    Write-Host "[SQL] Running: $rel" -ForegroundColor Cyan
    Invoke-SqlCmdFile -FilePath $full
    $state.sqlHashes[$rel] = $hash
    Record-SchemaMigrationHistory -ScriptRelPath $rel -Sha256Hash $hash
    $executedCount++
}

Save-DeployState
Write-Host "[OK] SQL deploy completed. Executed=$executedCount, Skipped(unchanged)=$skippedCount." -ForegroundColor Green
