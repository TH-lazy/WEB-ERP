# ERP ELITE V19.0 - Least-Privilege SQL Server Runtime Account Provisioner (Pure ASCII)
# Grants ONLY EXECUTE on business schemas and SELECT on RLS predicate schema (sec).
# Zero db_owner or elevated server roles at runtime.
param(
    [string]$SqlServer = "localhost",
    [switch]$DryRun
)

$ErrorActionPreference = "Stop"

$serviceGrants = @(
    @{ Db = "Shop_IdentityDb";   Login = "erp_svc_identity";   Schemas = @("iam", "hrm", "msg") },
    @{ Db = "Shop_SettingsDb";   Login = "erp_svc_settings";   Schemas = @("cfg") },
    @{ Db = "Shop_CatalogDb";    Login = "erp_svc_catalog";    Schemas = @("cat", "msg") },
    @{ Db = "Shop_InventoryDb";  Login = "erp_svc_inventory";  Schemas = @("inv", "mfg", "msg") },
    @{ Db = "Shop_OrderDb";      Login = "erp_svc_order";      Schemas = @("ord", "msg") },
    @{ Db = "Shop_PurchaseDb";   Login = "erp_svc_purchase";   Schemas = @("pur", "msg") },
    @{ Db = "Shop_CrmDb";        Login = "erp_svc_crm";        Schemas = @("crm", "msg") },
    @{ Db = "Shop_PlatformDb";   Login = "erp_svc_platform";   Schemas = @("ntf", "fil", "sub", "wf", "sfr", "msg") },
    @{ Db = "Shop_AccountingDb"; Login = "erp_svc_accounting"; Schemas = @("acc", "msg") },
    @{ Db = "Shop_PrintDb";      Login = "erp_svc_print";      Schemas = @("prt") }
)

Write-Host "=== ERP ELITE Least-Privilege SQL Provisioning | Server=$SqlServer | DryRun=$($DryRun.IsPresent) ==="

foreach ($entry in $serviceGrants) {
    $db = $entry.Db
    $login = $entry.Login
    $envKey = "ERP_DB_PASS_" + $login.ToUpperInvariant()
    $passVal = [Environment]::GetEnvironmentVariable($envKey)
    if (-not $DryRun -and [string]::IsNullOrWhiteSpace($passVal)) {
        throw "Missing environment variable $envKey for SQL login $login (never hardcode passwords)."
    }

    $grantLines = @()
    foreach ($schema in $entry.Schemas) {
        $grantLines += "IF SCHEMA_ID(N'$schema') IS NOT NULL GRANT EXECUTE ON SCHEMA::[$schema] TO [$login];"
    }
    $grantLines += "IF SCHEMA_ID(N'sec') IS NOT NULL GRANT SELECT ON SCHEMA::[sec] TO [$login];"
    $grantSql = ($grantLines -join " ")

    if ($DryRun) {
        Write-Host "[DRY-RUN] DB=$db | User=$login | Grants: $grantSql"
        continue
    }

    $escapedPass = $passVal.Replace("'", "''")
    $tsql = @"
IF SUSER_ID(N'$login') IS NULL
    CREATE LOGIN [$login] WITH PASSWORD = N'$escapedPass', CHECK_POLICY = ON, CHECK_EXPIRATION = OFF;
IF DB_ID(N'$db') IS NOT NULL
BEGIN
    USE [$db];
    IF DATABASE_PRINCIPAL_ID(N'$login') IS NULL
        CREATE USER [$login] FOR LOGIN [$login];
    $grantSql
END
"@
    sqlcmd -S $SqlServer -E -b -Q $tsql
    if ($LASTEXITCODE -ne 0) {
        throw "Least-privilege provisioning failed for $login on $db (exit $LASTEXITCODE)"
    }
    Write-Host "[OK] Provisioned least-privilege user '$login' on $db"
}

Write-Host "=== LEAST-PRIVILEGE PROVISIONING COMPLETE (10 DATABASES) ==="
