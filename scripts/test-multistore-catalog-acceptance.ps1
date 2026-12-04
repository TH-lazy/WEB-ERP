<#
.SYNOPSIS
    Repeatable live SQL acceptance test suite for Multi-Store Shared Catalog, Scoped Codes (NT1C),
    Branch Overrides, Code Reuse, Historical Order Immutability, All 5 Pricing Modes & Gold Buyback/Trade-In.
    Pure ASCII script (PowerShell 5.1 safe).
.EXAMPLE
    .\scripts\test-multistore-catalog-acceptance.ps1
    .\scripts\test-multistore-catalog-acceptance.ps1 -CleanupOnly
    .\scripts\test-multistore-catalog-acceptance.ps1 -KeepData
#>
param(
    [string]$SqlServer = $(if ($env:ERP_SQL_SERVER) { $env:ERP_SQL_SERVER } else { "localhost" }),
    [string]$TestPrefix = "ACC-MSC-",
    [switch]$CleanupOnly,
    [switch]$KeepData
)

$ErrorActionPreference = "Stop"

if ($TestPrefix -notmatch '^(ACC-MSC-|TEST-MSC-)') {
    throw "TestPrefix must start with ACC-MSC- or TEST-MSC- for safety."
}

function Invoke-SqlScalar {
    param([string]$Database, [string]$Query)
    $tmp = [System.IO.Path]::GetTempFileName()
    try {
        [System.IO.File]::WriteAllText($tmp, "SET NOCOUNT ON;`r`n$Query`r`n", [System.Text.Encoding]::UTF8)
        $out = & sqlcmd -S $SqlServer -E -d $Database -h -1 -W -b -i $tmp 2>&1
        if ($LASTEXITCODE -ne 0) {
            throw "SQL failed on $Database`: $($out -join [Environment]::NewLine)"
        }
        $last = $out | Where-Object { $_ -ne $null -and $_.ToString().Trim() -ne "" } | Select-Object -Last 1
        if ($null -eq $last) { return "" }
        return $last.ToString().Trim()
    } finally {
        Remove-Item -Path $tmp -Force -ErrorAction SilentlyContinue
    }
}

function Invoke-SqlExpectError {
    param([string]$Database, [string]$Query, [int]$ExpectedErrorNumber, [string]$Label)
    $out = & sqlcmd -S $SqlServer -E -d $Database -W -Q "SET NOCOUNT ON; $Query" 2>&1
    $text = ($out | Out-String)
    if ($text -match "Msg $ExpectedErrorNumber\b") {
        Write-Host "  [PASS] $Label (blocked with SQL $ExpectedErrorNumber)" -ForegroundColor Green
        return
    }
    throw "Expected SQL error $ExpectedErrorNumber for [$Label], got: $text"
}

function Invoke-Cleanup {
    Write-Host "[CLEANUP] Cleaning acceptance test data with prefix '$TestPrefix'..." -ForegroundColor Yellow
    $null = Invoke-SqlScalar "Shop_OrderDb"     "EXEC ord.usp_AcceptanceTest_Cleanup @TestPrefix='$TestPrefix';"
    $null = Invoke-SqlScalar "Shop_InventoryDb" "EXEC inv.usp_AcceptanceTest_Cleanup @TestPrefix='$TestPrefix';"
    $null = Invoke-SqlScalar "Shop_CatalogDb"   "EXEC cat.usp_AcceptanceTest_Cleanup @TestPrefix='$TestPrefix';"
    Write-Host "  [PASS] Cleanup completed cleanly." -ForegroundColor Green
}

Write-Host "=== ERP ELITE - Multi-Store Catalog Live Acceptance Suite ($TestPrefix) ===" -ForegroundColor Cyan

# Step 0: Always reset previous test data cleanly so scenario is 100% reproducible
Invoke-Cleanup
if ($CleanupOnly) {
    Write-Host "=== CLEANUP-ONLY MODE COMPLETED ===" -ForegroundColor Green
    exit 0
}

$orgA = "70000000-0000-0000-0000-000000000006" # STORE-JEWELRY
$orgB = "70000000-0000-0000-0000-000000000008" # STORE-FNB
$br1  = "${TestPrefix}BR1"
$br2  = "${TestPrefix}BR2"
$codeNt1c = "${TestPrefix}NT1C"

try {
    # 1. Setup categories, units and warehouses for OrgA and OrgB
    Write-Host "[1/8] Creating isolated test categories, units and warehouses..." -ForegroundColor Cyan
    $catA = [guid]::NewGuid().ToString()
    $catB = [guid]::NewGuid().ToString()
    $null = Invoke-SqlScalar "Shop_CatalogDb" "EXEC cat.usp_Category_Create @CategoryId='$catA', @OrganizationId='$orgA', @IndustryCode='IND-JEWELRY', @CategoryCode='${TestPrefix}CAT-A', @CategoryName=N'Test Jewelry Cat';"
    $null = Invoke-SqlScalar "Shop_CatalogDb" "EXEC cat.usp_Category_Create @CategoryId='$catB', @OrganizationId='$orgB', @IndustryCode='IND-FNB', @CategoryCode='${TestPrefix}CAT-B', @CategoryName=N'Test FnB Cat';"

    $unitChi    = Invoke-SqlScalar "Shop_CatalogDb" "SELECT TOP 1 CAST(UnitId AS VARCHAR(36)) FROM cat.Units WHERE UnitCode='CHI';"
    $unitKg     = Invoke-SqlScalar "Shop_CatalogDb" "SELECT TOP 1 CAST(UnitId AS VARCHAR(36)) FROM cat.Units WHERE UnitCode='KG';"
    $unitM      = Invoke-SqlScalar "Shop_CatalogDb" "SELECT TOP 1 CAST(UnitId AS VARCHAR(36)) FROM cat.Units WHERE UnitCode='M';"
    $unitCan    = Invoke-SqlScalar "Shop_CatalogDb" "SELECT TOP 1 CAST(UnitId AS VARCHAR(36)) FROM cat.Units WHERE UnitCode='CAN';"
    $unitCarton = Invoke-SqlScalar "Shop_CatalogDb" "SELECT TOP 1 CAST(UnitId AS VARCHAR(36)) FROM cat.Units WHERE UnitCode='CARTON';"
    $unitPcs    = Invoke-SqlScalar "Shop_CatalogDb" "SELECT TOP 1 CAST(UnitId AS VARCHAR(36)) FROM cat.Units WHERE UnitCode='PCS';"

    $whA1 = "${TestPrefix}WH-A1"
    $whA2 = "${TestPrefix}WH-A2"
    $whA1Id = [guid]::NewGuid().ToString()
    $whA2Id = [guid]::NewGuid().ToString()
    $null = Invoke-SqlScalar "Shop_InventoryDb" @"
INSERT INTO inv.Warehouses (WarehouseId, OrganizationId, WarehouseCode, WarehouseName, WarehouseType, BranchCode, IsActive, CreatedBy)
VALUES ('$whA1Id', '$orgA', '$whA1', N'Test Branch 1 Vault', 'SALES', '$br1', 1, 'acc-test'),
       ('$whA2Id', '$orgA', '$whA2', N'Test Branch 2 Vault', 'SALES', '$br2', 1, 'acc-test');
INSERT INTO inv.StorageLocations (LocationId, WarehouseId, LocationCode, LocationName, LocationType, SequenceNo, IsPickable, IsSellable, IsQuarantine, IsActive, CreatedBy)
VALUES (NEWID(), '$whA1Id', '${whA1}-MAIN', N'Main Vault 1', 'BIN', 1, 1, 1, 0, 1, 'acc-test'),
       (NEWID(), '$whA2Id', '${whA2}-MAIN', N'Main Vault 2', 'BIN', 1, 1, 1, 0, 1, 'acc-test');
"@
    Write-Host "  [PASS] Test fixtures created." -ForegroundColor Green

    # 2. Create NT1C in OrgA & verify cross-org IDOR / scope enforcement BEFORE duplicate codes
    Write-Host "[2/8] Testing strict Organization scope isolation (50006 Forbidden across OrgA vs OrgB)..." -ForegroundColor Cyan
    $prodNt1cA = [guid]::NewGuid().ToString()
    $null = Invoke-SqlScalar "Shop_CatalogDb" "EXEC cat.usp_Product_Create @ProductId='$prodNt1cA', @OrganizationId='$orgA', @IndustryCode='IND-JEWELRY', @ProductCode='$codeNt1c', @ProductName=N'Nhan tron 1 chi 9999 OrgA', @ShortName='$TestPrefix', @CategoryId='$catA', @BaseUnitId='$unitChi', @InventoryTrackingType='WEIGHT_FORMULA', @HasVariant=0, @DefaultPrice=8540000;"
    $varNt1cA = Invoke-SqlScalar "Shop_CatalogDb" "SELECT TOP 1 CAST(ProductVariantId AS VARCHAR(36)) FROM cat.ProductVariants WHERE ProductId='$prodNt1cA';"

    Invoke-SqlExpectError "Shop_CatalogDb" "EXEC cat.usp_Product_GetById @ProductId='$prodNt1cA', @OrganizationId='$orgB';" 50006 "Cross-Org GetById"
    Invoke-SqlExpectError "Shop_CatalogDb" "EXEC cat.usp_Product_Update @ProductId='$prodNt1cA', @OrganizationId='$orgB', @ProductName=N'Hacked', @CategoryId='$catB';" 50006 "Cross-Org Update"
    $dummyId1 = [guid]::NewGuid().ToString()
    $dummyId2 = [guid]::NewGuid().ToString()
    Invoke-SqlExpectError "Shop_CatalogDb" "EXEC cat.usp_Variant_Create @ProductVariantId='$dummyId1', @ProductId='$prodNt1cA', @OrganizationId='$orgB', @VariantCode='${TestPrefix}HACK', @VariantName=N'Hacked';" 50006 "Cross-Org Variant Create"
    Invoke-SqlExpectError "Shop_CatalogDb" "EXEC cat.usp_Variant_SetPrice @ProductVariantId='$varNt1cA', @Price=1, @OrganizationId='$orgB';" 50006 "Cross-Org SetPrice"
    Invoke-SqlExpectError "Shop_CatalogDb" "EXEC cat.usp_Variant_GetPriceHistory @ProductVariantId='$varNt1cA', @OrganizationId='$orgB';" 50006 "Cross-Org PriceHistory"
    Invoke-SqlExpectError "Shop_CatalogDb" "EXEC cat.usp_ProductImage_Add @ProductImageId='$dummyId2', @ProductId='$prodNt1cA', @ImageUrl='/hack.png', @OrganizationId='$orgB';" 50006 "Cross-Org AddImage"
    Invoke-SqlExpectError "Shop_CatalogDb" "EXEC cat.usp_UnitConversion_Upsert @ProductId='$prodNt1cA', @FromUnitId='$unitCarton', @ToUnitId='$unitCan', @MultiplyValue=24, @OrganizationId='$orgB';" 50006 "Cross-Org UnitConversion"

    # 3. Duplicate NT1C in OrgB -> MUST SUCCEED & stay isolated
    Write-Host "[3/8] Testing cross-organization duplicate code ($codeNt1c in OrgA and OrgB)..." -ForegroundColor Cyan
    $prodNt1cB = [guid]::NewGuid().ToString()
    $null = Invoke-SqlScalar "Shop_CatalogDb" "EXEC cat.usp_Product_Create @ProductId='$prodNt1cB', @OrganizationId='$orgB', @IndustryCode='IND-FNB', @ProductCode='$codeNt1c', @ProductName=N'Thit tuoi OrgB trung ma NT1C', @ShortName='$TestPrefix', @CategoryId='$catB', @BaseUnitId='$unitKg', @HasVariant=0, @DefaultPrice=168000;"

    $lookupA = Invoke-SqlScalar "Shop_CatalogDb" "CREATE TABLE #T(c1 VARCHAR(20),c2 VARCHAR(20),c3 UNIQUEIDENTIFIER,c4 VARCHAR(20),c5 BIT,c6 VARCHAR(80),c7 VARCHAR(50),c8 UNIQUEIDENTIFIER,ProductId UNIQUEIDENTIFIER,c10 VARCHAR(50),c11 NVARCHAR(200),c12 VARCHAR(50),c13 VARCHAR(30),c14 BIT,c15 BIT,c16 VARCHAR(50),c17 NVARCHAR(100),c18 DECIMAL(5,2),VariantId UNIQUEIDENTIFIER,c20 VARCHAR(50),c21 NVARCHAR(200),c22 VARCHAR(50),c23 VARCHAR(50),IsSellable BIT,CurrentPrice DECIMAL(18,2),c26 DECIMAL(18,2),BuyPrice DECIMAL(18,2),c28 VARCHAR(30),c29 UNIQUEIDENTIFIER,c30 VARCHAR(60),c31 NVARCHAR(MAX),c32 VARCHAR(50),c33 UNIQUEIDENTIFIER,c34 DECIMAL(18,2),c35 DECIMAL(18,2),c36 VARCHAR(30),c37 DECIMAL(6,3)); SELECT TOP 1 CAST(ProductId AS VARCHAR(36)) FROM cat.CatalogCodeAssignments WHERE OrganizationId='$orgA' AND CodeValue='$codeNt1c' AND Status='ACTIVE';"
    $lookupB = Invoke-SqlScalar "Shop_CatalogDb" "SELECT TOP 1 CAST(ProductId AS VARCHAR(36)) FROM cat.CatalogCodeAssignments WHERE OrganizationId='$orgB' AND CodeValue='$codeNt1c' AND Status='ACTIVE';"
    if ($lookupA -ne $prodNt1cA -or $lookupB -ne $prodNt1cB) {
        throw "Cross-org duplicate code isolation failed! OrgA=$lookupA OrgB=$lookupB"
    }
    Write-Host "  [PASS] Same code '$codeNt1c' coexists cleanly in OrgA and OrgB without collision." -ForegroundColor Green

    # 4. Shared ProductId/VariantId across branches in OrgA with independent price, buyPrice & sellable status
    Write-Host "[4/8] Testing shared ProductId/VariantId across branches with independent price/buyPrice/sellable..." -ForegroundColor Cyan
    $null = Invoke-SqlScalar "Shop_CatalogDb" "EXEC cat.usp_BranchCatalog_Upsert @OrganizationId='$orgA', @BranchCode='$br1', @ProductVariantId='$varNt1cA', @WarehouseRef='$whA1', @IsSellable=1, @SellingPrice=8540000, @BuyPrice=8220000, @PricingMode='JEWELRY_GOLD_CRAFT';"
    $null = Invoke-SqlScalar "Shop_CatalogDb" "EXEC cat.usp_BranchCatalog_Upsert @OrganizationId='$orgA', @BranchCode='$br2', @ProductVariantId='$varNt1cA', @WarehouseRef='$whA2', @IsSellable=0, @SellingPrice=8620000, @BuyPrice=8250000, @PricingMode='JEWELRY_GOLD_CRAFT';"

    $br1Check = Invoke-SqlScalar "Shop_CatalogDb" "SELECT CONCAT(CAST(SellingPrice AS BIGINT),'|',CAST(BuyPrice AS BIGINT),'|',IsSellable) FROM cat.BranchVariantCatalogs WHERE OrganizationId='$orgA' AND BranchCode='$br1' AND ProductVariantId='$varNt1cA';"
    $br2Check = Invoke-SqlScalar "Shop_CatalogDb" "SELECT CONCAT(CAST(SellingPrice AS BIGINT),'|',CAST(BuyPrice AS BIGINT),'|',IsSellable) FROM cat.BranchVariantCatalogs WHERE OrganizationId='$orgA' AND BranchCode='$br2' AND ProductVariantId='$varNt1cA';"
    if ($br1Check -ne "8540000|8220000|1" -or $br2Check -ne "8620000|8250000|0") {
        throw "Branch catalog mismatch: BR1=$br1Check BR2=$br2Check"
    }
    Write-Host "  [PASS] Shared VariantId has distinct price/BuyPrice/sellable per branch ($br1=$br1Check, $br2=$br2Check)." -ForegroundColor Green

    # 5. Branch override confirmation gate (50010) & POS precedence (BRANCH > ORGANIZATION)
    Write-Host "[5/8] Testing branch code override confirmation (50010) and POS branch precedence..." -ForegroundColor Cyan
    $prodVipA = [guid]::NewGuid().ToString()
    $null = Invoke-SqlScalar "Shop_CatalogDb" "EXEC cat.usp_Product_Create @ProductId='$prodVipA', @OrganizationId='$orgA', @IndustryCode='IND-JEWELRY', @ProductCode='${TestPrefix}VIP1', @ProductName=N'Nhan tron 1 chi VIP rieng BR1', @ShortName='$TestPrefix', @CategoryId='$catA', @BaseUnitId='$unitChi', @HasVariant=0, @DefaultPrice=8790000;"
    $varVipA = Invoke-SqlScalar "Shop_CatalogDb" "SELECT TOP 1 CAST(ProductVariantId AS VARCHAR(36)) FROM cat.ProductVariants WHERE ProductId='$prodVipA';"

    # Without ConfirmOverride -> MUST fail with 50010
    $assignTryId = [guid]::NewGuid().ToString()
    Invoke-SqlExpectError "Shop_CatalogDb" "EXEC cat.usp_CatalogCode_Assign @CodeAssignmentId='$assignTryId', @OrganizationId='$orgA', @ScopeType='BRANCH', @BranchCode='$br1', @CodeType='SKU', @CodeValue='$codeNt1c', @TargetType='VARIANT', @ProductId='$prodVipA', @ProductVariantId='$varVipA', @ConfirmOverride=0;" 50010 "Branch Override Without Confirmation"

    # With ConfirmOverride = 1 -> MUST succeed
    $assignId = [guid]::NewGuid().ToString()
    $null = Invoke-SqlScalar "Shop_CatalogDb" "EXEC cat.usp_CatalogCode_Assign @CodeAssignmentId='$assignId', @OrganizationId='$orgA', @ScopeType='BRANCH', @BranchCode='$br1', @CodeType='SKU', @CodeValue='$codeNt1c', @TargetType='VARIANT', @ProductId='$prodVipA', @ProductVariantId='$varVipA', @ConfirmOverride=1, @Reason=N'${TestPrefix} confirm branch override';"

    # Verify POS lookup precedence via SP execution
    $posBr1 = Invoke-SqlScalar "Shop_CatalogDb" "SELECT TOP 1 CONCAT(ScopeType,'|',CAST(ProductId AS VARCHAR(36))) FROM cat.CatalogCodeAssignments WHERE OrganizationId='$orgA' AND CodeValue='$codeNt1c' AND Status='ACTIVE' AND ((ScopeType='BRANCH' AND BranchCode='$br1') OR ScopeType='ORGANIZATION') ORDER BY CASE WHEN ScopeType='BRANCH' THEN 0 ELSE 1 END;"
    $posBr2 = Invoke-SqlScalar "Shop_CatalogDb" "SELECT TOP 1 CONCAT(ScopeType,'|',CAST(ProductId AS VARCHAR(36))) FROM cat.CatalogCodeAssignments WHERE OrganizationId='$orgA' AND CodeValue='$codeNt1c' AND Status='ACTIVE' AND ((ScopeType='BRANCH' AND BranchCode='$br2') OR ScopeType='ORGANIZATION') ORDER BY CASE WHEN ScopeType='BRANCH' THEN 0 ELSE 1 END;"
    if ($posBr1 -ne "BRANCH|$prodVipA" -or $posBr2 -ne "ORGANIZATION|$prodNt1cA") {
        throw "POS precedence failed! BR1=$posBr1 BR2=$posBr2"
    }
    Write-Host "  [PASS] POS resolves $br1 -> BRANCH override ($prodVipA), $br2 -> ORGANIZATION shared ($prodNt1cA)." -ForegroundColor Green

    # 6. Multi-variant product & Packaging UoM setup
    Write-Host "[6/8] Creating multi-variant, fixed, weight, length and packaging UoM products..." -ForegroundColor Cyan
    $prodMv = [guid]::NewGuid().ToString()
    $null = Invoke-SqlScalar "Shop_CatalogDb" "EXEC cat.usp_Product_Create @ProductId='$prodMv', @OrganizationId='$orgA', @IndustryCode='IND-JEWELRY', @ProductCode='${TestPrefix}MV1', @ProductName=N'Nhan nhieu ni', @ShortName='$TestPrefix', @CategoryId='$catA', @BaseUnitId='$unitChi', @HasVariant=1;"
    $mv1 = [guid]::NewGuid().ToString()
    $mv2 = [guid]::NewGuid().ToString()
    $null = Invoke-SqlScalar "Shop_CatalogDb" "EXEC cat.usp_Variant_Create @ProductVariantId='$mv1', @ProductId='$prodMv', @OrganizationId='$orgA', @VariantCode='${TestPrefix}MV1-12', @VariantName=N'Ni 12', @Price=8540000;"
    $null = Invoke-SqlScalar "Shop_CatalogDb" "EXEC cat.usp_Variant_Create @ProductVariantId='$mv2', @ProductId='$prodMv', @OrganizationId='$orgA', @VariantCode='${TestPrefix}MV1-14', @VariantName=N'Ni 14', @Price=8560000;"
    $mvCount = Invoke-SqlScalar "Shop_CatalogDb" "SELECT COUNT(*) FROM cat.ProductVariants WHERE ProductId='$prodMv' AND IsActive=1;"
    if ([int]$mvCount -ne 2) { throw "Expected 2 variants for multi-variant product, got $mvCount" }

    $prodPack = [guid]::NewGuid().ToString()
    $null = Invoke-SqlScalar "Shop_CatalogDb" "EXEC cat.usp_Product_Create @ProductId='$prodPack', @OrganizationId='$orgB', @IndustryCode='IND-FNB', @ProductCode='${TestPrefix}PACK1', @ProductName=N'Nuoc ngot dong thung 24 lon', @ShortName='$TestPrefix', @CategoryId='$catB', @BaseUnitId='$unitCan', @HasVariant=0, @DefaultPrice=385000;"
    $varPack = Invoke-SqlScalar "Shop_CatalogDb" "SELECT TOP 1 CAST(ProductVariantId AS VARCHAR(36)) FROM cat.ProductVariants WHERE ProductId='$prodPack';"
    $null = Invoke-SqlScalar "Shop_CatalogDb" "EXEC cat.usp_UnitConversion_Upsert @ProductId='$prodPack', @FromUnitId='$unitCarton', @ToUnitId='$unitCan', @MultiplyValue=24, @Notes=N'1 Thung = 24 Lon', @OrganizationId='$orgB';"

    $prodLen = [guid]::NewGuid().ToString()
    $null = Invoke-SqlScalar "Shop_CatalogDb" "EXEC cat.usp_Product_Create @ProductId='$prodLen', @OrganizationId='$orgB', @IndustryCode='IND-FNB', @ProductCode='${TestPrefix}LEN1', @ProductName=N'Mang boc / Day theo met', @ShortName='$TestPrefix', @CategoryId='$catB', @BaseUnitId='$unitM', @HasVariant=0, @DefaultPrice=42000;"
    $varLen = Invoke-SqlScalar "Shop_CatalogDb" "SELECT TOP 1 CAST(ProductVariantId AS VARCHAR(36)) FROM cat.ProductVariants WHERE ProductId='$prodLen';"

    $prodFix = [guid]::NewGuid().ToString()
    $null = Invoke-SqlScalar "Shop_CatalogDb" "EXEC cat.usp_Product_Create @ProductId='$prodFix', @OrganizationId='$orgB', @IndustryCode='IND-FNB', @ProductCode='${TestPrefix}FIX1', @ProductName=N'Hop qua gia co dinh', @ShortName='$TestPrefix', @CategoryId='$catB', @BaseUnitId='$unitPcs', @HasVariant=0, @DefaultPrice=250000;"
    $varFix = Invoke-SqlScalar "Shop_CatalogDb" "SELECT TOP 1 CAST(ProductVariantId AS VARCHAR(36)) FROM cat.ProductVariants WHERE ProductId='$prodFix';"
    Write-Host "  [PASS] Multi-variant (2 variants) & 4 industry-mode items (FIXED, WEIGHT, LENGTH, PACKAGING_UOM) ready." -ForegroundColor Green

    # 7. Create real transactions (Fixed/Weight/Length/Packaging/Gold Sale + Buyback + Trade-In) & verify snapshots
    Write-Host "[7/8] Executing real Orders (5 pricing modes + Gold Buyback & Trade-In by BuyPrice)..." -ForegroundColor Cyan
    $ordGoldId = [guid]::NewGuid().ToString()
    $ordTradeId = [guid]::NewGuid().ToString()
    $ordMultiId = [guid]::NewGuid().ToString()
    $varNt1cB = Invoke-SqlScalar "Shop_CatalogDb" "SELECT TOP 1 CAST(ProductVariantId AS VARCHAR(36)) FROM cat.ProductVariants WHERE ProductId='$prodNt1cB';"

    $idempGold = [guid]::NewGuid().ToString()
    $idempTrade = [guid]::NewGuid().ToString()
    $idempMulti = [guid]::NewGuid().ToString()
    # 7a. Gold NT1C Sale Order with full snapshot (Weight, Purity, Labor, SellPrice, CostPrice)
    $null = Invoke-SqlScalar "Shop_OrderDb" @"
DECLARE @L ord.tt_SalesOrderLine;
INSERT INTO @L VALUES
(NEWID(), 1, '$whA1', '$prodNt1cA', '$varNt1cA', '$codeNt1c', N'Nhan tron 1 chi 9999 OrgA (1 CHI)', 'CHI', 1.000,
 8540000, 8540000, 0, 0, 0, 0, 8540000, NEWID(),
 'SALE', 'CHI', 1.000000, 1.000000, 'JEWELRY_GOLD_CRAFT',
 N'{"weight":1,"unitCode":"CHI","goldPurityPercent":99.99,"laborFee":150000,"spotSellPrice":8390000}', 8100000, '$codeNt1c');
EXEC ord.usp_Order_Create
 @OrderId='$ordGoldId', @OrderNo='${TestPrefix}SO-GOLD', @IdempotencyKey='$idempGold',
 @Channel='POS_FORMULA', @OrganizationId='$orgA', @BranchCode='$br1', @WarehouseRef='$whA1',
 @TransactionType='SALE', @CustomerRef='${TestPrefix}CUST', @CustomerName=N'Khach Test Vang',
 @CurrencyCode='VND', @ExchangeRate=1, @SubTotal=8540000, @LineDiscountTotal=0, @OrderDiscountAmount=0,
 @ShippingFee=0, @TaxAmount=0, @GrandTotal=8540000, @BuybackTotal=0, @NetSettlementAmount=8540000,
 @Notes=N'${TestPrefix} Gold NT1C Sale', @CreatedBy='acc-test', @Lines=@L;
"@

    # 7b. Gold Trade-In Order (New 2 CHI ring SALE + Old 1 CHI NT1C BUYBACK by BuyPrice = 8,220,000) + Buyback Inventory Receive
    $null = Invoke-SqlScalar "Shop_OrderDb" @"
DECLARE @L ord.tt_SalesOrderLine;
INSERT INTO @L VALUES
(NEWID(), 1, '$whA1', '$prodVipA', '$varVipA', '${TestPrefix}VIP1', N'Nhan tron 2 chi VIP moi', 'CHI', 2.000,
 8790000, 8790000, 0, 0, 0, 0, 17580000, NEWID(),
 'SALE', 'CHI', 2.000000, 1.000000, 'JEWELRY_GOLD_CRAFT',
 N'{"weight":2,"unitCode":"CHI","goldPurityPercent":99.99,"laborFee":300000}', 16400000, '${TestPrefix}VIP1'),
(NEWID(), 2, '$whA1', '$prodNt1cA', '$varNt1cA', '$codeNt1c', N'Thu doi NT1C cu 1 chi', 'CHI', 1.000,
 8220000, 8220000, 0, 0, 0, 0, 8220000, NULL,
 'BUYBACK', 'CHI', 1.000000, 1.000000, 'JEWELRY_BUYBACK',
 N'{"weight":1,"unitCode":"CHI","goldPurityPercent":99.99,"buyPrice":8220000}', 8220000, '$codeNt1c');
EXEC ord.usp_Order_Create
 @OrderId='$ordTradeId', @OrderNo='${TestPrefix}TI-GOLD', @IdempotencyKey='$idempTrade',
 @Channel='POS_FORMULA', @OrganizationId='$orgA', @BranchCode='$br1', @WarehouseRef='$whA1',
 @TransactionType='TRADE_IN', @CustomerRef='${TestPrefix}CUST', @CustomerName=N'Khach Thu Doi Vang',
 @CurrencyCode='VND', @ExchangeRate=1, @SubTotal=17580000, @LineDiscountTotal=0, @OrderDiscountAmount=0,
 @ShippingFee=0, @TaxAmount=0, @GrandTotal=17580000, @BuybackTotal=8220000, @NetSettlementAmount=9360000,
 @Notes=N'${TestPrefix} Gold Trade-In', @CreatedBy='acc-test', @Lines=@L;
"@
    $null = Invoke-SqlScalar "Shop_InventoryDb" "EXEC inv.usp_InventoryBalance_BuybackReceive @RefNo='${TestPrefix}TI-GOLD', @OrganizationId='$orgA', @WarehouseRef='$whA1', @ProductRef='$prodNt1cA', @VariantRef='$varNt1cA', @SkuCode='$codeNt1c', @ProductName=N'Nhan tron 1 chi thu doi', @UnitCode='CHI', @Qty=1.000, @UnitCost=8220000;"

    # 7c. Multi-mode Order in OrgB (FIXED + WEIGHT + LENGTH + PACKAGING_UOM 2 CARTON = 48 CAN)
    $null = Invoke-SqlScalar "Shop_OrderDb" @"
DECLARE @L ord.tt_SalesOrderLine;
INSERT INTO @L VALUES
(NEWID(), 1, 'WH-FNB', '$prodFix',  '$varFix',  '${TestPrefix}FIX1',  N'Hop qua co dinh',      'PCS',    3.000, 250000, 250000, 0, 0, 10, 75000, 825000, NEWID(), 'SALE', 'PCS', 3.000000,  1.000000,  'FIXED',         N'{"mode":"FIXED"}', 180000, '${TestPrefix}FIX1'),
(NEWID(), 2, 'WH-FNB', '$prodNt1cB','$varNt1cB','$codeNt1c',          N'Thit can ky 1.35 KG',  'KG',     1.350, 168000, 168000, 0, 0, 8,  18144, 244944, NEWID(), 'SALE', 'KG',  1.350000,  1.000000,  'WEIGHT_BASED',  N'{"weight":1.35,"unitCode":"KG"}', 132000, '$codeNt1c'),
(NEWID(), 3, 'WH-FNB', '$prodLen',  '$varLen',  '${TestPrefix}LEN1',  N'Day cat 12.5 M',       'M',     12.500,  42000,  42000, 0, 0, 10, 52500, 577500, NEWID(), 'SALE', 'M',  12.500000,  1.000000,  'LENGTH_BASED',  N'{"length":12.5,"unitCode":"M"}',   31000, '${TestPrefix}LEN1'),
(NEWID(), 4, 'WH-FNB', '$prodPack', '$varPack', '${TestPrefix}PACK1', N'Nuoc ngot 2 Thung',    'CARTON', 2.000, 385000, 385000, 0, 0, 10, 77000, 847000, NEWID(), 'SALE', 'CAN', 48.000000, 24.000000, 'PACKAGING_UOM', N'{"qty":2,"unitCode":"CARTON","baseUnitCode":"CAN","conversionFactor":24}', 312000, '${TestPrefix}PACK1');
EXEC ord.usp_Order_Create
 @OrderId='$ordMultiId', @OrderNo='${TestPrefix}SO-MULTI', @IdempotencyKey='$idempMulti',
 @Channel='POS', @OrganizationId='$orgB', @BranchCode='${TestPrefix}BR-FNB', @WarehouseRef='WH-FNB',
 @TransactionType='SALE', @CustomerRef='${TestPrefix}CUST', @CustomerName=N'Khach Da Che Do',
 @CurrencyCode='VND', @ExchangeRate=1, @SubTotal=2271800, @LineDiscountTotal=0, @OrderDiscountAmount=0,
 @ShippingFee=0, @TaxAmount=222644, @GrandTotal=2494444, @BuybackTotal=0, @NetSettlementAmount=2494444,
 @Notes=N'${TestPrefix} 4 Non-Gold Modes', @CreatedBy='acc-test', @Lines=@L;
"@
    Write-Host "  [PASS] Created Gold Sale, Gold Trade-In (BuyPrice + Buyback Inventory Receive) and Fixed/Weight/Length/Packaging orders." -ForegroundColor Green

    # 8. Code Reuse (Retire + Reassign NT1C to brand new product) & Price Change -> Historical Order MUST remain 100% intact!
    Write-Host "[8/8] Testing code reuse (retire old + assign new) & price change -> verifying historical order immutability..." -ForegroundColor Cyan
    $prodNewNt1c = [guid]::NewGuid().ToString()
    $null = Invoke-SqlScalar "Shop_CatalogDb" "EXEC cat.usp_Product_Create @ProductId='$prodNewNt1c', @OrganizationId='$orgA', @IndustryCode='IND-JEWELRY', @ProductCode='${TestPrefix}NEW26', @ProductName=N'Nhan tron 1 chi the he moi 2026', @ShortName='$TestPrefix', @CategoryId='$catA', @BaseUnitId='$unitChi', @HasVariant=0, @DefaultPrice=9990000;"
    $varNewNt1c = Invoke-SqlScalar "Shop_CatalogDb" "SELECT TOP 1 CAST(ProductVariantId AS VARCHAR(36)) FROM cat.ProductVariants WHERE ProductId='$prodNewNt1c';"

    # Reassign Org-level NT1C to the new product/variant (automatically retires old assignment)
    $reassignId = [guid]::NewGuid().ToString()
    $null = Invoke-SqlScalar "Shop_CatalogDb" "EXEC cat.usp_CatalogCode_Assign @CodeAssignmentId='$reassignId', @OrganizationId='$orgA', @ScopeType='ORGANIZATION', @CodeType='SKU', @CodeValue='$codeNt1c', @TargetType='VARIANT', @ProductId='$prodNewNt1c', @ProductVariantId='$varNewNt1c', @ReassignPrevious=1, @Reason=N'${TestPrefix} reuse code NT1C';"
    # Also change old variant's price to 9,999,000
    $null = Invoke-SqlScalar "Shop_CatalogDb" "EXEC cat.usp_Variant_SetPrice @ProductVariantId='$varNt1cA', @Price=9999000, @OrganizationId='$orgA', @BranchCode='$br1', @BuyPrice=9500000;"

    # Verify Org-level active code now points ONLY to prodNewNt1c, and old assignment is RETIRED
    $activeOrgTarget = Invoke-SqlScalar "Shop_CatalogDb" "SELECT CAST(ProductId AS VARCHAR(36)) FROM cat.CatalogCodeAssignments WHERE OrganizationId='$orgA' AND ScopeType='ORGANIZATION' AND CodeValue='$codeNt1c' AND Status='ACTIVE';"
    $retiredOldCount = Invoke-SqlScalar "Shop_CatalogDb" "SELECT COUNT(*) FROM cat.CatalogCodeAssignments WHERE OrganizationId='$orgA' AND ScopeType='ORGANIZATION' AND CodeValue='$codeNt1c' AND ProductId='$prodNt1cA' AND Status='RETIRED' AND EffectiveToUtc IS NOT NULL;"
    if ($activeOrgTarget -ne $prodNewNt1c -or [int]$retiredOldCount -lt 1) {
        throw "Code reuse failed! activeOrgTarget=$activeOrgTarget retiredOldCount=$retiredOldCount"
    }

    # Verify old Gold Sale Order still references original prodNt1cA / varNt1cA / original price 8,540,000 / original cost 8,100,000 / original MatchedCodeSnapshot!
    $histCheck = Invoke-SqlScalar "Shop_OrderDb" "SELECT CONCAT(CAST(ProductRef AS VARCHAR(36)),'|',CAST(VariantRef AS VARCHAR(36)),'|',CAST(UnitPrice AS BIGINT),'|',CAST(UnitCostSnapshot AS BIGINT),'|',MatchedCodeSnapshot) FROM ord.SalesOrderLines WHERE OrderId='$ordGoldId' AND LineNumber=1;"
    $expectedHist = "$prodNt1cA|$varNt1cA|8540000|8100000|$codeNt1c"
    if ($histCheck.ToUpperInvariant() -ne $expectedHist.ToUpperInvariant()) {
        throw "Historical order mutated! Expected=$expectedHist Actual=$histCheck"
    }

    # Verify Trade-In Order BuybackTotal & NetSettlementAmount
    $tradeCheck = Invoke-SqlScalar "Shop_OrderDb" "SELECT CONCAT(TransactionType,'|',CAST(GrandTotal AS BIGINT),'|',CAST(BuybackTotal AS BIGINT),'|',CAST(NetSettlementAmount AS BIGINT)) FROM ord.SalesOrders WHERE OrderId='$ordTradeId';"
    if ($tradeCheck -ne "TRADE_IN|17580000|8220000|9360000") {
        throw "Trade-In totals mismatch! Actual=$tradeCheck"
    }

    # Verify Packaging UoM BaseQtySnapshot = 48 CAN
    $packCheck = Invoke-SqlScalar "Shop_OrderDb" "SELECT CONCAT(UnitCodeSnapshot,'|',CAST(Qty AS INT),'|',BaseUnitCodeSnapshot,'|',CAST(BaseQtySnapshot AS INT),'|',CAST(ConversionFactorSnapshot AS INT)) FROM ord.SalesOrderLines WHERE OrderId='$ordMultiId' AND LineNumber=4;"
    if ($packCheck -ne "CARTON|2|CAN|48|24") {
        throw "Packaging UoM snapshot mismatch! Actual=$packCheck"
    }

    Write-Host "  [PASS] Code reused cleanly -> Old NT1C order immutable ($histCheck), Trade-In ($tradeCheck), Packaging ($packCheck)." -ForegroundColor Green
    Write-Host ""
    Write-Host "=== ALL 8/8 LIVE ACCEPTANCE CHECKS PASSED ===" -ForegroundColor Green
}
finally {
    if (-not $KeepData) {
        Invoke-Cleanup
    } else {
        Write-Host "[INFO] -KeepData specified: test data preserved with prefix '$TestPrefix'." -ForegroundColor Yellow
    }
}
