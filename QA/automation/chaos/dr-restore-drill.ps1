# ERP ELITE V20.0 - Automated DR Restore & Integrity Verification Drill (Pure ASCII)
# Restores a verified backup into an isolated scratch DB, runs DBCC CHECKDB and GL parity check,
# and outputs a JSON RPO/RTO evidence artifact. NEVER targets shared ADMIN production DBs.
param(
    [string]$SqlServer = "localhost",
    [string]$SourceDb = "Shop_AccountingDb",
    [string]$BackupFile = "",
    [string]$ScratchDb = "Shop_DrDrill_Scratch",
    [string]$ReportPath = ".\QA\reports\dr-drill-latest.json",
    [switch]$DryRun
)

$ErrorActionPreference = "Stop"

if ($SqlServer -match "(?i)^ADMIN$" -or $SqlServer -match "(?i)prod") {
    throw "ERR_ENV_GUARD_BLOCKED: DR drill refuses to run against protected/shared host '$SqlServer'."
}
if ($ScratchDb -notmatch "(?i)Scratch|DrDrill|QaIsolated") {
    throw "ERR_ENV_GUARD_BLOCKED: ScratchDb '$ScratchDb' must explicitly indicate an isolated drill target."
}

$sw = [System.Diagnostics.Stopwatch]::StartNew()
$resolvedReport = [System.IO.Path]::GetFullPath($ReportPath)

if ($DryRun) {
    $sw.Stop()
    $dryResult = @{
        drillType = "DR_RESTORE_AND_INTEGRITY"
        mode = "DRY_RUN"
        sourceDb = $SourceDb
        scratchDb = $ScratchDb
        sqlServer = $SqlServer
        checksPlanned = @("RESTORE VERIFYONLY", "RESTORE DATABASE WITH RECOVERY", "DBCC CHECKDB WITH NO_INFOMSGS", "GL_DEBIT_EQ_CREDIT_PARITY")
        measuredRtoSeconds = [Math]::Round($sw.Elapsed.TotalSeconds, 3)
        executedAtUtc = (Get-Date).ToUniversalTime().ToString("o")
        verdict = "DRY_RUN_VALIDATED"
    }
    Write-Host ($dryResult | ConvertTo-Json -Depth 4)
    exit 0
}

if ([string]::IsNullOrWhiteSpace($BackupFile) -or -not (Test-Path $BackupFile)) {
    throw "BackupFile not found: $BackupFile"
}

$absBackup = [System.IO.Path]::GetFullPath($BackupFile)
$restoreSql = @"
RESTORE VERIFYONLY FROM DISK = N'$absBackup' WITH CHECKSUM;
IF DB_ID(N'$ScratchDb') IS NOT NULL
BEGIN
    ALTER DATABASE [$ScratchDb] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [$ScratchDb];
END
RESTORE DATABASE [$ScratchDb] FROM DISK = N'$absBackup' WITH RECOVERY, STATS = 25;
DBCC CHECKDB ([$ScratchDb]) WITH NO_INFOMSGS, ALL_ERRORMSGS;
"@

sqlcmd -S $SqlServer -E -b -Q $restoreSql
if ($LASTEXITCODE -ne 0) {
    throw "DR restore or DBCC CHECKDB failed (exit $LASTEXITCODE)"
}

$paritySql = "USE [$ScratchDb]; IF OBJECT_ID(N'acc.JournalEntries', N'U') IS NOT NULL SELECT COUNT(*) AS UnbalancedCount FROM acc.JournalEntries WHERE TotalDebit <> TotalCredit ELSE SELECT 0 AS UnbalancedCount;"
$parityOut = sqlcmd -S $SqlServer -E -b -h -1 -W -Q $paritySql
$unbalanced = [int](($parityOut | Where-Object { $_ -match '^\d+$' } | Select-Object -First 1))
if ($unbalanced -ne 0) {
    throw "DR GL parity failed: found $unbalanced unbalanced journal entries!"
}

$sw.Stop()
$result = @{
    drillType = "DR_RESTORE_AND_INTEGRITY"
    mode = "LIVE_ISOLATED"
    sourceDb = $SourceDb
    scratchDb = $ScratchDb
    backupFile = $absBackup
    dbccCheckDb = "PASSED"
    glUnbalancedEntries = $unbalanced
    measuredRtoSeconds = [Math]::Round($sw.Elapsed.TotalSeconds, 2)
    executedAtUtc = (Get-Date).ToUniversalTime().ToString("o")
    verdict = "PASS"
}

$reportDir = Split-Path -Parent $resolvedReport
if (-not (Test-Path $reportDir)) { New-Item -ItemType Directory -Path $reportDir -Force | Out-Null }
[System.IO.File]::WriteAllText($resolvedReport, ($result | ConvertTo-Json -Depth 4), [System.Text.UTF8Encoding]::new($false))
Write-Host "=== DR RESTORE DRILL PASSED | RTO=$($result.measuredRtoSeconds)s | Artifact=$resolvedReport ==="
