# ERP ELITE V18.0 - Edition-Aware SQL Server Backup & PITR Verification Script (Pure ASCII)
param(
    [string]$SqlServer = "localhost",
    [string]$BackupRoot = ".\backups\sql",
    [ValidateSet("FULL", "DIFF", "LOG")]
    [string]$BackupType = "FULL",
    [switch]$EnableFullRecoveryModel,
    [switch]$DryRun,
    [switch]$VerifyOnly,
    [string]$SimulatedEdition = ""
)

$ErrorActionPreference = "Stop"
$isDryRun = $DryRun.IsPresent -or $VerifyOnly.IsPresent

$databases = @(
    "Shop_IdentityDb",
    "Shop_SettingsDb",
    "Shop_CatalogDb",
    "Shop_InventoryDb",
    "Shop_OrderDb",
    "Shop_PurchaseDb",
    "Shop_CrmDb",
    "Shop_PlatformDb",
    "Shop_AccountingDb",
    "Shop_PrintDb"
)

$resolvedBackupRoot = [System.IO.Path]::GetFullPath($BackupRoot)
if (-not $isDryRun -and -not (Test-Path $resolvedBackupRoot)) {
    New-Item -ItemType Directory -Path $resolvedBackupRoot -Force | Out-Null
}

function Get-SqlServerEdition {
    param([string]$ServerName, [string]$OverrideEdition, [bool]$DryRunMode)
    if (-not [string]::IsNullOrWhiteSpace($OverrideEdition)) {
        return $OverrideEdition.Trim()
    }
    if ($DryRunMode) {
        return "Standard Edition (DryRun Default)"
    }
    $editionRaw = sqlcmd -S $ServerName -E -b -h -1 -W -Q "SET NOCOUNT ON; SELECT CAST(SERVERPROPERTY('Edition') AS NVARCHAR(128));"
    if ($LASTEXITCODE -ne 0) {
        throw "Unable to detect SQL Server Edition on $ServerName (exit $LASTEXITCODE)"
    }
    return (($editionRaw | Where-Object { -not [string]::IsNullOrWhiteSpace($_) } | Select-Object -First 1) -as [string]).Trim()
}

$edition = Get-SqlServerEdition -ServerName $SqlServer -OverrideEdition $SimulatedEdition -DryRunMode $isDryRun
$isExpress = $edition -match "(?i)Express"
$compressionClause = if ($isExpress) { "" } else { ", COMPRESSION" }

$stamp = Get-Date -Format "yyyyMMdd_HHmmss"
Write-Host "=== ERP ELITE SQL Backup ($BackupType) | Server=$SqlServer | Edition=$edition | Root=$resolvedBackupRoot ==="

if ($isExpress) {
    Write-Warning "SQL Server Express detected: backup COMPRESSION is disabled."
    if ($BackupType -eq "LOG") {
        Write-Warning "SQL Server Express does not guarantee full enterprise PITR log-chain automation; skipping LOG backup cleanly. Use Standard/Enterprise for PITR."
        Write-Host "=== DRY-RUN/EXPRESS COMPLETE (LOG SKIPPED) ==="
        exit 0
    }
}

foreach ($db in $databases) {
    if ($EnableFullRecoveryModel -and -not $isExpress) {
        $recSql = "IF DB_ID(N'$db') IS NOT NULL ALTER DATABASE [$db] SET RECOVERY FULL WITH NO_WAIT;"
        if ($isDryRun) {
            Write-Host "[DRY-RUN][RECOVERY-FULL] $db"
        } else {
            sqlcmd -S $SqlServer -E -b -Q $recSql | Out-Null
        }
    }

    $ext = if ($BackupType -eq "LOG") { "trn" } else { "bak" }
    $file = Join-Path $resolvedBackupRoot ("{0}_{1}_{2}.{3}" -f $db, $BackupType, $stamp, $ext)

    if ($BackupType -eq "FULL") {
        $cmd = "BACKUP DATABASE [$db] TO DISK = N'$file' WITH CHECKSUM$compressionClause, STATS = 25; RESTORE VERIFYONLY FROM DISK = N'$file' WITH CHECKSUM;"
    } elseif ($BackupType -eq "DIFF") {
        $cmd = "BACKUP DATABASE [$db] TO DISK = N'$file' WITH DIFFERENTIAL, CHECKSUM$compressionClause; RESTORE VERIFYONLY FROM DISK = N'$file' WITH CHECKSUM;"
    } else {
        $cmd = "BACKUP LOG [$db] TO DISK = N'$file' WITH CHECKSUM$compressionClause; RESTORE VERIFYONLY FROM DISK = N'$file' WITH CHECKSUM;"
    }

    if ($isDryRun) {
        Write-Host "[DRY-RUN] $db -> $file | SQL: $cmd"
    } else {
        Write-Host "[BACKUP] $db -> $file"
        sqlcmd -S $SqlServer -E -b -Q $cmd
        if ($LASTEXITCODE -ne 0) {
            throw "Backup failed for database $db (exit $LASTEXITCODE)"
        }
    }
}

Write-Host "=== BACKUP PLAN COMPLETED SUCCESSFULLY FOR $($databases.Count) DATABASES (DryRun=$isDryRun) ==="
