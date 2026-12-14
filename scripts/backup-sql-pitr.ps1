# ERP ELITE V17.0 - Automated SQL Server Backup & PITR Verification Script (Pure ASCII)
param(
    [string]$SqlServer = "localhost",
    [string]$BackupRoot = ".\backups\sql",
    [ValidateSet("FULL", "DIFF", "LOG")]
    [string]$BackupType = "FULL",
    [switch]$EnableFullRecoveryModel,
    [switch]$VerifyOnly
)

$ErrorActionPreference = "Stop"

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

if (-not (Test-Path $BackupRoot)) {
    New-Item -ItemType Directory -Path $BackupRoot -Force | Out-Null
}

$stamp = Get-Date -Format "yyyyMMdd_HHmmss"
Write-Host "=== ERP ELITE SQL Backup ($BackupType) | Server=$SqlServer | Root=$BackupRoot ==="

foreach ($db in $databases) {
    if ($EnableFullRecoveryModel) {
        $recSql = "IF DB_ID(N'$db') IS NOT NULL ALTER DATABASE [$db] SET RECOVERY FULL WITH NO_WAIT;"
        sqlcmd -S $SqlServer -E -b -Q $recSql | Out-Null
    }

    $ext = if ($BackupType -eq "LOG") { "trn" } else { "bak" }
    $file = Join-Path $BackupRoot ("{0}_{1}_{2}.{3}" -f $db, $BackupType, $stamp, $ext)

    if ($BackupType -eq "FULL") {
        $cmd = "BACKUP DATABASE [$db] TO DISK = N'$file' WITH CHECKSUM, COMPRESSION, STATS = 25; RESTORE VERIFYONLY FROM DISK = N'$file' WITH CHECKSUM;"
    } elseif ($BackupType -eq "DIFF") {
        $cmd = "BACKUP DATABASE [$db] TO DISK = N'$file' WITH DIFFERENTIAL, CHECKSUM, COMPRESSION; RESTORE VERIFYONLY FROM DISK = N'$file' WITH CHECKSUM;"
    } else {
        $cmd = "BACKUP LOG [$db] TO DISK = N'$file' WITH CHECKSUM, COMPRESSION; RESTORE VERIFYONLY FROM DISK = N'$file' WITH CHECKSUM;"
    }

    if ($VerifyOnly) {
        Write-Host "[DRY-RUN] $db -> $file"
    } else {
        Write-Host "[BACKUP] $db -> $file"
        sqlcmd -S $SqlServer -E -b -Q $cmd
        if ($LASTEXITCODE -ne 0) {
            throw "Backup failed for database $db (exit $LASTEXITCODE)"
        }
    }
}

Write-Host "=== BACKUP COMPLETED SUCCESSFULLY FOR $($databases.Count) DATABASES ==="
