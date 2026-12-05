/* =========================================================================================================
   ERP ELITE V6.5 — MULTI-STORE SHARED CATALOG, SCOPED SELLING CODES, FORMULA PRICING & TRADE-IN SNAPSHOTS
   ---------------------------------------------------------------------------------------------------------
   100% Stored Procedures (Zero Inline T-SQL), Idempotent & Rerunnable, Zero-Downtime Additive Migration.
   Compatible with default sqlcmd (explicit SET ANSI_NULLS ON; SET QUOTED_IDENTIFIER ON; per batch).

   Scope:
     1) Shop_CatalogDb (cat):
        - Decoupled Selling Codes Registry: cat.CatalogCodeAssignments (PRODUCT_CODE / SKU / BARCODE
          scoped by Organization or Branch, with EffectiveFromUtc / EffectiveToUtc & Status ACTIVE/RETIRED).
        - Multi-Branch Shared Catalog: cat.BranchVariantCatalogs (shared ProductId & VariantId with
          per-branch SellingPrice, BuyPrice, IsSellable, PricingMode, Formula/Schedule linkage).
        - Branch-aware Price History & Schedules: BranchCode / OrganizationId / BuyPrice on
          cat.ProductVariantPricing; BranchCode / GoldPurityPercent on cat.PriceSchedules.
        - Strict OrganizationId scope enforcement (THROW 50006 Forbidden) on ALL ID/code SPs:
          GetById, LookupByCode, Update, Deactivate, Variant_Create/SetPrice/GetPriceHistory,
          UnitConversion_GetByProduct/Upsert, ProductImage_*.
        - Branch Override Confirmation (THROW 50010 when branch code collides with org code without
          @ConfirmOverride = 1), Retire & Reassign workflow, and deterministic POS lookup with
          Branch > Organization precedence & conflict detection.
     2) Shop_OrderDb (ord):
        - SalesOrders: BranchCode, TransactionType (SALE/BUYBACK/TRADE_IN), BuybackTotal, NetSettlementAmount.
        - SalesOrderLines: LineType (SALE/BUYBACK), BaseUnitCodeSnapshot, BaseQtySnapshot,
          ConversionFactorSnapshot, PricingModeSnapshot, PricingParametersJson, MatchedCodeSnapshot
          (alongside existing UnitCostSnapshot).
        - Upgraded ord.tt_SalesOrderLine & ord.usp_Order_Create.
     3) Shop_InventoryDb (inv):
        - inv.Warehouses.BranchCode for branch-warehouse mapping.
        - inv.usp_InventoryBalance_BuybackReceive for gold buyback / trade-in inbound stock + MWAC cost.
     4) Safe Acceptance-Test Cleanup SPs (strictly guarded by 'ACC-MSC-' / 'TEST-' prefix).
   ========================================================================================================= */

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* =========================================================================================================
   PART 1: Shop_CatalogDb — TABLES, COLUMNS, INDEXES, UNITS & BACKFILL
   ========================================================================================================= */
USE [Shop_CatalogDb];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

-- 1.1 Additive columns on cat.ProductVariantPricing
IF COL_LENGTH('cat.ProductVariantPricing', 'OrganizationId') IS NULL
    ALTER TABLE cat.ProductVariantPricing ADD OrganizationId UNIQUEIDENTIFIER NULL;
IF COL_LENGTH('cat.ProductVariantPricing', 'BranchCode') IS NULL
    ALTER TABLE cat.ProductVariantPricing ADD BranchCode VARCHAR(50) NULL;
IF COL_LENGTH('cat.ProductVariantPricing', 'BuyPrice') IS NULL
    ALTER TABLE cat.ProductVariantPricing ADD BuyPrice DECIMAL(18,2) NULL;
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Backfill OrganizationId on cat.ProductVariantPricing
UPDATE pr
SET pr.OrganizationId = p.OrganizationId
FROM cat.ProductVariantPricing pr
INNER JOIN cat.ProductVariants pv ON pv.ProductVariantId = pr.ProductVariantId
INNER JOIN cat.Products p ON p.ProductId = pv.ProductId
WHERE pr.OrganizationId IS NULL AND p.OrganizationId IS NOT NULL;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_cat_VariantPricing_Var_Branch_Created'
      AND object_id = OBJECT_ID(N'cat.ProductVariantPricing')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_cat_VariantPricing_Var_Branch_Created
        ON cat.ProductVariantPricing (ProductVariantId, BranchCode, CreatedAt DESC)
        INCLUDE (Price, OriginalPrice, BuyPrice, OrganizationId);
END
GO

-- 1.2 Additive columns on cat.PriceSchedules
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH('cat.PriceSchedules', 'BranchCode') IS NULL
    ALTER TABLE cat.PriceSchedules ADD BranchCode VARCHAR(50) NULL;
IF COL_LENGTH('cat.PriceSchedules', 'GoldPurityPercent') IS NULL
    ALTER TABLE cat.PriceSchedules ADD GoldPurityPercent DECIMAL(6,3) NULL;
GO

-- Backfill gold purity percentages on existing jewelry schedules
UPDATE cat.PriceSchedules
SET GoldPurityPercent = CASE
        WHEN ItemCode LIKE '%9999%' OR ItemCode LIKE '%24K%' THEN 99.990
        WHEN ItemCode LIKE '%18K%'  OR ItemCode LIKE '%750%' THEN 75.000
        WHEN ItemCode LIKE '%14K%'  OR ItemCode LIKE '%585%' THEN 58.500
        WHEN ItemCode LIKE '%925%'                           THEN 92.500
        ELSE GoldPurityPercent
    END
WHERE IndustryCode = 'IND-JEWELRY' AND GoldPurityPercent IS NULL;
GO

-- 1.3 Ensure standard multi-industry units exist (CHI, LUONG, M2, M, KG, GR, PCS, BOX, PACK, CAN, CARTON)
IF NOT EXISTS (SELECT 1 FROM cat.Units WHERE UnitCode = 'CHI')
    INSERT INTO cat.Units (UnitId, UnitCode, UnitName, IsActive) VALUES (NEWID(), 'CHI', N'Chỉ (3.75g)', 1);
IF NOT EXISTS (SELECT 1 FROM cat.Units WHERE UnitCode = 'LUONG')
    INSERT INTO cat.Units (UnitId, UnitCode, UnitName, IsActive) VALUES (NEWID(), 'LUONG', N'Lượng / Cây (37.5g)', 1);
IF NOT EXISTS (SELECT 1 FROM cat.Units WHERE UnitCode = 'M2')
    INSERT INTO cat.Units (UnitId, UnitCode, UnitName, IsActive) VALUES (NEWID(), 'M2', N'Mét vuông (m2)', 1);
GO

-- 1.4 Table: cat.BranchVariantCatalogs (shared ProductId/VariantId with per-branch price, buyPrice, sellable, pricing mode)
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'cat.BranchVariantCatalogs', N'U') IS NULL
BEGIN
    CREATE TABLE cat.BranchVariantCatalogs
    (
        BranchCatalogId       UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_cat_BranchVariantCatalogs PRIMARY KEY,
        OrganizationId        UNIQUEIDENTIFIER NOT NULL,
        BranchCode            VARCHAR(50)      NOT NULL,
        ProductId             UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_cat_BranchCat_Product REFERENCES cat.Products(ProductId),
        ProductVariantId      UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_cat_BranchCat_Variant REFERENCES cat.ProductVariants(ProductVariantId),
        WarehouseRef          VARCHAR(50)      NULL,
        IsSellable            BIT              NOT NULL CONSTRAINT DF_cat_BranchCat_IsSellable DEFAULT (1),
        IsActive              BIT              NOT NULL CONSTRAINT DF_cat_BranchCat_IsActive DEFAULT (1),
        SellingPrice          DECIMAL(18,2)    NULL,
        OriginalPrice         DECIMAL(18,2)    NULL,
        BuyPrice              DECIMAL(18,2)    NULL,
        PricingMode           VARCHAR(30)      NOT NULL CONSTRAINT DF_cat_BranchCat_PricingMode DEFAULT ('FIXED'),
        PricingFormulaId      UNIQUEIDENTIFIER NULL,
        PriceScheduleItemCode VARCHAR(60)      NULL,
        PricingParamsJson     NVARCHAR(MAX)    NULL,
        UpdatedBy             VARCHAR(100)     NULL,
        CreatedAtUtc          DATETIME2(3)     NOT NULL CONSTRAINT DF_cat_BranchCat_Created DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc          DATETIME2(3)     NULL,
        CONSTRAINT CK_cat_BranchCat_Prices CHECK (
            (SellingPrice IS NULL OR SellingPrice >= 0) AND
            (OriginalPrice IS NULL OR OriginalPrice >= 0) AND
            (BuyPrice IS NULL OR BuyPrice >= 0)
        )
    );

    CREATE UNIQUE NONCLUSTERED INDEX UX_cat_BranchVariantCatalogs_Org_Branch_Var
        ON cat.BranchVariantCatalogs (OrganizationId, BranchCode, ProductVariantId);

    CREATE NONCLUSTERED INDEX IX_cat_BranchVariantCatalogs_Org_Prod
        ON cat.BranchVariantCatalogs (OrganizationId, ProductId, BranchCode)
        INCLUDE (ProductVariantId, SellingPrice, BuyPrice, IsSellable, IsActive, PricingMode);
END
GO

-- 1.5 Table: cat.CatalogCodeAssignments (decoupled ProductCode / SKU / Barcode registry by scope & effective window)
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'cat.CatalogCodeAssignments', N'U') IS NULL
BEGIN
    CREATE TABLE cat.CatalogCodeAssignments
    (
        CodeAssignmentId UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_cat_CatalogCodeAssignments PRIMARY KEY,
        OrganizationId   UNIQUEIDENTIFIER NOT NULL,
        ScopeType        VARCHAR(20)      NOT NULL, -- ORGANIZATION | BRANCH
        BranchCode       VARCHAR(50)      NULL,
        CodeType         VARCHAR(20)      NOT NULL, -- PRODUCT_CODE | SKU | BARCODE
        CodeValue        VARCHAR(80)      NOT NULL,
        TargetType       VARCHAR(20)      NOT NULL, -- PRODUCT | VARIANT
        ProductId        UNIQUEIDENTIFIER NOT NULL CONSTRAINT FK_cat_CodeAssign_Product REFERENCES cat.Products(ProductId),
        ProductVariantId UNIQUEIDENTIFIER NULL     CONSTRAINT FK_cat_CodeAssign_Variant REFERENCES cat.ProductVariants(ProductVariantId),
        EffectiveFromUtc DATETIME2(3)     NOT NULL CONSTRAINT DF_cat_CodeAssign_From DEFAULT (SYSUTCDATETIME()),
        EffectiveToUtc   DATETIME2(3)     NULL,
        Status           VARCHAR(20)      NOT NULL CONSTRAINT DF_cat_CodeAssign_Status DEFAULT ('ACTIVE'), -- ACTIVE | RETIRED
        OverridesOrgCode BIT              NOT NULL CONSTRAINT DF_cat_CodeAssign_Override DEFAULT (0),
        Reason           NVARCHAR(300)    NULL,
        CreatedBy        VARCHAR(100)     NULL,
        CreatedAtUtc     DATETIME2(3)     NOT NULL CONSTRAINT DF_cat_CodeAssign_Created DEFAULT (SYSUTCDATETIME()),
        RetiredBy        VARCHAR(100)     NULL,
        RetiredAtUtc     DATETIME2(3)     NULL,
        CONSTRAINT CK_cat_CodeAssign_Scope CHECK (
            (ScopeType = 'ORGANIZATION' AND BranchCode IS NULL) OR
            (ScopeType = 'BRANCH' AND BranchCode IS NOT NULL AND LTRIM(RTRIM(BranchCode)) <> '')
        ),
        CONSTRAINT CK_cat_CodeAssign_Target CHECK (
            (TargetType = 'PRODUCT' AND ProductVariantId IS NULL) OR
            (TargetType = 'VARIANT' AND ProductVariantId IS NOT NULL)
        ),
        CONSTRAINT CK_cat_CodeAssign_CodeType CHECK (CodeType IN ('PRODUCT_CODE', 'SKU', 'BARCODE')),
        CONSTRAINT CK_cat_CodeAssign_Status   CHECK (Status IN ('ACTIVE', 'RETIRED')),
        CONSTRAINT CK_cat_CodeAssign_Window   CHECK (EffectiveToUtc IS NULL OR EffectiveToUtc >= EffectiveFromUtc)
    );

    CREATE NONCLUSTERED INDEX IX_cat_CodeAssign_Lookup
        ON cat.CatalogCodeAssignments (OrganizationId, CodeValue, Status, ScopeType, BranchCode)
        INCLUDE (CodeType, TargetType, ProductId, ProductVariantId, EffectiveFromUtc, EffectiveToUtc, OverridesOrgCode);

    CREATE NONCLUSTERED INDEX IX_cat_CodeAssign_Target
        ON cat.CatalogCodeAssignments (OrganizationId, ProductId, ProductVariantId, Status)
        INCLUDE (ScopeType, BranchCode, CodeType, CodeValue, EffectiveFromUtc, EffectiveToUtc);

    CREATE UNIQUE NONCLUSTERED INDEX UX_cat_CodeAssign_Active_Org
        ON cat.CatalogCodeAssignments (OrganizationId, CodeType, CodeValue)
        WHERE Status = 'ACTIVE' AND EffectiveToUtc IS NULL AND ScopeType = 'ORGANIZATION';

    CREATE UNIQUE NONCLUSTERED INDEX UX_cat_CodeAssign_Active_Branch
        ON cat.CatalogCodeAssignments (OrganizationId, BranchCode, CodeType, CodeValue)
        WHERE Status = 'ACTIVE' AND EffectiveToUtc IS NULL AND ScopeType = 'BRANCH';
END
GO

-- 1.6 Idempotent Backfill into cat.CatalogCodeAssignments for existing active products & variants
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (SELECT 1 FROM cat.CatalogCodeAssignments)
BEGIN
    ;WITH ProdCodes AS (
        SELECT
            p.OrganizationId,
            UPPER(LTRIM(RTRIM(p.ProductCode))) AS CodeValue,
            p.ProductId,
            ROW_NUMBER() OVER (PARTITION BY p.OrganizationId, UPPER(LTRIM(RTRIM(p.ProductCode))) ORDER BY p.CreatedAt, p.ProductId) AS rn
        FROM cat.Products p
        WHERE p.OrganizationId IS NOT NULL
          AND p.IsActive = 1
          AND NULLIF(LTRIM(RTRIM(p.ProductCode)), '') IS NOT NULL
    )
    INSERT INTO cat.CatalogCodeAssignments
        (CodeAssignmentId, OrganizationId, ScopeType, BranchCode, CodeType, CodeValue, TargetType, ProductId, ProductVariantId, EffectiveFromUtc, Status, CreatedBy)
    SELECT
        NEWID(), pc.OrganizationId, 'ORGANIZATION', NULL, 'PRODUCT_CODE', pc.CodeValue, 'PRODUCT', pc.ProductId, NULL, SYSUTCDATETIME(), 'ACTIVE', 'v65-backfill'
    FROM ProdCodes pc
    WHERE pc.rn = 1
      AND NOT EXISTS (
          SELECT 1 FROM cat.CatalogCodeAssignments a
          WHERE a.OrganizationId = pc.OrganizationId AND a.ScopeType = 'ORGANIZATION'
            AND a.CodeType = 'PRODUCT_CODE' AND a.CodeValue = pc.CodeValue AND a.Status = 'ACTIVE' AND a.EffectiveToUtc IS NULL
      );

    ;WITH VarSkus AS (
        SELECT
            p.OrganizationId,
            UPPER(LTRIM(RTRIM(COALESCE(NULLIF(pv.SKU, ''), pv.VariantCode)))) AS CodeValue,
            p.ProductId,
            pv.ProductVariantId,
            ROW_NUMBER() OVER (
                PARTITION BY p.OrganizationId, UPPER(LTRIM(RTRIM(COALESCE(NULLIF(pv.SKU, ''), pv.VariantCode))))
                ORDER BY pv.CreatedAt, pv.ProductVariantId
            ) AS rn
        FROM cat.ProductVariants pv
        INNER JOIN cat.Products p ON p.ProductId = pv.ProductId
        WHERE p.OrganizationId IS NOT NULL
          AND p.IsActive = 1 AND pv.IsActive = 1
          AND NULLIF(LTRIM(RTRIM(COALESCE(NULLIF(pv.SKU, ''), pv.VariantCode))), '') IS NOT NULL
    )
    INSERT INTO cat.CatalogCodeAssignments
        (CodeAssignmentId, OrganizationId, ScopeType, BranchCode, CodeType, CodeValue, TargetType, ProductId, ProductVariantId, EffectiveFromUtc, Status, CreatedBy)
    SELECT
        NEWID(), vs.OrganizationId, 'ORGANIZATION', NULL, 'SKU', vs.CodeValue, 'VARIANT', vs.ProductId, vs.ProductVariantId, SYSUTCDATETIME(), 'ACTIVE', 'v65-backfill'
    FROM VarSkus vs
    WHERE vs.rn = 1
      AND NOT EXISTS (
          SELECT 1 FROM cat.CatalogCodeAssignments a
          WHERE a.OrganizationId = vs.OrganizationId AND a.ScopeType = 'ORGANIZATION'
            AND a.CodeType = 'SKU' AND a.CodeValue = vs.CodeValue AND a.Status = 'ACTIVE' AND a.EffectiveToUtc IS NULL
      );

    ;WITH VarBarcodes AS (
        SELECT
            p.OrganizationId,
            UPPER(LTRIM(RTRIM(pv.Barcode))) AS CodeValue,
            p.ProductId,
            pv.ProductVariantId,
            ROW_NUMBER() OVER (
                PARTITION BY p.OrganizationId, UPPER(LTRIM(RTRIM(pv.Barcode)))
                ORDER BY pv.CreatedAt, pv.ProductVariantId
            ) AS rn
        FROM cat.ProductVariants pv
        INNER JOIN cat.Products p ON p.ProductId = pv.ProductId
        WHERE p.OrganizationId IS NOT NULL
          AND p.IsActive = 1 AND pv.IsActive = 1
          AND NULLIF(LTRIM(RTRIM(pv.Barcode)), '') IS NOT NULL
    )
    INSERT INTO cat.CatalogCodeAssignments
        (CodeAssignmentId, OrganizationId, ScopeType, BranchCode, CodeType, CodeValue, TargetType, ProductId, ProductVariantId, EffectiveFromUtc, Status, CreatedBy)
    SELECT
        NEWID(), vb.OrganizationId, 'ORGANIZATION', NULL, 'BARCODE', vb.CodeValue, 'VARIANT', vb.ProductId, vb.ProductVariantId, SYSUTCDATETIME(), 'ACTIVE', 'v65-backfill'
    FROM VarBarcodes vb
    WHERE vb.rn = 1
      AND NOT EXISTS (
          SELECT 1 FROM cat.CatalogCodeAssignments a
          WHERE a.OrganizationId = vb.OrganizationId AND a.ScopeType = 'ORGANIZATION'
            AND a.CodeType = 'BARCODE' AND a.CodeValue = vb.CodeValue AND a.Status = 'ACTIVE' AND a.EffectiveToUtc IS NULL
      );
END
GO

/* =========================================================================================================
   PART 2: Shop_CatalogDb — SCOPE-HARDENED & MULTI-STORE STORED PROCEDURES
   ========================================================================================================= */

-- 2.1 cat.usp_Product_GetAll (supports optional @BranchCode for branch effective price & sellable status)
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_Product_GetAll
    @OrganizationId        UNIQUEIDENTIFIER = NULL,
    @BranchCode            VARCHAR(50)      = NULL,
    @IndustryCode          VARCHAR(30)      = NULL,
    @Search                NVARCHAR(200)    = NULL,
    @CategoryId            UNIQUEIDENTIFIER = NULL,
    @BrandId               UNIQUEIDENTIFIER = NULL,
    @MinPrice              DECIMAL(18,2)    = NULL,
    @MaxPrice              DECIMAL(18,2)    = NULL,
    @IsActive              BIT              = 1,
    @IsSellable            BIT              = NULL,
    @InventoryTrackingType VARCHAR(30)      = NULL,
    @SortBy                VARCHAR(30)      = 'code_asc',
    @Page                  INT              = 1,
    @PageSize              INT              = 50
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @CleanBranch VARCHAR(50)   = NULLIF(UPPER(LTRIM(RTRIM(@BranchCode))), '');
    DECLARE @Keyword     NVARCHAR(200) = NULLIF(LTRIM(RTRIM(@Search)), N'');
    DECLARE @KeywordNorm NVARCHAR(200) = CASE
        WHEN @Keyword IS NULL THEN NULL
        WHEN OBJECT_ID('cat.fn_NormalizeVietnamese', 'FN') IS NOT NULL THEN cat.fn_NormalizeVietnamese(@Keyword)
        ELSE LOWER(@Keyword)
    END;
    DECLARE @TrackFilter VARCHAR(30) = NULLIF(UPPER(LTRIM(RTRIM(@InventoryTrackingType))), '');
    DECLARE @NowUtc      DATETIME2(3) = SYSUTCDATETIME();

    IF @Page IS NULL OR @Page < 1 SET @Page = 1;
    IF @PageSize IS NULL OR @PageSize < 1 SET @PageSize = 50;
    IF @PageSize > 200 SET @PageSize = 200;

    DECLARE @Offset INT = (@Page - 1) * @PageSize;

    SELECT
        p.ProductId,
        dv.ProductVariantId AS DefaultVariantId,
        p.OrganizationId,
        COALESCE(p.IndustryCode, c.IndustryCode) AS IndustryCode,
        p.ProductCode,
        p.ProductName,
        p.ShortName,
        p.ProductType,
        p.SKU,
        p.Barcode,
        p.ManufacturerPartNo,
        p.InventoryTrackingType,
        p.WarrantyMonths,
        p.WarrantyType,
        p.ReorderPoint,
        p.SpecificationsJson,
        p.Description,
        p.HasVariant,
        p.IsActive,
        COALESCE(vs.BranchIsSellable, p.IsSellable) AS IsSellable,
        p.IsPurchasable,
        p.CategoryId,
        c.CategoryCode,
        c.CategoryName,
        c.DefaultVatRate,
        p.BrandId,
        b.BrandCode,
        b.BrandName,
        p.BaseUnitId,
        u.UnitCode AS BaseUnitCode,
        u.UnitName AS BaseUnitName,
        ISNULL(vs.VariantCount, 0) AS VariantCount,
        vs.MinPrice,
        vs.MaxPrice,
        vs.OriginalPrice,
        vs.BuyPrice,
        vs.PricingMode,
        img.ImageUrl AS PrimaryImageUrl,
        p.CreatedAt,
        p.UpdatedAt
    FROM cat.Products p
    LEFT JOIN cat.Categories c ON c.CategoryId = p.CategoryId
    LEFT JOIN cat.Brands b     ON b.BrandId    = p.BrandId
    LEFT JOIN cat.Units u      ON u.UnitId     = p.BaseUnitId
    OUTER APPLY (
        SELECT TOP 1 pv0.ProductVariantId
        FROM cat.ProductVariants pv0
        WHERE pv0.ProductId = p.ProductId AND pv0.IsActive = 1
        ORDER BY pv0.VariantCode
    ) dv
    OUTER APPLY (
        SELECT
            COUNT(*) AS VariantCount,
            MIN(COALESCE(bc.SellingPrice, lp.Price)) AS MinPrice,
            MAX(COALESCE(bc.SellingPrice, lp.Price)) AS MaxPrice,
            MAX(COALESCE(bc.OriginalPrice, lp.OriginalPrice)) AS OriginalPrice,
            MAX(COALESCE(bc.BuyPrice, lp.BuyPrice)) AS BuyPrice,
            MAX(bc.PricingMode) AS PricingMode,
            CAST(MAX(CASE WHEN bc.BranchCatalogId IS NOT NULL THEN CAST(bc.IsSellable AS INT) ELSE NULL END) AS BIT) AS BranchIsSellable
        FROM cat.ProductVariants pv
        LEFT JOIN cat.BranchVariantCatalogs bc
               ON @CleanBranch IS NOT NULL
              AND bc.OrganizationId = p.OrganizationId
              AND bc.BranchCode = @CleanBranch
              AND bc.ProductVariantId = pv.ProductVariantId
              AND bc.IsActive = 1
        OUTER APPLY (
            SELECT TOP 1 pr.Price, pr.OriginalPrice, pr.BuyPrice
            FROM cat.ProductVariantPricing pr
            WHERE pr.ProductVariantId = pv.ProductVariantId
              AND (pr.BranchCode IS NULL OR (@CleanBranch IS NOT NULL AND pr.BranchCode = @CleanBranch))
            ORDER BY CASE WHEN @CleanBranch IS NOT NULL AND pr.BranchCode = @CleanBranch THEN 0 ELSE 1 END, pr.CreatedAt DESC
        ) lp
        WHERE pv.ProductId = p.ProductId AND pv.IsActive = 1
    ) vs
    OUTER APPLY (
        SELECT TOP 1 pi.ImageUrl
        FROM cat.ProductImages pi
        WHERE pi.ProductId = p.ProductId AND pi.IsActive = 1
        ORDER BY pi.DisplayOrder, pi.CreatedAt
    ) img
    WHERE (@OrganizationId IS NULL OR p.OrganizationId = @OrganizationId)
      AND (@IndustryCode   IS NULL OR COALESCE(p.IndustryCode, c.IndustryCode) = @IndustryCode)
      AND (@TrackFilter    IS NULL OR p.InventoryTrackingType = @TrackFilter)
      AND (@Keyword IS NULL
           OR NOT EXISTS (
               SELECT 1
               FROM STRING_SPLIT(@KeywordNorm, N' ') tok
               WHERE LTRIM(RTRIM(tok.value)) <> N''
                 AND ISNULL(p.SearchNormalized, LOWER(CONCAT(p.ProductCode, N' ', p.ProductName, N' ', ISNULL(p.SKU, ''), N' ', ISNULL(p.Barcode, ''), N' ', ISNULL(p.ManufacturerPartNo, ''))))
                     NOT LIKE N'%' + LTRIM(RTRIM(tok.value)) + N'%'
           )
           OR p.ProductName        LIKE N'%' + @Keyword + N'%'
           OR p.ProductCode        LIKE '%' + @Keyword + '%'
           OR p.SKU                LIKE '%' + @Keyword + '%'
           OR p.Barcode            LIKE '%' + @Keyword + '%'
           OR p.ManufacturerPartNo LIKE '%' + @Keyword + '%'
           OR EXISTS (
               SELECT 1 FROM cat.ProductVariants pv2
               WHERE pv2.ProductId = p.ProductId
                 AND (pv2.SKU LIKE '%' + @Keyword + '%' OR pv2.Barcode LIKE '%' + @Keyword + '%' OR pv2.VariantCode LIKE '%' + @Keyword + '%')
           )
           OR EXISTS (
               SELECT 1 FROM cat.CatalogCodeAssignments ca
               WHERE ca.ProductId = p.ProductId
                 AND ca.OrganizationId = p.OrganizationId
                 AND ca.Status = 'ACTIVE'
                 AND ca.EffectiveFromUtc <= @NowUtc
                 AND (ca.EffectiveToUtc IS NULL OR ca.EffectiveToUtc > @NowUtc)
                 AND (ca.ScopeType = 'ORGANIZATION' OR (@CleanBranch IS NOT NULL AND ca.BranchCode = @CleanBranch))
                 AND ca.CodeValue LIKE '%' + UPPER(@Keyword) + '%'
           ))
      AND (@CategoryId IS NULL OR p.CategoryId = @CategoryId)
      AND (@BrandId    IS NULL OR p.BrandId    = @BrandId)
      AND (@MinPrice   IS NULL OR vs.MinPrice  >= @MinPrice)
      AND (@MaxPrice   IS NULL OR vs.MinPrice  <= @MaxPrice)
      AND (@IsActive   IS NULL OR p.IsActive   = @IsActive)
      AND (@IsSellable IS NULL OR COALESCE(vs.BranchIsSellable, p.IsSellable) = @IsSellable)
    ORDER BY
        CASE WHEN @SortBy = 'price_asc'  THEN ISNULL(vs.MinPrice, 0) END ASC,
        CASE WHEN @SortBy = 'price_desc' THEN ISNULL(vs.MinPrice, 0) END DESC,
        CASE WHEN @SortBy = 'newest'     THEN p.CreatedAt END DESC,
        CASE WHEN @SortBy = 'name_asc'   THEN p.ProductName END ASC,
        p.ProductCode ASC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;

    SELECT COUNT(*) AS TotalCount
    FROM cat.Products p
    LEFT JOIN cat.Categories c ON c.CategoryId = p.CategoryId
    OUTER APPLY (
        SELECT
            MIN(COALESCE(bc.SellingPrice, lp.Price)) AS MinPrice,
            CAST(MAX(CASE WHEN bc.BranchCatalogId IS NOT NULL THEN CAST(bc.IsSellable AS INT) ELSE NULL END) AS BIT) AS BranchIsSellable
        FROM cat.ProductVariants pv
        LEFT JOIN cat.BranchVariantCatalogs bc
               ON @CleanBranch IS NOT NULL
              AND bc.OrganizationId = p.OrganizationId
              AND bc.BranchCode = @CleanBranch
              AND bc.ProductVariantId = pv.ProductVariantId
              AND bc.IsActive = 1
        OUTER APPLY (
            SELECT TOP 1 pr.Price
            FROM cat.ProductVariantPricing pr
            WHERE pr.ProductVariantId = pv.ProductVariantId
              AND (pr.BranchCode IS NULL OR (@CleanBranch IS NOT NULL AND pr.BranchCode = @CleanBranch))
            ORDER BY CASE WHEN @CleanBranch IS NOT NULL AND pr.BranchCode = @CleanBranch THEN 0 ELSE 1 END, pr.CreatedAt DESC
        ) lp
        WHERE pv.ProductId = p.ProductId AND pv.IsActive = 1
    ) vs
    WHERE (@OrganizationId IS NULL OR p.OrganizationId = @OrganizationId)
      AND (@IndustryCode   IS NULL OR COALESCE(p.IndustryCode, c.IndustryCode) = @IndustryCode)
      AND (@TrackFilter    IS NULL OR p.InventoryTrackingType = @TrackFilter)
      AND (@Keyword IS NULL
           OR NOT EXISTS (
               SELECT 1
               FROM STRING_SPLIT(@KeywordNorm, N' ') tok
               WHERE LTRIM(RTRIM(tok.value)) <> N''
                 AND ISNULL(p.SearchNormalized, LOWER(CONCAT(p.ProductCode, N' ', p.ProductName, N' ', ISNULL(p.SKU, ''), N' ', ISNULL(p.Barcode, ''), N' ', ISNULL(p.ManufacturerPartNo, ''))))
                     NOT LIKE N'%' + LTRIM(RTRIM(tok.value)) + N'%'
           )
           OR p.ProductName        LIKE N'%' + @Keyword + N'%'
           OR p.ProductCode        LIKE '%' + @Keyword + '%'
           OR p.SKU                LIKE '%' + @Keyword + '%'
           OR p.Barcode            LIKE '%' + @Keyword + '%'
           OR p.ManufacturerPartNo LIKE '%' + @Keyword + '%'
           OR EXISTS (
               SELECT 1 FROM cat.ProductVariants pv2
               WHERE pv2.ProductId = p.ProductId
                 AND (pv2.SKU LIKE '%' + @Keyword + '%' OR pv2.Barcode LIKE '%' + @Keyword + '%' OR pv2.VariantCode LIKE '%' + @Keyword + '%')
           )
           OR EXISTS (
               SELECT 1 FROM cat.CatalogCodeAssignments ca
               WHERE ca.ProductId = p.ProductId
                 AND ca.OrganizationId = p.OrganizationId
                 AND ca.Status = 'ACTIVE'
                 AND ca.EffectiveFromUtc <= @NowUtc
                 AND (ca.EffectiveToUtc IS NULL OR ca.EffectiveToUtc > @NowUtc)
                 AND (ca.ScopeType = 'ORGANIZATION' OR (@CleanBranch IS NOT NULL AND ca.BranchCode = @CleanBranch))
                 AND ca.CodeValue LIKE '%' + UPPER(@Keyword) + '%'
           ))
      AND (@CategoryId IS NULL OR p.CategoryId = @CategoryId)
      AND (@BrandId    IS NULL OR p.BrandId    = @BrandId)
      AND (@MinPrice   IS NULL OR vs.MinPrice  >= @MinPrice)
      AND (@MaxPrice   IS NULL OR vs.MinPrice  <= @MaxPrice)
      AND (@IsActive   IS NULL OR p.IsActive   = @IsActive)
      AND (@IsSellable IS NULL OR COALESCE(vs.BranchIsSellable, p.IsSellable) = @IsSellable);
END
GO

-- 2.2 cat.usp_Product_GetById (STRICT OrganizationId scope check -> 50006 Forbidden; branch effective pricing + codes)
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_Product_GetById
    @ProductId      UNIQUEIDENTIFIER,
    @OrganizationId UNIQUEIDENTIFIER = NULL,
    @BranchCode     VARCHAR(50)      = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @OwnerOrgId UNIQUEIDENTIFIER;
    SELECT @OwnerOrgId = OrganizationId FROM cat.Products WHERE ProductId = @ProductId;

    IF @OwnerOrgId IS NULL AND NOT EXISTS (SELECT 1 FROM cat.Products WHERE ProductId = @ProductId)
        RETURN; -- Service throws NotFoundException (404)

    IF @OrganizationId IS NOT NULL AND @OrganizationId <> '00000000-0000-0000-0000-000000000000'
       AND (@OwnerOrgId IS NULL OR @OwnerOrgId <> @OrganizationId)
        THROW 50006, N'Không có quyền truy cập sản phẩm thuộc tổ chức khác.', 1;

    DECLARE @CleanBranch VARCHAR(50) = NULLIF(UPPER(LTRIM(RTRIM(@BranchCode))), '');

    -- RS1: Product
    SELECT
        p.*,
        c.CategoryCode,
        c.CategoryName,
        c.DefaultVatRate,
        b.BrandCode,
        b.BrandName,
        u.UnitCode AS BaseUnitCode,
        u.UnitName AS BaseUnitName
    FROM cat.Products p
    LEFT JOIN cat.Categories c ON c.CategoryId = p.CategoryId
    LEFT JOIN cat.Brands b     ON b.BrandId    = p.BrandId
    LEFT JOIN cat.Units u      ON u.UnitId     = p.BaseUnitId
    WHERE p.ProductId = @ProductId;

    -- RS2: Variants + Org/Branch effective price & sellable
    SELECT
        pv.*,
        COALESCE(bc.SellingPrice, bp.Price, op.Price) AS CurrentPrice,
        COALESCE(bc.OriginalPrice, bp.OriginalPrice, op.OriginalPrice) AS OriginalPrice,
        COALESCE(bc.BuyPrice, bp.BuyPrice, op.BuyPrice) AS BuyPrice,
        op.Price AS OrgDefaultPrice,
        bc.SellingPrice AS BranchSellingPrice,
        bc.BuyPrice AS BranchBuyPrice,
        COALESCE(bc.IsSellable, pv.IsSellable) AS EffectiveIsSellable,
        ISNULL(bc.PricingMode, 'FIXED') AS PricingMode,
        bc.PricingFormulaId,
        bc.PriceScheduleItemCode,
        bc.PricingParamsJson,
        bc.WarehouseRef AS BranchWarehouseRef,
        COALESCE(bp.CreatedAt, op.CreatedAt) AS PriceUpdatedAt,
        vi.ImageUrl AS PrimaryImageUrl
    FROM cat.ProductVariants pv
    LEFT JOIN cat.BranchVariantCatalogs bc
           ON @CleanBranch IS NOT NULL
          AND bc.OrganizationId = @OwnerOrgId
          AND bc.BranchCode = @CleanBranch
          AND bc.ProductVariantId = pv.ProductVariantId
          AND bc.IsActive = 1
    OUTER APPLY (
        SELECT TOP 1 pr.Price, pr.OriginalPrice, pr.BuyPrice, pr.CreatedAt
        FROM cat.ProductVariantPricing pr
        WHERE pr.ProductVariantId = pv.ProductVariantId
          AND @CleanBranch IS NOT NULL
          AND pr.BranchCode = @CleanBranch
        ORDER BY pr.CreatedAt DESC
    ) bp
    OUTER APPLY (
        SELECT TOP 1 pr.Price, pr.OriginalPrice, pr.BuyPrice, pr.CreatedAt
        FROM cat.ProductVariantPricing pr
        WHERE pr.ProductVariantId = pv.ProductVariantId
          AND pr.BranchCode IS NULL
        ORDER BY pr.CreatedAt DESC
    ) op
    OUTER APPLY (
        SELECT TOP 1 pvi.ImageUrl
        FROM cat.ProductVariantImages pvi
        WHERE pvi.ProductVariantId = pv.ProductVariantId AND pvi.IsActive = 1
        ORDER BY pvi.DisplayOrder, pvi.CreatedAt
    ) vi
    WHERE pv.ProductId = @ProductId
    ORDER BY pv.VariantCode;

    -- RS3: UnitConversions
    SELECT
        c.ConversionId,
        c.FromUnitId,
        fu.UnitCode AS FromUnitCode,
        fu.UnitName AS FromUnitName,
        c.ToUnitId,
        tu.UnitCode AS ToUnitCode,
        tu.UnitName AS ToUnitName,
        c.MultiplyValue,
        c.Notes
    FROM cat.ProductUnitConversions c
    INNER JOIN cat.Units fu ON fu.UnitId = c.FromUnitId
    INNER JOIN cat.Units tu ON tu.UnitId = c.ToUnitId
    WHERE c.ProductId = @ProductId
      AND c.IsActive = 1;

    -- RS4: Images
    SELECT ProductImageId, ImageUrl, DisplayOrder, IsActive
    FROM cat.ProductImages
    WHERE ProductId = @ProductId AND IsActive = 1
    ORDER BY DisplayOrder, CreatedAt;

    -- RS5: Attributes
    SELECT
        a.AttributeId,
        a.AttributeCode,
        a.AttributeName,
        av.AttributeValueId,
        av.AttributeValue
    FROM cat.ProductAttributeMappings pam
    INNER JOIN cat.Attributes a       ON a.AttributeId       = pam.AttributeId
    INNER JOIN cat.AttributeValues av ON av.AttributeValueId = pam.AttributeValueId
    WHERE pam.ProductId = @ProductId
    ORDER BY a.AttributeCode;

    -- RS6: Code Assignments (scoped to org + optional branch)
    SELECT
        ca.CodeAssignmentId,
        ca.OrganizationId,
        ca.ScopeType,
        ca.BranchCode,
        ca.CodeType,
        ca.CodeValue,
        ca.TargetType,
        ca.ProductId,
        ca.ProductVariantId,
        ca.EffectiveFromUtc,
        ca.EffectiveToUtc,
        ca.Status,
        ca.OverridesOrgCode,
        ca.Reason,
        ca.CreatedBy,
        ca.CreatedAtUtc,
        ca.RetiredBy,
        ca.RetiredAtUtc
    FROM cat.CatalogCodeAssignments ca
    WHERE ca.ProductId = @ProductId
      AND (@OwnerOrgId IS NULL OR ca.OrganizationId = @OwnerOrgId)
      AND (@CleanBranch IS NULL OR ca.ScopeType = 'ORGANIZATION' OR ca.BranchCode = @CleanBranch)
    ORDER BY
        CASE WHEN ca.Status = 'ACTIVE' THEN 0 ELSE 1 END,
        CASE WHEN ca.ScopeType = 'BRANCH' THEN 0 ELSE 1 END,
        ca.EffectiveFromUtc DESC;

    -- RS7: Branch Variant Catalogs
    SELECT
        bc.BranchCatalogId,
        bc.OrganizationId,
        bc.BranchCode,
        bc.ProductId,
        bc.ProductVariantId,
        pv.VariantCode,
        pv.VariantName,
        bc.WarehouseRef,
        bc.IsSellable,
        bc.IsActive,
        bc.SellingPrice,
        bc.OriginalPrice,
        bc.BuyPrice,
        bc.PricingMode,
        bc.PricingFormulaId,
        bc.PriceScheduleItemCode,
        bc.PricingParamsJson,
        bc.UpdatedBy,
        bc.UpdatedAtUtc
    FROM cat.BranchVariantCatalogs bc
    INNER JOIN cat.ProductVariants pv ON pv.ProductVariantId = bc.ProductVariantId
    WHERE bc.ProductId = @ProductId
      AND (@OwnerOrgId IS NULL OR bc.OrganizationId = @OwnerOrgId)
      AND (@CleanBranch IS NULL OR bc.BranchCode = @CleanBranch)
    ORDER BY bc.BranchCode, pv.VariantCode;
END
GO

-- 2.3 cat.usp_Product_Create (org-scoped uniqueness via CatalogCodeAssignments — ALLOWS duplicate codes across different organizations!)
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_Product_Create
    @ProductId             UNIQUEIDENTIFIER,
    @OrganizationId        UNIQUEIDENTIFIER = NULL,
    @IndustryCode          VARCHAR(50)      = NULL,
    @ProductCode           VARCHAR(50),
    @ProductName           NVARCHAR(200),
    @ShortName             NVARCHAR(100)    = NULL,
    @CategoryId            UNIQUEIDENTIFIER,
    @BrandId               UNIQUEIDENTIFIER = NULL,
    @BaseUnitId            UNIQUEIDENTIFIER = NULL,
    @ProductType           VARCHAR(20)      = 'Simple',
    @Barcode               VARCHAR(50)      = NULL,
    @SKU                   VARCHAR(50)      = NULL,
    @ManufacturerPartNo    VARCHAR(100)     = NULL,
    @InventoryTrackingType VARCHAR(30)      = 'STANDARD',
    @WarrantyMonths        INT              = 12,
    @WarrantyType          VARCHAR(30)      = 'MANUFACTURER',
    @ReorderPoint          DECIMAL(18,3)    = 5,
    @SpecificationsJson    NVARCHAR(MAX)    = NULL,
    @Description           NVARCHAR(MAX)    = NULL,
    @IsSellable            BIT              = 1,
    @IsPurchasable         BIT              = 1,
    @HasVariant            BIT              = 0,
    @DefaultPrice          DECIMAL(18,2)    = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @CatOrgId UNIQUEIDENTIFIER, @CatInd VARCHAR(50);
    SELECT @CatOrgId = OrganizationId, @CatInd = IndustryCode
    FROM cat.Categories
    WHERE CategoryId = @CategoryId;

    IF NOT EXISTS (SELECT 1 FROM cat.Categories WHERE CategoryId = @CategoryId)
        THROW 50001, N'Danh mục sản phẩm (CategoryId) không tồn tại.', 1;

    IF @OrganizationId IS NOT NULL AND @OrganizationId <> '00000000-0000-0000-0000-000000000000'
       AND @CatOrgId IS NOT NULL AND @CatOrgId <> @OrganizationId
        THROW 50006, N'Danh mục sản phẩm (CategoryId) không thuộc tổ chức hiện hành.', 1;

    IF @BrandId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM cat.Brands WHERE BrandId = @BrandId)
        THROW 50001, N'Thương hiệu (BrandId) không tồn tại.', 1;

    IF @BaseUnitId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM cat.Units WHERE UnitId = @BaseUnitId)
        THROW 50001, N'Đơn vị tính gốc (BaseUnitId) không tồn tại.', 1;

    DECLARE @EffOrgId UNIQUEIDENTIFIER = COALESCE(NULLIF(@OrganizationId, '00000000-0000-0000-0000-000000000000'), @CatOrgId);
    IF @EffOrgId IS NULL
        THROW 50002, N'Bắt buộc xác định OrganizationId khi tạo sản phẩm.', 1;

    DECLARE @Code    VARCHAR(50) = UPPER(LTRIM(RTRIM(@ProductCode)));
    DECLARE @EffSku  VARCHAR(50) = UPPER(ISNULL(NULLIF(LTRIM(RTRIM(@SKU)), ''), @Code));
    DECLARE @EffBar  VARCHAR(50) = NULLIF(UPPER(LTRIM(RTRIM(@Barcode))), '');
    DECLARE @NowUtc  DATETIME2(3) = SYSUTCDATETIME();

    IF @DefaultPrice IS NOT NULL AND @DefaultPrice < 0
        THROW 50002, N'Giá bán mặc định không được âm.', 1;
    IF @WarrantyMonths < 0 OR @ReorderPoint < 0
        THROW 50002, N'Thời hạn bảo hành và mức tồn kho tối thiểu không được âm.', 1;

    DECLARE @EffInd VARCHAR(50) = COALESCE(NULLIF(UPPER(LTRIM(RTRIM(@IndustryCode))), ''), @CatInd);
    DECLARE @Track  VARCHAR(30) = UPPER(ISNULL(NULLIF(LTRIM(RTRIM(@InventoryTrackingType)), ''), 'STANDARD'));
    DECLARE @WType  VARCHAR(30) = UPPER(ISNULL(NULLIF(LTRIM(RTRIM(@WarrantyType)), ''), 'MANUFACTURER'));

    BEGIN TRAN;

    -- Kiểm tra trùng mã TRONG CÙNG TỔ CHỨC (cho phép trùng mã giữa các tổ chức khác nhau & cho phép dùng lại mã đã kết thúc hiệu lực!)
    IF EXISTS (
        SELECT 1 FROM cat.CatalogCodeAssignments WITH (UPDLOCK, HOLDLOCK)
        WHERE OrganizationId = @EffOrgId
          AND ScopeType = 'ORGANIZATION'
          AND Status = 'ACTIVE'
          AND EffectiveFromUtc <= @NowUtc
          AND (EffectiveToUtc IS NULL OR EffectiveToUtc > @NowUtc)
          AND CodeValue = @Code
    )
    BEGIN
        ROLLBACK TRAN;
        THROW 50003, N'Mã sản phẩm (ProductCode) đang hiệu lực cho một mặt hàng khác trong tổ chức này.', 1;
    END

    IF @EffSku <> @Code AND EXISTS (
        SELECT 1 FROM cat.CatalogCodeAssignments WITH (UPDLOCK, HOLDLOCK)
        WHERE OrganizationId = @EffOrgId
          AND ScopeType = 'ORGANIZATION'
          AND Status = 'ACTIVE'
          AND EffectiveFromUtc <= @NowUtc
          AND (EffectiveToUtc IS NULL OR EffectiveToUtc > @NowUtc)
          AND CodeValue = @EffSku
    )
    BEGIN
        ROLLBACK TRAN;
        THROW 50003, N'Mã SKU đang hiệu lực cho một mặt hàng khác trong tổ chức này.', 1;
    END

    IF @EffBar IS NOT NULL AND @EffBar <> @Code AND @EffBar <> @EffSku AND EXISTS (
        SELECT 1 FROM cat.CatalogCodeAssignments WITH (UPDLOCK, HOLDLOCK)
        WHERE OrganizationId = @EffOrgId
          AND ScopeType = 'ORGANIZATION'
          AND Status = 'ACTIVE'
          AND EffectiveFromUtc <= @NowUtc
          AND (EffectiveToUtc IS NULL OR EffectiveToUtc > @NowUtc)
          AND CodeValue = @EffBar
    )
    BEGIN
        ROLLBACK TRAN;
        THROW 50003, N'Mã Barcode đang hiệu lực cho một mặt hàng khác trong tổ chức này.', 1;
    END

    INSERT INTO cat.Products
    (
        ProductId, OrganizationId, IndustryCode, ProductCode, ProductName, ShortName, CategoryId, BrandId, BaseUnitId,
        ProductType, Barcode, SKU, ManufacturerPartNo, InventoryTrackingType, WarrantyMonths, WarrantyType,
        ReorderPoint, SpecificationsJson, Description, IsActive, IsSellable, IsPurchasable, HasVariant, SearchNormalized
    )
    VALUES
    (
        @ProductId, @EffOrgId, @EffInd, @Code, LTRIM(RTRIM(@ProductName)), @ShortName, @CategoryId, @BrandId, @BaseUnitId,
        ISNULL(NULLIF(LTRIM(RTRIM(@ProductType)), ''), 'Simple'), @EffBar, @EffSku,
        NULLIF(LTRIM(RTRIM(@ManufacturerPartNo)), ''), @Track, ISNULL(@WarrantyMonths, 0), @WType,
        ISNULL(@ReorderPoint, 0), @SpecificationsJson, @Description,
        1, @IsSellable, @IsPurchasable, @HasVariant,
        CASE WHEN OBJECT_ID('cat.fn_NormalizeVietnamese', 'FN') IS NOT NULL
             THEN cat.fn_NormalizeVietnamese(CONCAT(@Code, N' ', @ProductName, N' ', @EffSku, N' ', ISNULL(@EffBar, ''), N' ', ISNULL(@ManufacturerPartNo, '')))
             ELSE LOWER(CONCAT(@Code, N' ', @ProductName))
        END
    );

    -- Register org-scoped PRODUCT_CODE
    INSERT INTO cat.CatalogCodeAssignments
        (CodeAssignmentId, OrganizationId, ScopeType, BranchCode, CodeType, CodeValue, TargetType, ProductId, ProductVariantId, EffectiveFromUtc, Status, CreatedBy)
    VALUES
        (NEWID(), @EffOrgId, 'ORGANIZATION', NULL, 'PRODUCT_CODE', @Code, 'PRODUCT', @ProductId, NULL, @NowUtc, 'ACTIVE', 'product-create');

    DECLARE @DefaultVariantId UNIQUEIDENTIFIER = NULL;
    IF @HasVariant = 0
    BEGIN
        SET @DefaultVariantId = NEWID();
        INSERT INTO cat.ProductVariants
        (
            ProductVariantId, ProductId, VariantCode, VariantName, Barcode, SKU,
            Description, IsActive, IsSellable, IsPurchasable
        )
        VALUES
        (
            @DefaultVariantId, @ProductId, @Code, LTRIM(RTRIM(@ProductName)),
            @EffBar, @EffSku, @Description, 1, @IsSellable, @IsPurchasable
        );

        -- Register org-scoped SKU & BARCODE for default variant
        INSERT INTO cat.CatalogCodeAssignments
            (CodeAssignmentId, OrganizationId, ScopeType, BranchCode, CodeType, CodeValue, TargetType, ProductId, ProductVariantId, EffectiveFromUtc, Status, CreatedBy)
        VALUES
            (NEWID(), @EffOrgId, 'ORGANIZATION', NULL, 'SKU', @EffSku, 'VARIANT', @ProductId, @DefaultVariantId, @NowUtc, 'ACTIVE', 'product-create');

        IF @EffBar IS NOT NULL
        BEGIN
            INSERT INTO cat.CatalogCodeAssignments
                (CodeAssignmentId, OrganizationId, ScopeType, BranchCode, CodeType, CodeValue, TargetType, ProductId, ProductVariantId, EffectiveFromUtc, Status, CreatedBy)
            VALUES
                (NEWID(), @EffOrgId, 'ORGANIZATION', NULL, 'BARCODE', @EffBar, 'VARIANT', @ProductId, @DefaultVariantId, @NowUtc, 'ACTIVE', 'product-create');
        END

        IF @DefaultPrice IS NOT NULL
        BEGIN
            INSERT INTO cat.ProductVariantPricing (ProductVariantPricingId, ProductVariantId, OrganizationId, BranchCode, Price)
            VALUES (NEWID(), @DefaultVariantId, @EffOrgId, NULL, @DefaultPrice);
        END
    END
    ELSE
    BEGIN
        -- For multi-variant product without default variant, register product-level SKU/BARCODE if distinct
        IF @EffSku IS NOT NULL
        BEGIN
            INSERT INTO cat.CatalogCodeAssignments
                (CodeAssignmentId, OrganizationId, ScopeType, BranchCode, CodeType, CodeValue, TargetType, ProductId, ProductVariantId, EffectiveFromUtc, Status, CreatedBy)
            VALUES
                (NEWID(), @EffOrgId, 'ORGANIZATION', NULL, 'SKU', @EffSku, 'PRODUCT', @ProductId, NULL, @NowUtc, 'ACTIVE', 'product-create');
        END
        IF @EffBar IS NOT NULL
        BEGIN
            INSERT INTO cat.CatalogCodeAssignments
                (CodeAssignmentId, OrganizationId, ScopeType, BranchCode, CodeType, CodeValue, TargetType, ProductId, ProductVariantId, EffectiveFromUtc, Status, CreatedBy)
            VALUES
                (NEWID(), @EffOrgId, 'ORGANIZATION', NULL, 'BARCODE', @EffBar, 'PRODUCT', @ProductId, NULL, @NowUtc, 'ACTIVE', 'product-create');
        END
    END

    COMMIT TRAN;

    SELECT @ProductId AS ProductId, @DefaultVariantId AS DefaultVariantId;
END
GO

-- 2.4 cat.usp_Product_Update (enforces OrganizationId scope -> 50006 Forbidden)
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_Product_Update
    @ProductId             UNIQUEIDENTIFIER,
    @OrganizationId        UNIQUEIDENTIFIER = NULL,
    @ProductName           NVARCHAR(200),
    @ShortName             NVARCHAR(100)    = NULL,
    @CategoryId            UNIQUEIDENTIFIER,
    @BrandId               UNIQUEIDENTIFIER = NULL,
    @BaseUnitId            UNIQUEIDENTIFIER = NULL,
    @Barcode               VARCHAR(50)      = NULL,
    @SKU                   VARCHAR(50)      = NULL,
    @ManufacturerPartNo    VARCHAR(100)     = NULL,
    @InventoryTrackingType VARCHAR(30)      = 'STANDARD',
    @WarrantyMonths        INT              = 12,
    @WarrantyType          VARCHAR(30)      = 'MANUFACTURER',
    @ReorderPoint          DECIMAL(18,3)    = 5,
    @SpecificationsJson    NVARCHAR(MAX)    = NULL,
    @Description           NVARCHAR(MAX)    = NULL,
    @IsActive              BIT              = 1,
    @IsSellable            BIT              = 1,
    @IsPurchasable         BIT              = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @OwnerOrgId UNIQUEIDENTIFIER, @ProdCode VARCHAR(50);
    SELECT @OwnerOrgId = OrganizationId, @ProdCode = ProductCode FROM cat.Products WHERE ProductId = @ProductId;

    IF @ProdCode IS NULL
        THROW 50001, N'Không tìm thấy sản phẩm cần cập nhật.', 1;

    IF @OrganizationId IS NOT NULL AND @OrganizationId <> '00000000-0000-0000-0000-000000000000'
       AND (@OwnerOrgId IS NULL OR @OwnerOrgId <> @OrganizationId)
        THROW 50006, N'Không có quyền cập nhật sản phẩm thuộc tổ chức khác.', 1;

    DECLARE @CatOrgId UNIQUEIDENTIFIER;
    SELECT @CatOrgId = OrganizationId FROM cat.Categories WHERE CategoryId = @CategoryId;
    IF NOT EXISTS (SELECT 1 FROM cat.Categories WHERE CategoryId = @CategoryId)
        THROW 50001, N'Danh mục sản phẩm (CategoryId) không tồn tại.', 1;
    IF @OwnerOrgId IS NOT NULL AND @CatOrgId IS NOT NULL AND @CatOrgId <> @OwnerOrgId
        THROW 50006, N'Danh mục sản phẩm (CategoryId) không thuộc tổ chức của sản phẩm.', 1;

    IF @WarrantyMonths < 0 OR @ReorderPoint < 0
        THROW 50002, N'Thời hạn bảo hành và mức tồn kho tối thiểu không được âm.', 1;

    DECLARE @Track  VARCHAR(30) = UPPER(ISNULL(NULLIF(LTRIM(RTRIM(@InventoryTrackingType)), ''), 'STANDARD'));
    DECLARE @WType  VARCHAR(30) = UPPER(ISNULL(NULLIF(LTRIM(RTRIM(@WarrantyType)), ''), 'MANUFACTURER'));
    DECLARE @EffSku VARCHAR(50) = NULLIF(UPPER(LTRIM(RTRIM(@SKU))), '');
    DECLARE @EffBar VARCHAR(50) = NULLIF(UPPER(LTRIM(RTRIM(@Barcode))), '');

    UPDATE cat.Products
    SET ProductName           = LTRIM(RTRIM(@ProductName)),
        ShortName             = @ShortName,
        CategoryId            = @CategoryId,
        BrandId               = @BrandId,
        BaseUnitId            = @BaseUnitId,
        Barcode               = @EffBar,
        SKU                   = COALESCE(@EffSku, SKU),
        ManufacturerPartNo    = NULLIF(LTRIM(RTRIM(@ManufacturerPartNo)), ''),
        InventoryTrackingType = @Track,
        WarrantyMonths        = ISNULL(@WarrantyMonths, 0),
        WarrantyType          = @WType,
        ReorderPoint          = ISNULL(@ReorderPoint, 0),
        SpecificationsJson    = @SpecificationsJson,
        Description           = @Description,
        IsActive              = @IsActive,
        IsSellable            = @IsSellable,
        IsPurchasable         = @IsPurchasable,
        SearchNormalized      = CASE WHEN OBJECT_ID('cat.fn_NormalizeVietnamese', 'FN') IS NOT NULL
                                     THEN cat.fn_NormalizeVietnamese(CONCAT(ProductCode, N' ', @ProductName, N' ', ISNULL(@EffSku, ProductCode), N' ', ISNULL(@EffBar, ''), N' ', ISNULL(@ManufacturerPartNo, '')))
                                     ELSE LOWER(CONCAT(ProductCode, N' ', @ProductName))
                                END,
        UpdatedAt             = SYSUTCDATETIME()
    WHERE ProductId = @ProductId;
END
GO

-- 2.5 cat.usp_Product_Deactivate (enforces OrganizationId scope + retires active codes)
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_Product_Deactivate
    @ProductId      UNIQUEIDENTIFIER,
    @OrganizationId UNIQUEIDENTIFIER = NULL,
    @Actor          VARCHAR(100)     = 'system'
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @OwnerOrgId UNIQUEIDENTIFIER;
    SELECT @OwnerOrgId = OrganizationId FROM cat.Products WHERE ProductId = @ProductId;

    IF NOT EXISTS (SELECT 1 FROM cat.Products WHERE ProductId = @ProductId)
        THROW 50001, N'Không tìm thấy sản phẩm.', 1;

    IF @OrganizationId IS NOT NULL AND @OrganizationId <> '00000000-0000-0000-0000-000000000000'
       AND (@OwnerOrgId IS NULL OR @OwnerOrgId <> @OrganizationId)
        THROW 50006, N'Không có quyền ngừng kinh doanh sản phẩm thuộc tổ chức khác.', 1;

    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();

    BEGIN TRAN;

    UPDATE cat.Products
    SET IsActive = 0, IsSellable = 0, UpdatedAt = @NowUtc
    WHERE ProductId = @ProductId;

    UPDATE cat.ProductVariants
    SET IsActive = 0, IsSellable = 0, UpdatedAt = @NowUtc
    WHERE ProductId = @ProductId;

    UPDATE cat.BranchVariantCatalogs
    SET IsActive = 0, IsSellable = 0, UpdatedAtUtc = @NowUtc, UpdatedBy = @Actor
    WHERE ProductId = @ProductId;

    UPDATE cat.CatalogCodeAssignments
    SET Status = 'RETIRED',
        EffectiveToUtc = CASE WHEN EffectiveToUtc IS NULL OR EffectiveToUtc > @NowUtc THEN @NowUtc ELSE EffectiveToUtc END,
        RetiredBy = @Actor,
        RetiredAtUtc = @NowUtc,
        Reason = COALESCE(Reason + N' | ', N'') + N'Sản phẩm ngừng kinh doanh'
    WHERE ProductId = @ProductId AND Status = 'ACTIVE';

    COMMIT TRAN;
END
GO

-- 2.6 cat.usp_Variant_Create (enforces OrganizationId scope + org-scoped code uniqueness + registers SKU/Barcode)
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_Variant_Create
    @ProductVariantId UNIQUEIDENTIFIER,
    @ProductId        UNIQUEIDENTIFIER,
    @OrganizationId   UNIQUEIDENTIFIER = NULL,
    @VariantCode      VARCHAR(50),
    @VariantName      NVARCHAR(200),
    @Barcode          VARCHAR(50)   = NULL,
    @SKU              VARCHAR(50)   = NULL,
    @Description      NVARCHAR(MAX) = NULL,
    @Price            DECIMAL(18,2) = NULL,
    @BuyPrice         DECIMAL(18,2) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @OwnerOrgId UNIQUEIDENTIFIER;
    SELECT @OwnerOrgId = OrganizationId FROM cat.Products WHERE ProductId = @ProductId;

    IF NOT EXISTS (SELECT 1 FROM cat.Products WHERE ProductId = @ProductId)
        THROW 50001, N'Không tìm thấy sản phẩm gốc.', 1;

    IF @OrganizationId IS NOT NULL AND @OrganizationId <> '00000000-0000-0000-0000-000000000000'
       AND (@OwnerOrgId IS NULL OR @OwnerOrgId <> @OrganizationId)
        THROW 50006, N'Không có quyền tạo biến thể cho sản phẩm thuộc tổ chức khác.', 1;

    DECLARE @Code   VARCHAR(50)  = UPPER(LTRIM(RTRIM(@VariantCode)));
    DECLARE @EffSku VARCHAR(50)  = UPPER(ISNULL(NULLIF(LTRIM(RTRIM(@SKU)), ''), @Code));
    DECLARE @EffBar VARCHAR(50)  = NULLIF(UPPER(LTRIM(RTRIM(@Barcode))), '');
    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();

    IF @Price IS NOT NULL AND @Price < 0
        THROW 50002, N'Giá bán biến thể không được âm.', 1;
    IF @BuyPrice IS NOT NULL AND @BuyPrice < 0
        THROW 50002, N'Giá thu mua biến thể không được âm.', 1;

    BEGIN TRAN;

    -- Org-scoped uniqueness check (cho phép trùng VariantCode/SKU/Barcode giữa các tổ chức khác nhau)
    IF @OwnerOrgId IS NOT NULL AND EXISTS (
        SELECT 1 FROM cat.CatalogCodeAssignments WITH (UPDLOCK, HOLDLOCK)
        WHERE OrganizationId = @OwnerOrgId
          AND ScopeType = 'ORGANIZATION'
          AND Status = 'ACTIVE'
          AND EffectiveFromUtc <= @NowUtc
          AND (EffectiveToUtc IS NULL OR EffectiveToUtc > @NowUtc)
          AND CodeValue = @EffSku
          AND NOT (TargetType = 'PRODUCT' AND ProductId = @ProductId)
    )
    BEGIN
        ROLLBACK TRAN;
        THROW 50003, N'Mã biến thể / SKU đang có hiệu lực cho mặt hàng khác trong tổ chức này.', 1;
    END

    IF @OwnerOrgId IS NOT NULL AND @EffBar IS NOT NULL AND EXISTS (
        SELECT 1 FROM cat.CatalogCodeAssignments WITH (UPDLOCK, HOLDLOCK)
        WHERE OrganizationId = @OwnerOrgId
          AND ScopeType = 'ORGANIZATION'
          AND Status = 'ACTIVE'
          AND EffectiveFromUtc <= @NowUtc
          AND (EffectiveToUtc IS NULL OR EffectiveToUtc > @NowUtc)
          AND CodeValue = @EffBar
          AND NOT (TargetType = 'PRODUCT' AND ProductId = @ProductId)
    )
    BEGIN
        ROLLBACK TRAN;
        THROW 50003, N'Mã Barcode biến thể đang có hiệu lực cho mặt hàng khác trong tổ chức này.', 1;
    END

    INSERT INTO cat.ProductVariants
    (
        ProductVariantId, ProductId, VariantCode, VariantName, Barcode, SKU,
        Description, IsActive, IsSellable, IsPurchasable
    )
    VALUES
    (
        @ProductVariantId, @ProductId, @Code, LTRIM(RTRIM(@VariantName)),
        @EffBar, @EffSku, @Description, 1, 1, 1
    );

    UPDATE cat.Products
    SET HasVariant = CASE WHEN (SELECT COUNT(*) FROM cat.ProductVariants WHERE ProductId = @ProductId AND IsActive = 1) > 1 THEN 1 ELSE HasVariant END,
        ProductType = CASE WHEN (SELECT COUNT(*) FROM cat.ProductVariants WHERE ProductId = @ProductId AND IsActive = 1) > 1 THEN 'Variant' ELSE ProductType END,
        UpdatedAt = @NowUtc
    WHERE ProductId = @ProductId;

    IF @OwnerOrgId IS NOT NULL
    BEGIN
        IF NOT EXISTS (
            SELECT 1 FROM cat.CatalogCodeAssignments
            WHERE OrganizationId = @OwnerOrgId AND ScopeType = 'ORGANIZATION'
              AND CodeType = 'SKU' AND CodeValue = @EffSku AND Status = 'ACTIVE' AND EffectiveToUtc IS NULL
        )
        BEGIN
            INSERT INTO cat.CatalogCodeAssignments
                (CodeAssignmentId, OrganizationId, ScopeType, BranchCode, CodeType, CodeValue, TargetType, ProductId, ProductVariantId, EffectiveFromUtc, Status, CreatedBy)
            VALUES
                (NEWID(), @OwnerOrgId, 'ORGANIZATION', NULL, 'SKU', @EffSku, 'VARIANT', @ProductId, @ProductVariantId, @NowUtc, 'ACTIVE', 'variant-create');
        END

        IF @EffBar IS NOT NULL AND NOT EXISTS (
            SELECT 1 FROM cat.CatalogCodeAssignments
            WHERE OrganizationId = @OwnerOrgId AND ScopeType = 'ORGANIZATION'
              AND CodeType = 'BARCODE' AND CodeValue = @EffBar AND Status = 'ACTIVE' AND EffectiveToUtc IS NULL
        )
        BEGIN
            INSERT INTO cat.CatalogCodeAssignments
                (CodeAssignmentId, OrganizationId, ScopeType, BranchCode, CodeType, CodeValue, TargetType, ProductId, ProductVariantId, EffectiveFromUtc, Status, CreatedBy)
            VALUES
                (NEWID(), @OwnerOrgId, 'ORGANIZATION', NULL, 'BARCODE', @EffBar, 'VARIANT', @ProductId, @ProductVariantId, @NowUtc, 'ACTIVE', 'variant-create');
        END
    END

    IF @Price IS NOT NULL OR @BuyPrice IS NOT NULL
    BEGIN
        INSERT INTO cat.ProductVariantPricing (ProductVariantPricingId, ProductVariantId, OrganizationId, BranchCode, Price, BuyPrice)
        VALUES (NEWID(), @ProductVariantId, @OwnerOrgId, NULL, ISNULL(@Price, 0), @BuyPrice);
    END

    COMMIT TRAN;

    SELECT @ProductVariantId AS ProductVariantId;
END
GO

-- 2.7 cat.usp_Variant_SetPrice (enforces OrganizationId scope + supports org or branch price & buyPrice)
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_Variant_SetPrice
    @ProductVariantId UNIQUEIDENTIFIER,
    @Price            DECIMAL(18,2),
    @OrganizationId   UNIQUEIDENTIFIER = NULL,
    @BranchCode       VARCHAR(50)      = NULL,
    @BuyPrice         DECIMAL(18,2)    = NULL,
    @OriginalPrice    DECIMAL(18,2)    = NULL,
    @Actor            VARCHAR(100)     = 'system'
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Price < 0 OR (@BuyPrice IS NOT NULL AND @BuyPrice < 0) OR (@OriginalPrice IS NOT NULL AND @OriginalPrice < 0)
        THROW 50002, N'Giá bán và giá thu mua không được âm.', 1;

    DECLARE @OwnerOrgId UNIQUEIDENTIFIER, @ProdId UNIQUEIDENTIFIER;
    SELECT @OwnerOrgId = p.OrganizationId, @ProdId = p.ProductId
    FROM cat.ProductVariants pv
    INNER JOIN cat.Products p ON p.ProductId = pv.ProductId
    WHERE pv.ProductVariantId = @ProductVariantId;

    IF @ProdId IS NULL
        THROW 50001, N'Không tìm thấy biến thể sản phẩm.', 1;

    IF @OrganizationId IS NOT NULL AND @OrganizationId <> '00000000-0000-0000-0000-000000000000'
       AND (@OwnerOrgId IS NULL OR @OwnerOrgId <> @OrganizationId)
        THROW 50006, N'Không có quyền cập nhật giá biến thể thuộc tổ chức khác.', 1;

    DECLARE @CleanBranch VARCHAR(50) = NULLIF(UPPER(LTRIM(RTRIM(@BranchCode))), '');
    DECLARE @PricingId   UNIQUEIDENTIFIER = NEWID();

    BEGIN TRAN;

    INSERT INTO cat.ProductVariantPricing
        (ProductVariantPricingId, ProductVariantId, OrganizationId, BranchCode, Price, OriginalPrice, BuyPrice)
    VALUES
        (@PricingId, @ProductVariantId, @OwnerOrgId, @CleanBranch, @Price, @OriginalPrice, @BuyPrice);

    IF @CleanBranch IS NOT NULL AND @OwnerOrgId IS NOT NULL
    BEGIN
        IF EXISTS (
            SELECT 1 FROM cat.BranchVariantCatalogs WITH (UPDLOCK, HOLDLOCK)
            WHERE OrganizationId = @OwnerOrgId AND BranchCode = @CleanBranch AND ProductVariantId = @ProductVariantId
        )
        BEGIN
            UPDATE cat.BranchVariantCatalogs
            SET SellingPrice  = @Price,
                OriginalPrice = COALESCE(@OriginalPrice, OriginalPrice),
                BuyPrice      = COALESCE(@BuyPrice, BuyPrice),
                UpdatedBy     = @Actor,
                UpdatedAtUtc  = SYSUTCDATETIME()
            WHERE OrganizationId = @OwnerOrgId AND BranchCode = @CleanBranch AND ProductVariantId = @ProductVariantId;
        END
        ELSE
        BEGIN
            INSERT INTO cat.BranchVariantCatalogs
                (BranchCatalogId, OrganizationId, BranchCode, ProductId, ProductVariantId, SellingPrice, OriginalPrice, BuyPrice, IsSellable, IsActive, PricingMode, UpdatedBy)
            VALUES
                (NEWID(), @OwnerOrgId, @CleanBranch, @ProdId, @ProductVariantId, @Price, @OriginalPrice, @BuyPrice, 1, 1, 'FIXED', @Actor);
        END
    END

    COMMIT TRAN;

    SELECT
        @PricingId AS ProductVariantPricingId,
        @ProductVariantId AS ProductVariantId,
        @CleanBranch AS BranchCode,
        @Price AS Price,
        @BuyPrice AS BuyPrice,
        @OriginalPrice AS OriginalPrice;
END
GO

-- 2.8 cat.usp_Variant_GetPriceHistory (enforces OrganizationId scope + optional BranchCode filter)
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_Variant_GetPriceHistory
    @ProductVariantId UNIQUEIDENTIFIER,
    @OrganizationId   UNIQUEIDENTIFIER = NULL,
    @BranchCode       VARCHAR(50)      = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @OwnerOrgId UNIQUEIDENTIFIER, @ProdId UNIQUEIDENTIFIER;
    SELECT @OwnerOrgId = p.OrganizationId, @ProdId = p.ProductId
    FROM cat.ProductVariants pv
    INNER JOIN cat.Products p ON p.ProductId = pv.ProductId
    WHERE pv.ProductVariantId = @ProductVariantId;

    IF @ProdId IS NULL
        THROW 50001, N'Không tìm thấy biến thể sản phẩm.', 1;

    IF @OrganizationId IS NOT NULL AND @OrganizationId <> '00000000-0000-0000-0000-000000000000'
       AND (@OwnerOrgId IS NULL OR @OwnerOrgId <> @OrganizationId)
        THROW 50006, N'Không có quyền xem lịch sử giá của tổ chức khác.', 1;

    DECLARE @CleanBranch VARCHAR(50) = NULLIF(UPPER(LTRIM(RTRIM(@BranchCode))), '');

    SELECT ProductVariantPricingId, ProductVariantId, OrganizationId, BranchCode, Price, OriginalPrice, BuyPrice, CreatedAt
    FROM cat.ProductVariantPricing
    WHERE ProductVariantId = @ProductVariantId
      AND (@CleanBranch IS NULL OR BranchCode = @CleanBranch OR BranchCode IS NULL)
    ORDER BY CreatedAt DESC;
END
GO

-- 2.9 Unit Conversions (enforces OrganizationId scope)
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_UnitConversion_GetByProduct
    @ProductId      UNIQUEIDENTIFIER,
    @OrganizationId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @OwnerOrgId UNIQUEIDENTIFIER;
    SELECT @OwnerOrgId = OrganizationId FROM cat.Products WHERE ProductId = @ProductId;

    IF NOT EXISTS (SELECT 1 FROM cat.Products WHERE ProductId = @ProductId)
        THROW 50001, N'Không tìm thấy sản phẩm.', 1;

    IF @OrganizationId IS NOT NULL AND @OrganizationId <> '00000000-0000-0000-0000-000000000000'
       AND (@OwnerOrgId IS NULL OR @OwnerOrgId <> @OrganizationId)
        THROW 50006, N'Không có quyền truy cập quy đổi đơn vị của sản phẩm thuộc tổ chức khác.', 1;

    SELECT
        c.ConversionId,
        c.ProductId,
        c.FromUnitId,
        fu.UnitCode AS FromUnitCode,
        fu.UnitName AS FromUnitName,
        c.ToUnitId,
        tu.UnitCode AS ToUnitCode,
        tu.UnitName AS ToUnitName,
        c.MultiplyValue,
        c.Notes
    FROM cat.ProductUnitConversions c
    INNER JOIN cat.Units fu ON fu.UnitId = c.FromUnitId
    INNER JOIN cat.Units tu ON tu.UnitId = c.ToUnitId
    WHERE c.ProductId = @ProductId
      AND c.IsActive = 1;
END
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_UnitConversion_Upsert
    @ProductId      UNIQUEIDENTIFIER,
    @FromUnitId     UNIQUEIDENTIFIER,
    @ToUnitId       UNIQUEIDENTIFIER,
    @MultiplyValue  DECIMAL(18,6),
    @Notes          NVARCHAR(500)    = NULL,
    @OrganizationId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @FromUnitId = @ToUnitId
        THROW 50002, N'Đơn vị nguồn (FromUnitId) và đơn vị đích (ToUnitId) phải khác nhau.', 1;

    IF @MultiplyValue <= 0
        THROW 50002, N'Hệ số quy đổi (MultiplyValue) phải lớn hơn 0.', 1;

    DECLARE @OwnerOrgId UNIQUEIDENTIFIER;
    SELECT @OwnerOrgId = OrganizationId FROM cat.Products WHERE ProductId = @ProductId;

    IF NOT EXISTS (SELECT 1 FROM cat.Products WHERE ProductId = @ProductId)
        THROW 50001, N'Không tìm thấy sản phẩm.', 1;

    IF @OrganizationId IS NOT NULL AND @OrganizationId <> '00000000-0000-0000-0000-000000000000'
       AND (@OwnerOrgId IS NULL OR @OwnerOrgId <> @OrganizationId)
        THROW 50006, N'Không có quyền cập nhật quy đổi đơn vị của sản phẩm thuộc tổ chức khác.', 1;

    IF NOT EXISTS (SELECT 1 FROM cat.Units WHERE UnitId = @FromUnitId)
       OR NOT EXISTS (SELECT 1 FROM cat.Units WHERE UnitId = @ToUnitId)
        THROW 50001, N'Đơn vị tính không tồn tại.', 1;

    DECLARE @ConversionId UNIQUEIDENTIFIER;
    SELECT @ConversionId = ConversionId
    FROM cat.ProductUnitConversions
    WHERE ProductId = @ProductId AND FromUnitId = @FromUnitId AND ToUnitId = @ToUnitId;

    IF @ConversionId IS NULL
    BEGIN
        SET @ConversionId = NEWID();
        INSERT INTO cat.ProductUnitConversions (ConversionId, ProductId, FromUnitId, ToUnitId, MultiplyValue, IsActive, Notes)
        VALUES (@ConversionId, @ProductId, @FromUnitId, @ToUnitId, @MultiplyValue, 1, @Notes);
    END
    ELSE
    BEGIN
        UPDATE cat.ProductUnitConversions
        SET MultiplyValue = @MultiplyValue,
            IsActive      = 1,
            Notes         = @Notes,
            UpdatedAt     = SYSUTCDATETIME()
        WHERE ConversionId = @ConversionId;
    END

    SELECT @ConversionId AS ConversionId;
END
GO

-- 2.10 Product Images SPs (enforces OrganizationId scope -> 50006 Forbidden)
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_ProductImage_GetByProduct
    @ProductId      UNIQUEIDENTIFIER,
    @OrganizationId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @OwnerOrgId UNIQUEIDENTIFIER;
    SELECT @OwnerOrgId = OrganizationId FROM cat.Products WHERE ProductId = @ProductId;

    IF NOT EXISTS (SELECT 1 FROM cat.Products WHERE ProductId = @ProductId)
        THROW 50001, N'Không tìm thấy sản phẩm.', 1;

    IF @OrganizationId IS NOT NULL AND @OrganizationId <> '00000000-0000-0000-0000-000000000000'
       AND (@OwnerOrgId IS NULL OR @OwnerOrgId <> @OrganizationId)
        THROW 50006, N'Không có quyền xem hình ảnh của sản phẩm thuộc tổ chức khác.', 1;

    SELECT ProductImageId, ProductId, ImageUrl, DisplayOrder, IsActive, CreatedAt, UpdatedAt
    FROM cat.ProductImages
    WHERE ProductId = @ProductId AND IsActive = 1
    ORDER BY DisplayOrder ASC, CreatedAt ASC;
END
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_ProductImage_Add
    @ProductImageId UNIQUEIDENTIFIER,
    @ProductId      UNIQUEIDENTIFIER,
    @ImageUrl       VARCHAR(500),
    @DisplayOrder   INT = NULL,
    @SetAsPrimary   BIT = 0,
    @OrganizationId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NULLIF(LTRIM(RTRIM(@ImageUrl)), '') IS NULL
        THROW 50002, N'URL hình ảnh sản phẩm không được để trống.', 1;

    DECLARE @OwnerOrgId UNIQUEIDENTIFIER;
    SELECT @OwnerOrgId = OrganizationId FROM cat.Products WHERE ProductId = @ProductId;

    IF NOT EXISTS (SELECT 1 FROM cat.Products WHERE ProductId = @ProductId)
        THROW 50001, N'Không tìm thấy sản phẩm để thêm hình ảnh.', 1;

    IF @OrganizationId IS NOT NULL AND @OrganizationId <> '00000000-0000-0000-0000-000000000000'
       AND (@OwnerOrgId IS NULL OR @OwnerOrgId <> @OrganizationId)
        THROW 50006, N'Không có quyền thêm hình ảnh cho sản phẩm thuộc tổ chức khác.', 1;

    BEGIN TRAN;
    DECLARE @TargetOrder INT;
    IF @SetAsPrimary = 1
    BEGIN
        UPDATE cat.ProductImages WITH (UPDLOCK, HOLDLOCK)
        SET DisplayOrder = DisplayOrder + 1,
            UpdatedAt = SYSUTCDATETIME()
        WHERE ProductId = @ProductId AND IsActive = 1;
        SET @TargetOrder = 0;
    END
    ELSE IF @DisplayOrder IS NOT NULL AND @DisplayOrder >= 0
    BEGIN
        SET @TargetOrder = @DisplayOrder;
    END
    ELSE
    BEGIN
        SELECT @TargetOrder = ISNULL(MAX(DisplayOrder), -1) + 1
        FROM cat.ProductImages WITH (UPDLOCK, HOLDLOCK)
        WHERE ProductId = @ProductId AND IsActive = 1;
    END

    INSERT INTO cat.ProductImages (ProductImageId, ProductId, ImageUrl, DisplayOrder, IsActive, CreatedAt, UpdatedAt)
    VALUES (@ProductImageId, @ProductId, LTRIM(RTRIM(@ImageUrl)), @TargetOrder, 1, SYSUTCDATETIME(), SYSUTCDATETIME());

    COMMIT TRAN;

    SELECT ProductImageId, ProductId, ImageUrl, DisplayOrder, IsActive, CreatedAt, UpdatedAt
    FROM cat.ProductImages
    WHERE ProductImageId = @ProductImageId;
END
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_ProductImage_Reorder
    @ProductId      UNIQUEIDENTIFIER,
    @OrderedIdsJson NVARCHAR(MAX),
    @OrganizationId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @OwnerOrgId UNIQUEIDENTIFIER;
    SELECT @OwnerOrgId = OrganizationId FROM cat.Products WHERE ProductId = @ProductId;

    IF NOT EXISTS (SELECT 1 FROM cat.Products WHERE ProductId = @ProductId)
        THROW 50001, N'Không tìm thấy sản phẩm để sắp xếp hình ảnh.', 1;

    IF @OrganizationId IS NOT NULL AND @OrganizationId <> '00000000-0000-0000-0000-000000000000'
       AND (@OwnerOrgId IS NULL OR @OwnerOrgId <> @OrganizationId)
        THROW 50006, N'Không có quyền sắp xếp hình ảnh của sản phẩm thuộc tổ chức khác.', 1;

    IF @OrderedIdsJson IS NULL
       OR ISJSON(@OrderedIdsJson) <> 1
       OR LEFT(LTRIM(@OrderedIdsJson), 1) <> N'['
        THROW 50002, N'Danh sách thứ tự hình ảnh phải là mảng JSON hợp lệ.', 1;

    BEGIN TRAN;
    ;WITH OrderedInput AS (
        SELECT
            TRY_CAST(j.[value] AS UNIQUEIDENTIFIER) AS ProductImageId,
            MIN(TRY_CAST(j.[key] AS INT)) AS NewOrder
        FROM OPENJSON(@OrderedIdsJson) j
        WHERE TRY_CAST(j.[value] AS UNIQUEIDENTIFIER) IS NOT NULL
          AND TRY_CAST(j.[key] AS INT) IS NOT NULL
        GROUP BY TRY_CAST(j.[value] AS UNIQUEIDENTIFIER)
    )
    UPDATE img
    SET img.DisplayOrder = oi.NewOrder,
        img.UpdatedAt = SYSUTCDATETIME()
    FROM cat.ProductImages img WITH (UPDLOCK, HOLDLOCK)
    INNER JOIN OrderedInput oi
        ON oi.ProductImageId = img.ProductImageId
    WHERE img.ProductId = @ProductId AND img.IsActive = 1;
    COMMIT TRAN;

    EXEC cat.usp_ProductImage_GetByProduct @ProductId = @ProductId, @OrganizationId = @OrganizationId;
END
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_ProductImage_Deactivate
    @ProductId      UNIQUEIDENTIFIER,
    @ProductImageId UNIQUEIDENTIFIER,
    @OrganizationId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @OwnerOrgId UNIQUEIDENTIFIER;
    SELECT @OwnerOrgId = OrganizationId FROM cat.Products WHERE ProductId = @ProductId;

    IF NOT EXISTS (SELECT 1 FROM cat.Products WHERE ProductId = @ProductId)
        THROW 50001, N'Không tìm thấy sản phẩm.', 1;

    IF @OrganizationId IS NOT NULL AND @OrganizationId <> '00000000-0000-0000-0000-000000000000'
       AND (@OwnerOrgId IS NULL OR @OwnerOrgId <> @OrganizationId)
        THROW 50006, N'Không có quyền xóa hình ảnh của sản phẩm thuộc tổ chức khác.', 1;

    UPDATE cat.ProductImages
    SET IsActive = 0,
        UpdatedAt = SYSUTCDATETIME()
    WHERE ProductId = @ProductId
      AND ProductImageId = @ProductImageId
      AND IsActive = 1;

    SELECT @@ROWCOUNT AS AffectedRows;
END
GO

-- 2.11 Branch Variant Catalog SPs (shared ProductId & VariantId with per-branch price, buyPrice, sellable, pricing mode)
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_BranchCatalog_Upsert
    @OrganizationId        UNIQUEIDENTIFIER,
    @BranchCode            VARCHAR(50),
    @ProductVariantId      UNIQUEIDENTIFIER,
    @WarehouseRef          VARCHAR(50)      = NULL,
    @IsSellable            BIT              = 1,
    @IsActive              BIT              = 1,
    @SellingPrice          DECIMAL(18,2)    = NULL,
    @OriginalPrice         DECIMAL(18,2)    = NULL,
    @BuyPrice              DECIMAL(18,2)    = NULL,
    @PricingMode           VARCHAR(30)      = 'FIXED',
    @PricingFormulaId      UNIQUEIDENTIFIER = NULL,
    @PriceScheduleItemCode VARCHAR(60)      = NULL,
    @PricingParamsJson     NVARCHAR(MAX)    = NULL,
    @Actor                 VARCHAR(100)     = 'system'
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @CleanBranch VARCHAR(50) = NULLIF(UPPER(LTRIM(RTRIM(@BranchCode))), '');
    IF @CleanBranch IS NULL
        THROW 50002, N'BranchCode không được để trống khi cấu hình danh mục chi nhánh.', 1;

    IF (@SellingPrice IS NOT NULL AND @SellingPrice < 0)
       OR (@OriginalPrice IS NOT NULL AND @OriginalPrice < 0)
       OR (@BuyPrice IS NOT NULL AND @BuyPrice < 0)
        THROW 50002, N'Giá bán, giá niêm yết và giá thu mua không được âm.', 1;

    IF @PricingParamsJson IS NOT NULL AND LTRIM(RTRIM(@PricingParamsJson)) <> N'' AND ISJSON(@PricingParamsJson) <> 1
        THROW 50002, N'PricingParamsJson phải là chuỗi JSON hợp lệ.', 1;

    DECLARE @OwnerOrgId UNIQUEIDENTIFIER, @ProdId UNIQUEIDENTIFIER;
    SELECT @OwnerOrgId = p.OrganizationId, @ProdId = p.ProductId
    FROM cat.ProductVariants pv
    INNER JOIN cat.Products p ON p.ProductId = pv.ProductId
    WHERE pv.ProductVariantId = @ProductVariantId;

    IF @ProdId IS NULL
        THROW 50001, N'Không tìm thấy biến thể sản phẩm.', 1;

    IF @OwnerOrgId IS NULL OR @OwnerOrgId <> @OrganizationId
        THROW 50006, N'Không có quyền cấu hình chi nhánh cho biến thể thuộc tổ chức khác.', 1;

    DECLARE @Mode VARCHAR(30) = UPPER(ISNULL(NULLIF(LTRIM(RTRIM(@PricingMode)), ''), 'FIXED'));
    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();
    DECLARE @BranchCatalogId UNIQUEIDENTIFIER;

    BEGIN TRAN;

    SELECT @BranchCatalogId = BranchCatalogId
    FROM cat.BranchVariantCatalogs WITH (UPDLOCK, HOLDLOCK)
    WHERE OrganizationId = @OrganizationId
      AND BranchCode = @CleanBranch
      AND ProductVariantId = @ProductVariantId;

    IF @BranchCatalogId IS NULL
    BEGIN
        SET @BranchCatalogId = NEWID();
        INSERT INTO cat.BranchVariantCatalogs
        (
            BranchCatalogId, OrganizationId, BranchCode, ProductId, ProductVariantId,
            WarehouseRef, IsSellable, IsActive, SellingPrice, OriginalPrice, BuyPrice,
            PricingMode, PricingFormulaId, PriceScheduleItemCode, PricingParamsJson,
            UpdatedBy, CreatedAtUtc, UpdatedAtUtc
        )
        VALUES
        (
            @BranchCatalogId, @OrganizationId, @CleanBranch, @ProdId, @ProductVariantId,
            NULLIF(UPPER(LTRIM(RTRIM(@WarehouseRef))), ''), @IsSellable, @IsActive, @SellingPrice, @OriginalPrice, @BuyPrice,
            @Mode, @PricingFormulaId, NULLIF(UPPER(LTRIM(RTRIM(@PriceScheduleItemCode))), ''), @PricingParamsJson,
            @Actor, @NowUtc, @NowUtc
        );
    END
    ELSE
    BEGIN
        UPDATE cat.BranchVariantCatalogs
        SET WarehouseRef          = NULLIF(UPPER(LTRIM(RTRIM(@WarehouseRef))), ''),
            IsSellable            = @IsSellable,
            IsActive              = @IsActive,
            SellingPrice          = @SellingPrice,
            OriginalPrice         = @OriginalPrice,
            BuyPrice              = @BuyPrice,
            PricingMode           = @Mode,
            PricingFormulaId      = @PricingFormulaId,
            PriceScheduleItemCode = NULLIF(UPPER(LTRIM(RTRIM(@PriceScheduleItemCode))), ''),
            PricingParamsJson     = @PricingParamsJson,
            UpdatedBy             = @Actor,
            UpdatedAtUtc          = @NowUtc
        WHERE BranchCatalogId = @BranchCatalogId;
    END

    IF @SellingPrice IS NOT NULL OR @BuyPrice IS NOT NULL
    BEGIN
        INSERT INTO cat.ProductVariantPricing
            (ProductVariantPricingId, ProductVariantId, OrganizationId, BranchCode, Price, OriginalPrice, BuyPrice)
        VALUES
            (NEWID(), @ProductVariantId, @OrganizationId, @CleanBranch, ISNULL(@SellingPrice, 0), @OriginalPrice, @BuyPrice);
    END

    COMMIT TRAN;

    SELECT
        bc.BranchCatalogId, bc.OrganizationId, bc.BranchCode, bc.ProductId, bc.ProductVariantId,
        pv.VariantCode, pv.VariantName, bc.WarehouseRef, bc.IsSellable, bc.IsActive,
        bc.SellingPrice, bc.OriginalPrice, bc.BuyPrice, bc.PricingMode,
        bc.PricingFormulaId, bc.PriceScheduleItemCode, bc.PricingParamsJson,
        bc.UpdatedBy, bc.UpdatedAtUtc
    FROM cat.BranchVariantCatalogs bc
    INNER JOIN cat.ProductVariants pv ON pv.ProductVariantId = bc.ProductVariantId
    WHERE bc.BranchCatalogId = @BranchCatalogId;
END
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_BranchCatalog_GetByProduct
    @OrganizationId UNIQUEIDENTIFIER,
    @ProductId      UNIQUEIDENTIFIER,
    @BranchCode     VARCHAR(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @OwnerOrgId UNIQUEIDENTIFIER;
    SELECT @OwnerOrgId = OrganizationId FROM cat.Products WHERE ProductId = @ProductId;

    IF NOT EXISTS (SELECT 1 FROM cat.Products WHERE ProductId = @ProductId)
        THROW 50001, N'Không tìm thấy sản phẩm.', 1;

    IF @OwnerOrgId IS NULL OR @OwnerOrgId <> @OrganizationId
        THROW 50006, N'Không có quyền xem cấu hình chi nhánh của sản phẩm thuộc tổ chức khác.', 1;

    DECLARE @CleanBranch VARCHAR(50) = NULLIF(UPPER(LTRIM(RTRIM(@BranchCode))), '');

    SELECT
        bc.BranchCatalogId, bc.OrganizationId, bc.BranchCode, bc.ProductId, bc.ProductVariantId,
        pv.VariantCode, pv.VariantName, bc.WarehouseRef, bc.IsSellable, bc.IsActive,
        bc.SellingPrice, bc.OriginalPrice, bc.BuyPrice, bc.PricingMode,
        bc.PricingFormulaId, bc.PriceScheduleItemCode, bc.PricingParamsJson,
        bc.UpdatedBy, bc.UpdatedAtUtc
    FROM cat.BranchVariantCatalogs bc
    INNER JOIN cat.ProductVariants pv ON pv.ProductVariantId = bc.ProductVariantId
    WHERE bc.OrganizationId = @OrganizationId
      AND bc.ProductId = @ProductId
      AND (@CleanBranch IS NULL OR bc.BranchCode = @CleanBranch)
    ORDER BY bc.BranchCode, pv.VariantCode;
END
GO

-- 2.12 Selling Code Registry SPs: Assign (with override confirmation & retire/reassign), Retire, List
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_CatalogCode_Assign
    @CodeAssignmentId UNIQUEIDENTIFIER,
    @OrganizationId   UNIQUEIDENTIFIER,
    @ScopeType        VARCHAR(20),             -- ORGANIZATION | BRANCH
    @BranchCode       VARCHAR(50)      = NULL,
    @CodeType         VARCHAR(20),             -- PRODUCT_CODE | SKU | BARCODE
    @CodeValue        VARCHAR(80),
    @TargetType       VARCHAR(20),             -- PRODUCT | VARIANT
    @ProductId        UNIQUEIDENTIFIER,
    @ProductVariantId UNIQUEIDENTIFIER = NULL,
    @EffectiveFromUtc DATETIME2(3)     = NULL,
    @EffectiveToUtc   DATETIME2(3)     = NULL,
    @ConfirmOverride  BIT              = 0,
    @ReassignPrevious BIT              = 0,
    @Reason           NVARCHAR(300)    = NULL,
    @Actor            VARCHAR(100)     = 'system'
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Scope  VARCHAR(20)  = UPPER(LTRIM(RTRIM(ISNULL(@ScopeType, ''))));
    DECLARE @Branch VARCHAR(50)  = NULLIF(UPPER(LTRIM(RTRIM(@BranchCode))), '');
    DECLARE @CType  VARCHAR(20)  = UPPER(LTRIM(RTRIM(ISNULL(@CodeType, ''))));
    DECLARE @CVal   VARCHAR(80)  = NULLIF(UPPER(LTRIM(RTRIM(@CodeValue))), '');
    DECLARE @TType  VARCHAR(20)  = UPPER(LTRIM(RTRIM(ISNULL(@TargetType, ''))));
    DECLARE @From   DATETIME2(3) = ISNULL(@EffectiveFromUtc, SYSUTCDATETIME());
    DECLARE @NowUtc DATETIME2(3) = SYSUTCDATETIME();
    DECLARE @EndMax DATETIME2(3) = '9999-12-31T23:59:59.997';

    IF @Scope NOT IN ('ORGANIZATION', 'BRANCH')
        THROW 50002, N'ScopeType chỉ chấp nhận ORGANIZATION hoặc BRANCH.', 1;
    IF @Scope = 'ORGANIZATION' AND @Branch IS NOT NULL
        THROW 50002, N'Mã phạm vi ORGANIZATION không được truyền BranchCode.', 1;
    IF @Scope = 'BRANCH' AND @Branch IS NULL
        THROW 50002, N'Mã phạm vi BRANCH bắt buộc truyền BranchCode.', 1;
    IF @CType NOT IN ('PRODUCT_CODE', 'SKU', 'BARCODE')
        THROW 50002, N'CodeType chỉ chấp nhận PRODUCT_CODE, SKU hoặc BARCODE.', 1;
    IF @CVal IS NULL
        THROW 50002, N'CodeValue không được để trống.', 1;
    IF @TType NOT IN ('PRODUCT', 'VARIANT')
        THROW 50002, N'TargetType chỉ chấp nhận PRODUCT hoặc VARIANT.', 1;
    IF @TType = 'VARIANT' AND (@ProductVariantId IS NULL OR @ProductVariantId = '00000000-0000-0000-0000-000000000000')
        THROW 50002, N'TargetType = VARIANT bắt buộc truyền ProductVariantId.', 1;
    IF @TType = 'PRODUCT'
        SET @ProductVariantId = NULL;
    IF @EffectiveToUtc IS NOT NULL AND @EffectiveToUtc < @From
        THROW 50002, N'EffectiveToUtc phải lớn hơn hoặc bằng EffectiveFromUtc.', 1;

    -- Verify ownership within OrganizationId
    DECLARE @OwnerOrgId UNIQUEIDENTIFIER;
    SELECT @OwnerOrgId = OrganizationId FROM cat.Products WHERE ProductId = @ProductId;
    IF NOT EXISTS (SELECT 1 FROM cat.Products WHERE ProductId = @ProductId)
        THROW 50001, N'Không tìm thấy sản phẩm đích để cấp mã.', 1;
    IF @OwnerOrgId IS NULL OR @OwnerOrgId <> @OrganizationId
        THROW 50006, N'Không có quyền cấp mã cho sản phẩm thuộc tổ chức khác.', 1;

    IF @TType = 'VARIANT'
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM cat.ProductVariants WHERE ProductVariantId = @ProductVariantId AND ProductId = @ProductId)
            THROW 50001, N'Không tìm thấy biến thể thuộc sản phẩm đã chọn.', 1;
    END

    DECLARE @OverridesOrg BIT = 0;
    DECLARE @RetiredCount INT = 0;

    BEGIN TRAN;

    -- 1. Kiểm tra xung đột thời hạn hiệu lực trong CÙNG phạm vi (OrganizationId + ScopeType + BranchCode)
    IF EXISTS (
        SELECT 1
        FROM cat.CatalogCodeAssignments WITH (UPDLOCK, HOLDLOCK)
        WHERE OrganizationId = @OrganizationId
          AND ScopeType = @Scope
          AND ISNULL(BranchCode, '') = ISNULL(@Branch, '')
          AND CodeValue = @CVal
          AND Status = 'ACTIVE'
          AND EffectiveFromUtc < ISNULL(@EffectiveToUtc, @EndMax)
          AND ISNULL(EffectiveToUtc, @EndMax) > @From
          AND (
              ProductId <> @ProductId
              OR ISNULL(ProductVariantId, '00000000-0000-0000-0000-000000000000') <> ISNULL(@ProductVariantId, '00000000-0000-0000-0000-000000000000')
              OR CodeType = @CType
          )
    )
    BEGIN
        IF @ReassignPrevious = 0
        BEGIN
            ROLLBACK TRAN;
            THROW 50003, N'Mã bán hàng đang hiệu lực trong cùng phạm vi và khoảng thời gian. Hãy kết thúc hiệu lực mã cũ trước hoặc bật reassignPrevious = true để cấp lại mã.', 1;
        END

        UPDATE cat.CatalogCodeAssignments
        SET Status         = 'RETIRED',
            EffectiveToUtc = CASE WHEN EffectiveFromUtc <= @From THEN @From ELSE EffectiveFromUtc END,
            RetiredBy      = @Actor,
            RetiredAtUtc   = @NowUtc,
            Reason         = COALESCE(Reason + N' | ', N'') + ISNULL(@Reason, N'Kết thúc hiệu lực để cấp lại mã cho mặt hàng mới')
        WHERE OrganizationId = @OrganizationId
          AND ScopeType = @Scope
          AND ISNULL(BranchCode, '') = ISNULL(@Branch, '')
          AND CodeValue = @CVal
          AND Status = 'ACTIVE'
          AND EffectiveFromUtc < ISNULL(@EffectiveToUtc, @EndMax)
          AND ISNULL(EffectiveToUtc, @EndMax) > @From
          AND (
              ProductId <> @ProductId
              OR ISNULL(ProductVariantId, '00000000-0000-0000-0000-000000000000') <> ISNULL(@ProductVariantId, '00000000-0000-0000-0000-000000000000')
              OR CodeType = @CType
          );

        SET @RetiredCount = @@ROWCOUNT;
    END

    -- 2. Nếu cấp mã cấp CHI NHÁNH trùng mã chung cấp TỔ CHỨC cho mặt hàng khác -> BẮT BUỘC xác nhận ghi đè (@ConfirmOverride = 1)
    IF @Scope = 'BRANCH'
    BEGIN
        IF EXISTS (
            SELECT 1
            FROM cat.CatalogCodeAssignments WITH (UPDLOCK, HOLDLOCK)
            WHERE OrganizationId = @OrganizationId
              AND ScopeType = 'ORGANIZATION'
              AND CodeValue = @CVal
              AND Status = 'ACTIVE'
              AND EffectiveFromUtc < ISNULL(@EffectiveToUtc, @EndMax)
              AND ISNULL(EffectiveToUtc, @EndMax) > @From
              AND (
                  ProductId <> @ProductId
                  OR ISNULL(ProductVariantId, '00000000-0000-0000-0000-000000000000') <> ISNULL(@ProductVariantId, '00000000-0000-0000-0000-000000000000')
              )
        )
        BEGIN
            IF @ConfirmOverride = 0
            BEGIN
                ROLLBACK TRAN;
                THROW 50010, N'Mã chi nhánh trùng với mã dùng chung cấp tổ chức cho mặt hàng khác. Vui lòng xác nhận ghi đè (confirmOverride = true).', 1;
            END
            SET @OverridesOrg = 1;
        END
    END

    INSERT INTO cat.CatalogCodeAssignments
    (
        CodeAssignmentId, OrganizationId, ScopeType, BranchCode, CodeType, CodeValue,
        TargetType, ProductId, ProductVariantId, EffectiveFromUtc, EffectiveToUtc,
        Status, OverridesOrgCode, Reason, CreatedBy, CreatedAtUtc
    )
    VALUES
    (
        @CodeAssignmentId, @OrganizationId, @Scope, @Branch, @CType, @CVal,
        @TType, @ProductId, @ProductVariantId, @From, @EffectiveToUtc,
        'ACTIVE', @OverridesOrg, @Reason, @Actor, @NowUtc
    );

    COMMIT TRAN;

    SELECT
        ca.*,
        @RetiredCount AS RetiredPreviousCount
    FROM cat.CatalogCodeAssignments ca
    WHERE ca.CodeAssignmentId = @CodeAssignmentId;
END
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_CatalogCode_Retire
    @CodeAssignmentId UNIQUEIDENTIFIER,
    @OrganizationId   UNIQUEIDENTIFIER,
    @BranchCode       VARCHAR(50)  = NULL,
    @EffectiveToUtc   DATETIME2(3) = NULL,
    @Reason           NVARCHAR(300)= NULL,
    @Actor            VARCHAR(100) = 'system'
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @OwnerOrgId UNIQUEIDENTIFIER, @RowScope VARCHAR(20), @RowBranch VARCHAR(50), @FromUtc DATETIME2(3);
    SELECT @OwnerOrgId = OrganizationId, @RowScope = ScopeType, @RowBranch = BranchCode, @FromUtc = EffectiveFromUtc
    FROM cat.CatalogCodeAssignments
    WHERE CodeAssignmentId = @CodeAssignmentId;

    IF @OwnerOrgId IS NULL
        THROW 50001, N'Không tìm thấy bản ghi cấp mã cần kết thúc hiệu lực.', 1;

    IF @OwnerOrgId <> @OrganizationId
        THROW 50006, N'Không có quyền kết thúc mã thuộc tổ chức khác.', 1;

    DECLARE @CleanBranch VARCHAR(50) = NULLIF(UPPER(LTRIM(RTRIM(@BranchCode))), '');
    IF @CleanBranch IS NOT NULL AND (@RowScope <> 'BRANCH' OR ISNULL(@RowBranch, '') <> @CleanBranch)
        THROW 50006, N'Không có quyền kết thúc mã ngoài phạm vi chi nhánh được phân công.', 1;

    DECLARE @EndUtc DATETIME2(3) = ISNULL(@EffectiveToUtc, SYSUTCDATETIME());
    IF @EndUtc < @FromUtc SET @EndUtc = @FromUtc;

    UPDATE cat.CatalogCodeAssignments
    SET Status         = 'RETIRED',
        EffectiveToUtc = @EndUtc,
        RetiredBy      = @Actor,
        RetiredAtUtc   = SYSUTCDATETIME(),
        Reason         = COALESCE(Reason + N' | ', N'') + ISNULL(@Reason, N'Kết thúc hiệu lực mã bán hàng')
    WHERE CodeAssignmentId = @CodeAssignmentId;

    SELECT * FROM cat.CatalogCodeAssignments WHERE CodeAssignmentId = @CodeAssignmentId;
END
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_CatalogCode_List
    @OrganizationId UNIQUEIDENTIFIER,
    @BranchCode     VARCHAR(50)      = NULL,
    @ProductId      UNIQUEIDENTIFIER = NULL,
    @CodeValue      VARCHAR(80)      = NULL,
    @IncludeRetired BIT              = 1
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @CleanBranch VARCHAR(50) = NULLIF(UPPER(LTRIM(RTRIM(@BranchCode))), '');
    DECLARE @CleanCode   VARCHAR(80) = NULLIF(UPPER(LTRIM(RTRIM(@CodeValue))), '');

    SELECT
        ca.CodeAssignmentId,
        ca.OrganizationId,
        ca.ScopeType,
        ca.BranchCode,
        ca.CodeType,
        ca.CodeValue,
        ca.TargetType,
        ca.ProductId,
        p.ProductCode,
        p.ProductName,
        ca.ProductVariantId,
        pv.VariantCode,
        pv.VariantName,
        ca.EffectiveFromUtc,
        ca.EffectiveToUtc,
        ca.Status,
        ca.OverridesOrgCode,
        ca.Reason,
        ca.CreatedBy,
        ca.CreatedAtUtc,
        ca.RetiredBy,
        ca.RetiredAtUtc
    FROM cat.CatalogCodeAssignments ca
    INNER JOIN cat.Products p ON p.ProductId = ca.ProductId
    LEFT JOIN cat.ProductVariants pv ON pv.ProductVariantId = ca.ProductVariantId
    WHERE ca.OrganizationId = @OrganizationId
      AND (@CleanBranch IS NULL OR ca.ScopeType = 'ORGANIZATION' OR ca.BranchCode = @CleanBranch)
      AND (@ProductId IS NULL OR ca.ProductId = @ProductId)
      AND (@CleanCode IS NULL OR ca.CodeValue = @CleanCode)
      AND (@IncludeRetired = 1 OR ca.Status = 'ACTIVE')
    ORDER BY
        CASE WHEN ca.Status = 'ACTIVE' THEN 0 ELSE 1 END,
        CASE WHEN ca.ScopeType = 'BRANCH' THEN 0 ELSE 1 END,
        ca.EffectiveFromUtc DESC;
END
GO

-- 2.13 Deterministic Scoped POS Lookup (OrganizationId REQUIRED, Branch > Organization precedence, Variant Selection & Conflict Detection)
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_Product_LookupByCode
    @Code           VARCHAR(80),
    @OrganizationId UNIQUEIDENTIFIER,
    @BranchCode     VARCHAR(50)  = NULL,
    @AtUtc          DATETIME2(3) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @OrganizationId IS NULL OR @OrganizationId = '00000000-0000-0000-0000-000000000000'
        THROW 50002, N'Bắt buộc xác định OrganizationId khi tra cứu mã sản phẩm.', 1;

    DECLARE @CleanCode   VARCHAR(80)  = NULLIF(UPPER(LTRIM(RTRIM(@Code))), '');
    IF @CleanCode IS NULL
        THROW 50002, N'Mã tra cứu không được để trống.', 1;

    DECLARE @CleanBranch VARCHAR(50)  = NULLIF(UPPER(LTRIM(RTRIM(@BranchCode))), '');
    DECLARE @NowUtc      DATETIME2(3) = ISNULL(@AtUtc, SYSUTCDATETIME());

    DECLARE @Candidates TABLE
    (
        MatchedScope     VARCHAR(20)      NOT NULL,
        CodeType         VARCHAR(20)      NOT NULL,
        CodeAssignmentId UNIQUEIDENTIFIER NULL,
        TargetType       VARCHAR(20)      NOT NULL,
        ProductId        UNIQUEIDENTIFIER NOT NULL,
        ProductVariantId UNIQUEIDENTIFIER NULL,
        OverridesOrgCode BIT              NOT NULL DEFAULT (0)
    );

    -- 1. Ưu tiên tuyệt đối mã CHI NHÁNH nếu @BranchCode có mã đang hiệu lực
    IF @CleanBranch IS NOT NULL
    BEGIN
        INSERT INTO @Candidates (MatchedScope, CodeType, CodeAssignmentId, TargetType, ProductId, ProductVariantId, OverridesOrgCode)
        SELECT
            'BRANCH', ca.CodeType, ca.CodeAssignmentId, ca.TargetType, ca.ProductId, ca.ProductVariantId, ca.OverridesOrgCode
        FROM cat.CatalogCodeAssignments ca
        INNER JOIN cat.Products p ON p.ProductId = ca.ProductId AND p.OrganizationId = @OrganizationId AND p.IsActive = 1
        LEFT JOIN cat.ProductVariants pv ON pv.ProductVariantId = ca.ProductVariantId
        WHERE ca.OrganizationId = @OrganizationId
          AND ca.ScopeType = 'BRANCH'
          AND ca.BranchCode = @CleanBranch
          AND ca.CodeValue = @CleanCode
          AND ca.Status = 'ACTIVE'
          AND ca.EffectiveFromUtc <= @NowUtc
          AND (ca.EffectiveToUtc IS NULL OR ca.EffectiveToUtc > @NowUtc)
          AND (ca.TargetType = 'PRODUCT' OR (pv.ProductVariantId IS NOT NULL AND pv.IsActive = 1));
    END

    -- 2. Nếu chi nhánh không ghi đè -> tra mã dùng chung cấp TỔ CHỨC
    IF NOT EXISTS (SELECT 1 FROM @Candidates)
    BEGIN
        INSERT INTO @Candidates (MatchedScope, CodeType, CodeAssignmentId, TargetType, ProductId, ProductVariantId, OverridesOrgCode)
        SELECT
            'ORGANIZATION', ca.CodeType, ca.CodeAssignmentId, ca.TargetType, ca.ProductId, ca.ProductVariantId, ca.OverridesOrgCode
        FROM cat.CatalogCodeAssignments ca
        INNER JOIN cat.Products p ON p.ProductId = ca.ProductId AND p.OrganizationId = @OrganizationId AND p.IsActive = 1
        LEFT JOIN cat.ProductVariants pv ON pv.ProductVariantId = ca.ProductVariantId
        WHERE ca.OrganizationId = @OrganizationId
          AND ca.ScopeType = 'ORGANIZATION'
          AND ca.CodeValue = @CleanCode
          AND ca.Status = 'ACTIVE'
          AND ca.EffectiveFromUtc <= @NowUtc
          AND (ca.EffectiveToUtc IS NULL OR ca.EffectiveToUtc > @NowUtc)
          AND (ca.TargetType = 'PRODUCT' OR (pv.ProductVariantId IS NOT NULL AND pv.IsActive = 1));
    END

    -- 3. Fallback an toàn cho dữ liệu cũ chưa có bản ghi CatalogCodeAssignments (NHƯNG chỉ khi mã chưa từng bị RETIRED trong bảng mã!)
    IF NOT EXISTS (SELECT 1 FROM @Candidates)
       AND NOT EXISTS (
           SELECT 1 FROM cat.CatalogCodeAssignments caOld
           WHERE caOld.OrganizationId = @OrganizationId
             AND caOld.CodeValue = @CleanCode
             AND (caOld.ScopeType = 'ORGANIZATION' OR (@CleanBranch IS NOT NULL AND caOld.BranchCode = @CleanBranch))
       )
    BEGIN
        INSERT INTO @Candidates (MatchedScope, CodeType, CodeAssignmentId, TargetType, ProductId, ProductVariantId, OverridesOrgCode)
        SELECT
            'ORGANIZATION',
            CASE WHEN UPPER(ISNULL(pv.Barcode, '')) = @CleanCode THEN 'BARCODE' ELSE 'SKU' END,
            NULL,
            'VARIANT',
            p.ProductId,
            pv.ProductVariantId,
            0
        FROM cat.ProductVariants pv
        INNER JOIN cat.Products p ON p.ProductId = pv.ProductId
        WHERE p.OrganizationId = @OrganizationId
          AND p.IsActive = 1
          AND pv.IsActive = 1
          AND (UPPER(ISNULL(pv.Barcode, '')) = @CleanCode OR UPPER(ISNULL(pv.SKU, '')) = @CleanCode OR UPPER(pv.VariantCode) = @CleanCode);

        IF NOT EXISTS (SELECT 1 FROM @Candidates)
        BEGIN
            INSERT INTO @Candidates (MatchedScope, CodeType, CodeAssignmentId, TargetType, ProductId, ProductVariantId, OverridesOrgCode)
            SELECT
                'ORGANIZATION', 'PRODUCT_CODE', NULL, 'PRODUCT', p.ProductId, NULL, 0
            FROM cat.Products p
            WHERE p.OrganizationId = @OrganizationId
              AND p.IsActive = 1
              AND (UPPER(p.ProductCode) = @CleanCode OR UPPER(ISNULL(p.SKU, '')) = @CleanCode OR UPPER(ISNULL(p.Barcode, '')) = @CleanCode);
        END
    END

    -- RS1: All matched candidates enriched with branch/org effective price & pricing config
    SELECT
        c.MatchedScope,
        c.CodeType,
        c.CodeAssignmentId,
        c.TargetType,
        c.OverridesOrgCode,
        @CleanCode AS MatchedCode,
        @CleanBranch AS BranchCode,
        p.OrganizationId,
        p.ProductId,
        p.ProductCode,
        p.ProductName,
        p.IndustryCode,
        p.InventoryTrackingType,
        p.HasVariant,
        p.IsSellable AS ProductIsSellable,
        ISNULL(u.UnitCode, 'PCS') AS BaseUnitCode,
        u.UnitName AS BaseUnitName,
        ISNULL(catg.DefaultVatRate, 10.00) AS DefaultVatRate,
        pv.ProductVariantId AS VariantId,
        pv.VariantCode,
        pv.VariantName,
        COALESCE(pv.SKU, p.SKU, p.ProductCode) AS SkuCode,
        COALESCE(pv.Barcode, p.Barcode) AS Barcode,
        COALESCE(bc.IsSellable, pv.IsSellable, p.IsSellable) AS IsSellable,
        COALESCE(bc.SellingPrice, bp.Price, op.Price, 0) AS CurrentPrice,
        COALESCE(bc.OriginalPrice, bp.OriginalPrice, op.OriginalPrice, bc.SellingPrice, bp.Price, op.Price, 0) AS OriginalPrice,
        COALESCE(bc.BuyPrice, bp.BuyPrice, op.BuyPrice, ps.BuyPrice, 0) AS BuyPrice,
        ISNULL(bc.PricingMode, CASE WHEN p.InventoryTrackingType = 'WEIGHT_FORMULA' THEN 'JEWELRY_GOLD_CRAFT' ELSE 'FIXED' END) AS PricingMode,
        bc.PricingFormulaId,
        bc.PriceScheduleItemCode,
        bc.PricingParamsJson,
        bc.WarehouseRef AS BranchWarehouseRef,
        ps.PriceScheduleId,
        ps.SellPrice AS ScheduleSellPrice,
        ps.BuyPrice AS ScheduleBuyPrice,
        ps.UnitCode AS ScheduleUnitCode,
        ps.GoldPurityPercent AS ScheduleGoldPurityPercent
    FROM @Candidates c
    INNER JOIN cat.Products p ON p.ProductId = c.ProductId
    LEFT JOIN cat.Categories catg ON catg.CategoryId = p.CategoryId
    LEFT JOIN cat.Units u ON u.UnitId = p.BaseUnitId
    LEFT JOIN cat.ProductVariants pv ON pv.ProductVariantId = c.ProductVariantId
    LEFT JOIN cat.BranchVariantCatalogs bc
           ON @CleanBranch IS NOT NULL
          AND bc.OrganizationId = @OrganizationId
          AND bc.BranchCode = @CleanBranch
          AND bc.ProductVariantId = pv.ProductVariantId
          AND bc.IsActive = 1
    OUTER APPLY (
        SELECT TOP 1 pr.Price, pr.OriginalPrice, pr.BuyPrice
        FROM cat.ProductVariantPricing pr
        WHERE pr.ProductVariantId = pv.ProductVariantId
          AND @CleanBranch IS NOT NULL AND pr.BranchCode = @CleanBranch
        ORDER BY pr.CreatedAt DESC
    ) bp
    OUTER APPLY (
        SELECT TOP 1 pr.Price, pr.OriginalPrice, pr.BuyPrice
        FROM cat.ProductVariantPricing pr
        WHERE pr.ProductVariantId = pv.ProductVariantId
          AND pr.BranchCode IS NULL
        ORDER BY pr.CreatedAt DESC
    ) op
    OUTER APPLY (
        SELECT TOP 1 s.PriceScheduleId, s.SellPrice, s.BuyPrice, s.UnitCode, s.GoldPurityPercent
        FROM cat.PriceSchedules s
        WHERE s.OrganizationId = @OrganizationId
          AND bc.PriceScheduleItemCode IS NOT NULL
          AND s.ItemCode = bc.PriceScheduleItemCode
          AND s.IsActive = 1
          AND s.EffectiveFromUtc <= @NowUtc
          AND (s.EffectiveToUtc IS NULL OR s.EffectiveToUtc >= @NowUtc)
          AND (s.BranchCode IS NULL OR (@CleanBranch IS NOT NULL AND s.BranchCode = @CleanBranch))
        ORDER BY CASE WHEN @CleanBranch IS NOT NULL AND s.BranchCode = @CleanBranch THEN 0 ELSE 1 END, s.EffectiveFromUtc DESC
    ) ps;

    -- Determine if exactly 1 distinct ProductId was matched -> return RS2 (all active variants of that product) & RS3 (unit conversions)
    DECLARE @SingleProductId UNIQUEIDENTIFIER = NULL;
    IF (SELECT COUNT(DISTINCT ProductId) FROM @Candidates) = 1
        SELECT TOP 1 @SingleProductId = ProductId FROM @Candidates;

    -- RS2: Active variants of the matched single product (with branch effective price / buyPrice / sellable)
    SELECT
        pv.ProductVariantId AS VariantId,
        pv.ProductId,
        pv.VariantCode,
        pv.VariantName,
        COALESCE(pv.SKU, pv.VariantCode) AS SkuCode,
        pv.Barcode,
        COALESCE(bc.IsSellable, pv.IsSellable) AS IsSellable,
        COALESCE(bc.SellingPrice, bp.Price, op.Price, 0) AS CurrentPrice,
        COALESCE(bc.OriginalPrice, bp.OriginalPrice, op.OriginalPrice, bc.SellingPrice, bp.Price, op.Price, 0) AS OriginalPrice,
        COALESCE(bc.BuyPrice, bp.BuyPrice, op.BuyPrice, ps.BuyPrice, 0) AS BuyPrice,
        ISNULL(bc.PricingMode, 'FIXED') AS PricingMode,
        bc.PricingFormulaId,
        bc.PriceScheduleItemCode,
        bc.PricingParamsJson,
        bc.WarehouseRef AS BranchWarehouseRef,
        ps.PriceScheduleId,
        ps.SellPrice AS ScheduleSellPrice,
        ps.BuyPrice AS ScheduleBuyPrice,
        ps.UnitCode AS ScheduleUnitCode,
        ps.GoldPurityPercent AS ScheduleGoldPurityPercent
    FROM cat.ProductVariants pv
    LEFT JOIN cat.BranchVariantCatalogs bc
           ON @CleanBranch IS NOT NULL
          AND bc.OrganizationId = @OrganizationId
          AND bc.BranchCode = @CleanBranch
          AND bc.ProductVariantId = pv.ProductVariantId
          AND bc.IsActive = 1
    OUTER APPLY (
        SELECT TOP 1 pr.Price, pr.OriginalPrice, pr.BuyPrice
        FROM cat.ProductVariantPricing pr
        WHERE pr.ProductVariantId = pv.ProductVariantId
          AND @CleanBranch IS NOT NULL AND pr.BranchCode = @CleanBranch
        ORDER BY pr.CreatedAt DESC
    ) bp
    OUTER APPLY (
        SELECT TOP 1 pr.Price, pr.OriginalPrice, pr.BuyPrice
        FROM cat.ProductVariantPricing pr
        WHERE pr.ProductVariantId = pv.ProductVariantId
          AND pr.BranchCode IS NULL
        ORDER BY pr.CreatedAt DESC
    ) op
    OUTER APPLY (
        SELECT TOP 1 s.PriceScheduleId, s.SellPrice, s.BuyPrice, s.UnitCode, s.GoldPurityPercent
        FROM cat.PriceSchedules s
        WHERE s.OrganizationId = @OrganizationId
          AND bc.PriceScheduleItemCode IS NOT NULL
          AND s.ItemCode = bc.PriceScheduleItemCode
          AND s.IsActive = 1
          AND s.EffectiveFromUtc <= @NowUtc
          AND (s.EffectiveToUtc IS NULL OR s.EffectiveToUtc >= @NowUtc)
          AND (s.BranchCode IS NULL OR (@CleanBranch IS NOT NULL AND s.BranchCode = @CleanBranch))
        ORDER BY CASE WHEN @CleanBranch IS NOT NULL AND s.BranchCode = @CleanBranch THEN 0 ELSE 1 END, s.EffectiveFromUtc DESC
    ) ps
    WHERE @SingleProductId IS NOT NULL
      AND pv.ProductId = @SingleProductId
      AND pv.IsActive = 1
    ORDER BY pv.VariantCode;

    -- RS3: Active unit conversions for the matched single product
    SELECT
        uc.ConversionId,
        uc.FromUnitId,
        fu.UnitCode AS FromUnitCode,
        fu.UnitName AS FromUnitName,
        uc.ToUnitId,
        tu.UnitCode AS ToUnitCode,
        tu.UnitName AS ToUnitName,
        uc.MultiplyValue,
        uc.Notes
    FROM cat.ProductUnitConversions uc
    INNER JOIN cat.Units fu ON fu.UnitId = uc.FromUnitId
    INNER JOIN cat.Units tu ON tu.UnitId = uc.ToUnitId
    WHERE @SingleProductId IS NOT NULL
      AND uc.ProductId = @SingleProductId
      AND uc.IsActive = 1;
END
GO

-- 2.14 Upgrade cat.usp_PriceSchedule_GetActive & Upsert with optional @BranchCode & @GoldPurityPercent
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_PriceSchedule_GetActive
    @OrganizationId UNIQUEIDENTIFIER = NULL,
    @BranchCode     VARCHAR(50)      = NULL,
    @IndustryCode   VARCHAR(50)      = NULL,
    @AtUtc          DATETIME2        = NULL,
    @IncludeHistory BIT              = 0
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Now         DATETIME2   = ISNULL(@AtUtc, SYSUTCDATETIME());
    DECLARE @Ind         VARCHAR(50) = NULLIF(UPPER(LTRIM(RTRIM(@IndustryCode))), '');
    DECLARE @CleanBranch VARCHAR(50) = NULLIF(UPPER(LTRIM(RTRIM(@BranchCode))), '');

    SELECT
        PriceScheduleId,
        OrganizationId,
        BranchCode,
        IndustryCode,
        ItemCode,
        ItemName,
        UnitCode,
        BuyPrice,
        SellPrice,
        GoldPurityPercent,
        PricingMode,
        EffectiveFromUtc,
        EffectiveToUtc,
        Note,
        IsActive,
        CreatedBy,
        CreatedAtUtc,
        UpdatedAtUtc,
        CASE
            WHEN IsActive = 1 AND EffectiveFromUtc <= @Now AND (EffectiveToUtc IS NULL OR EffectiveToUtc >= @Now) THEN CAST(1 AS BIT)
            ELSE CAST(0 AS BIT)
        END AS IsCurrentlyEffective
    FROM cat.PriceSchedules
    WHERE (@OrganizationId IS NULL OR OrganizationId = @OrganizationId)
      AND (@CleanBranch IS NULL OR BranchCode IS NULL OR BranchCode = @CleanBranch)
      AND (@Ind IS NULL OR IndustryCode = @Ind)
      AND (
            @IncludeHistory = 1
            OR (IsActive = 1 AND EffectiveFromUtc <= @Now AND (EffectiveToUtc IS NULL OR EffectiveToUtc >= @Now))
          )
    ORDER BY
        CASE WHEN @CleanBranch IS NOT NULL AND BranchCode = @CleanBranch THEN 0 ELSE 1 END,
        CASE WHEN IsActive = 1 AND EffectiveFromUtc <= @Now AND (EffectiveToUtc IS NULL OR EffectiveToUtc >= @Now) THEN 0 ELSE 1 END,
        EffectiveFromUtc DESC,
        ItemCode ASC;
END
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_PriceSchedule_Upsert
    @PriceScheduleId   UNIQUEIDENTIFIER,
    @OrganizationId    UNIQUEIDENTIFIER,
    @BranchCode        VARCHAR(50)    = NULL,
    @IndustryCode      VARCHAR(50),
    @ItemCode          VARCHAR(60),
    @ItemName          NVARCHAR(200),
    @UnitCode          VARCHAR(30),
    @BuyPrice          DECIMAL(18, 2) = 0,
    @SellPrice         DECIMAL(18, 2),
    @GoldPurityPercent DECIMAL(6, 3)  = NULL,
    @PricingMode       VARCHAR(30)    = 'DAILY_MARKET',
    @EffectiveFromUtc  DATETIME2      = NULL,
    @EffectiveToUtc    DATETIME2      = NULL,
    @Note              NVARCHAR(300)  = NULL,
    @CreatedBy         NVARCHAR(100)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @SellPrice < 0 OR @BuyPrice < 0
        THROW 50002, N'Giá mua vào và giá bán ra không được nhỏ hơn 0.', 1;

    DECLARE @From DATETIME2 = ISNULL(@EffectiveFromUtc, SYSUTCDATETIME());
    IF @EffectiveToUtc IS NOT NULL AND @EffectiveToUtc < @From
        THROW 50002, N'Thời điểm kết thúc hiệu lực phải sau thời điểm bắt đầu.', 1;

    DECLARE @CleanBranch VARCHAR(50) = NULLIF(UPPER(LTRIM(RTRIM(@BranchCode))), '');

    IF EXISTS (SELECT 1 FROM cat.PriceSchedules WHERE PriceScheduleId = @PriceScheduleId AND OrganizationId = @OrganizationId)
    BEGIN
        UPDATE cat.PriceSchedules
        SET BranchCode        = @CleanBranch,
            IndustryCode      = UPPER(LTRIM(RTRIM(@IndustryCode))),
            ItemCode          = UPPER(LTRIM(RTRIM(@ItemCode))),
            ItemName          = LTRIM(RTRIM(@ItemName)),
            UnitCode          = UPPER(LTRIM(RTRIM(@UnitCode))),
            BuyPrice          = @BuyPrice,
            SellPrice         = @SellPrice,
            GoldPurityPercent = @GoldPurityPercent,
            PricingMode       = UPPER(LTRIM(RTRIM(@PricingMode))),
            EffectiveFromUtc  = @From,
            EffectiveToUtc    = @EffectiveToUtc,
            Note              = @Note,
            IsActive          = 1,
            UpdatedAtUtc      = SYSUTCDATETIME()
        WHERE PriceScheduleId = @PriceScheduleId AND OrganizationId = @OrganizationId;
    END
    ELSE
    BEGIN
        INSERT INTO cat.PriceSchedules (
            PriceScheduleId, OrganizationId, BranchCode, IndustryCode, ItemCode, ItemName, UnitCode,
            BuyPrice, SellPrice, GoldPurityPercent, PricingMode, EffectiveFromUtc, EffectiveToUtc, Note, IsActive, CreatedBy, CreatedAtUtc
        )
        VALUES (
            @PriceScheduleId, @OrganizationId, @CleanBranch, UPPER(LTRIM(RTRIM(@IndustryCode))),
            UPPER(LTRIM(RTRIM(@ItemCode))), LTRIM(RTRIM(@ItemName)), UPPER(LTRIM(RTRIM(@UnitCode))),
            @BuyPrice, @SellPrice, @GoldPurityPercent, UPPER(LTRIM(RTRIM(@PricingMode))),
            @From, @EffectiveToUtc, @Note, 1, @CreatedBy, SYSUTCDATETIME()
        );
    END

    SELECT @PriceScheduleId AS PriceScheduleId;
END
GO

-- 2.15 Safe Acceptance-Test Cleanup SP for Shop_CatalogDb (strictly refuses non-test prefixes)
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_AcceptanceTest_Cleanup
    @TestPrefix VARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Pfx VARCHAR(30) = UPPER(LTRIM(RTRIM(ISNULL(@TestPrefix, ''))));
    IF @Pfx NOT LIKE 'ACC-MSC-%' AND @Pfx NOT LIKE 'TEST-MSC-%'
        THROW 50002, N'Chỉ cho phép dọn dữ liệu kiểm thử có tiền tố ACC-MSC- hoặc TEST-MSC-.', 1;

    BEGIN TRAN;

    DECLARE @ProdIds TABLE (ProductId UNIQUEIDENTIFIER PRIMARY KEY);
    INSERT INTO @ProdIds (ProductId)
    SELECT ProductId
    FROM cat.Products
    WHERE UPPER(ProductCode) LIKE @Pfx + '%'
       OR UPPER(ISNULL(ShortName, '')) LIKE @Pfx + '%'
       OR UPPER(ISNULL(ManufacturerPartNo, '')) LIKE @Pfx + '%';

    DECLARE @VarIds TABLE (ProductVariantId UNIQUEIDENTIFIER PRIMARY KEY);
    INSERT INTO @VarIds (ProductVariantId)
    SELECT ProductVariantId FROM cat.ProductVariants WHERE ProductId IN (SELECT ProductId FROM @ProdIds);

    DELETE FROM cat.CatalogCodeAssignments
    WHERE ProductId IN (SELECT ProductId FROM @ProdIds)
       OR UPPER(CodeValue) LIKE @Pfx + '%'
       OR UPPER(ISNULL(Reason, '')) LIKE '%' + @Pfx + '%';

    DELETE FROM cat.BranchVariantCatalogs
    WHERE ProductId IN (SELECT ProductId FROM @ProdIds)
       OR UPPER(BranchCode) LIKE @Pfx + '%';

    DELETE FROM cat.ProductVariantPricing
    WHERE ProductVariantId IN (SELECT ProductVariantId FROM @VarIds)
       OR UPPER(ISNULL(BranchCode, '')) LIKE @Pfx + '%';

    DELETE FROM cat.ProductUnitConversions WHERE ProductId IN (SELECT ProductId FROM @ProdIds);
    DELETE FROM cat.ProductImages WHERE ProductId IN (SELECT ProductId FROM @ProdIds);
    DELETE FROM cat.ProductVariantImages WHERE ProductVariantId IN (SELECT ProductVariantId FROM @VarIds);
    DELETE FROM cat.ProductAttributeMappings WHERE ProductId IN (SELECT ProductId FROM @ProdIds);
    DELETE FROM cat.ProductVariantAttributeMappings WHERE ProductVariantId IN (SELECT ProductVariantId FROM @VarIds);
    DELETE FROM cat.ProductVariantAttributeValues WHERE ProductVariantId IN (SELECT ProductVariantId FROM @VarIds);
    DELETE FROM cat.ProductVariants WHERE ProductId IN (SELECT ProductId FROM @ProdIds);
    DELETE FROM cat.Products WHERE ProductId IN (SELECT ProductId FROM @ProdIds);

    DELETE FROM cat.PriceSchedules WHERE UPPER(ItemCode) LIKE @Pfx + '%' OR UPPER(ISNULL(BranchCode, '')) LIKE @Pfx + '%';
    DELETE FROM cat.PricingFormulas WHERE UPPER(FormulaCode) LIKE @Pfx + '%';
    DELETE FROM cat.Categories WHERE UPPER(CategoryCode) LIKE @Pfx + '%';

    COMMIT TRAN;

    SELECT (SELECT COUNT(*) FROM @ProdIds) AS CleanedProducts, @Pfx AS TestPrefix;
END
GO

/* =========================================================================================================
   PART 3: Shop_OrderDb — TRANSACTION SNAPSHOTS, BUYBACK/TRADE-IN & IMMUTABLE LINE DETAILS
   ========================================================================================================= */
USE [Shop_OrderDb];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF COL_LENGTH('ord.SalesOrders', 'BranchCode') IS NULL
    ALTER TABLE ord.SalesOrders ADD BranchCode VARCHAR(50) NULL;
IF COL_LENGTH('ord.SalesOrders', 'TransactionType') IS NULL
    ALTER TABLE ord.SalesOrders ADD TransactionType VARCHAR(20) NOT NULL CONSTRAINT DF_ord_SalesOrders_TxnType DEFAULT ('SALE');
IF COL_LENGTH('ord.SalesOrders', 'BuybackTotal') IS NULL
    ALTER TABLE ord.SalesOrders ADD BuybackTotal DECIMAL(18,2) NOT NULL CONSTRAINT DF_ord_SalesOrders_BuybackTotal DEFAULT (0);
IF COL_LENGTH('ord.SalesOrders', 'NetSettlementAmount') IS NULL
    ALTER TABLE ord.SalesOrders ADD NetSettlementAmount DECIMAL(18,2) NOT NULL CONSTRAINT DF_ord_SalesOrders_NetSettle DEFAULT (0);
GO

IF COL_LENGTH('ord.SalesOrderLines', 'LineType') IS NULL
    ALTER TABLE ord.SalesOrderLines ADD LineType VARCHAR(20) NOT NULL CONSTRAINT DF_ord_OrderLines_LineType DEFAULT ('SALE');
IF COL_LENGTH('ord.SalesOrderLines', 'BaseUnitCodeSnapshot') IS NULL
    ALTER TABLE ord.SalesOrderLines ADD BaseUnitCodeSnapshot VARCHAR(30) NULL;
IF COL_LENGTH('ord.SalesOrderLines', 'BaseQtySnapshot') IS NULL
    ALTER TABLE ord.SalesOrderLines ADD BaseQtySnapshot DECIMAL(18,6) NULL;
IF COL_LENGTH('ord.SalesOrderLines', 'ConversionFactorSnapshot') IS NULL
    ALTER TABLE ord.SalesOrderLines ADD ConversionFactorSnapshot DECIMAL(18,6) NOT NULL CONSTRAINT DF_ord_OrderLines_ConvFactor DEFAULT (1);
IF COL_LENGTH('ord.SalesOrderLines', 'PricingModeSnapshot') IS NULL
    ALTER TABLE ord.SalesOrderLines ADD PricingModeSnapshot VARCHAR(30) NOT NULL CONSTRAINT DF_ord_OrderLines_PricingMode DEFAULT ('FIXED');
IF COL_LENGTH('ord.SalesOrderLines', 'PricingParametersJson') IS NULL
    ALTER TABLE ord.SalesOrderLines ADD PricingParametersJson NVARCHAR(MAX) NULL;
IF COL_LENGTH('ord.SalesOrderLines', 'MatchedCodeSnapshot') IS NULL
    ALTER TABLE ord.SalesOrderLines ADD MatchedCodeSnapshot VARCHAR(80) NULL;
IF COL_LENGTH('ord.SalesOrderLines', 'UnitCostSnapshot') IS NULL
    ALTER TABLE ord.SalesOrderLines ADD UnitCostSnapshot DECIMAL(18,4) NULL;
GO

-- Backfill NetSettlementAmount on existing orders where 0 and GrandTotal > 0
UPDATE ord.SalesOrders
SET NetSettlementAmount = GrandTotal - BuybackTotal
WHERE NetSettlementAmount = 0 AND GrandTotal > 0;
GO

-- Drop procedure dependent on ord.tt_SalesOrderLine before upgrading the TVP
IF OBJECT_ID('ord.usp_Order_Create', 'P') IS NOT NULL DROP PROCEDURE ord.usp_Order_Create;
GO

IF TYPE_ID('ord.tt_SalesOrderLine') IS NOT NULL DROP TYPE ord.tt_SalesOrderLine;
GO

CREATE TYPE ord.tt_SalesOrderLine AS TABLE
(
    OrderLineId              UNIQUEIDENTIFIER NOT NULL,
    LineNumber               INT              NOT NULL,
    WarehouseRef             VARCHAR(50)      NOT NULL,
    ProductRef               UNIQUEIDENTIFIER NOT NULL,
    VariantRef               UNIQUEIDENTIFIER NOT NULL,
    SkuCode                  VARCHAR(50)      NOT NULL,
    ProductNameSnapshot      NVARCHAR(200)    NOT NULL,
    UnitCodeSnapshot         VARCHAR(30)      NOT NULL,
    Qty                      DECIMAL(18,3)    NOT NULL,
    OriginalUnitPrice        DECIMAL(18,2)    NOT NULL,
    UnitPrice                DECIMAL(18,2)    NOT NULL,
    LineDiscount             DECIMAL(18,2)    NOT NULL,
    AllocatedOrderDiscount   DECIMAL(18,2)    NOT NULL,
    TaxRate                  DECIMAL(5,2)     NOT NULL,
    TaxAmount                DECIMAL(18,2)    NOT NULL,
    LineTotal                DECIMAL(18,2)    NOT NULL,
    ReserveMessageId         UNIQUEIDENTIFIER NULL,
    LineType                 VARCHAR(20)      NOT NULL,
    BaseUnitCodeSnapshot     VARCHAR(30)      NULL,
    BaseQtySnapshot          DECIMAL(18,6)    NULL,
    ConversionFactorSnapshot DECIMAL(18,6)    NOT NULL,
    PricingModeSnapshot      VARCHAR(30)      NOT NULL,
    PricingParametersJson    NVARCHAR(MAX)    NULL,
    UnitCostSnapshot         DECIMAL(18,4)    NULL,
    MatchedCodeSnapshot      VARCHAR(80)      NULL
);
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE PROCEDURE ord.usp_Order_Create
    @OrderId             UNIQUEIDENTIFIER,
    @OrderNo             VARCHAR(50),
    @IdempotencyKey      UNIQUEIDENTIFIER,
    @OriginalOrderId     UNIQUEIDENTIFIER = NULL,
    @Channel             VARCHAR(20),
    @OrganizationId      UNIQUEIDENTIFIER,
    @BranchCode          VARCHAR(50)      = NULL,
    @WarehouseRef        VARCHAR(50),
    @TransactionType     VARCHAR(20)      = 'SALE',
    @CustomerRef         VARCHAR(100)     = NULL,
    @CustomerName        NVARCHAR(200)    = NULL,
    @CustomerPhone       VARCHAR(30)      = NULL,
    @ShippingAddress     NVARCHAR(500)    = NULL,
    @CurrencyCode        VARCHAR(10),
    @ExchangeRate        DECIMAL(18,6),
    @SubTotal            DECIMAL(18,2),
    @LineDiscountTotal   DECIMAL(18,2),
    @OrderDiscountAmount DECIMAL(18,2),
    @ShippingFee         DECIMAL(18,2),
    @TaxAmount           DECIMAL(18,2),
    @GrandTotal          DECIMAL(18,2),
    @BuybackTotal        DECIMAL(18,2)    = 0,
    @NetSettlementAmount DECIMAL(18,2)    = NULL,
    @ExpiresAtUtc        DATETIME2(0)     = NULL,
    @PromotionCode       VARCHAR(50)      = NULL,
    @Notes               NVARCHAR(1000)   = NULL,
    @CreatedBy           VARCHAR(100)     = 'system',
    @Lines               ord.tt_SalesOrderLine READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM @Lines)
        THROW 50002, N'Đơn hàng phải có ít nhất 1 dòng sản phẩm.', 1;

    IF EXISTS (SELECT 1 FROM @Lines WHERE ProductRef = '00000000-0000-0000-0000-000000000000' OR VariantRef = '00000000-0000-0000-0000-000000000000')
        THROW 50002, N'Mỗi dòng đơn hàng bắt buộc truyền đúng định danh ProductRef và VariantRef hợp lệ.', 1;

    DECLARE @TxnType VARCHAR(20) = UPPER(ISNULL(NULLIF(LTRIM(RTRIM(@TransactionType)), ''), 'SALE'));
    IF @TxnType NOT IN ('SALE', 'BUYBACK', 'TRADE_IN')
        THROW 50002, N'TransactionType chỉ chấp nhận SALE, BUYBACK hoặc TRADE_IN.', 1;

    DECLARE @EffNet DECIMAL(18,2) = ISNULL(@NetSettlementAmount, @GrandTotal - ISNULL(@BuybackTotal, 0));
    DECLARE @CleanBranch VARCHAR(50) = NULLIF(UPPER(LTRIM(RTRIM(@BranchCode))), '');
    DECLARE @InitStatus VARCHAR(30) = CASE WHEN @TxnType = 'BUYBACK' THEN 'COMPLETED' ELSE 'RESERVED' END;

    BEGIN TRAN;

    INSERT INTO ord.SalesOrders
    (
        OrderId, OrderNo, IdempotencyKey, OriginalOrderId, Channel, OrganizationId, BranchCode, WarehouseRef,
        TransactionType, CustomerRef, CustomerName, CustomerPhone, ShippingAddress,
        OrderStatus, PaymentStatus, CurrencyCode, ExchangeRate,
        SubTotal, LineDiscountTotal, OrderDiscountAmount, ShippingFee, TaxAmount, GrandTotal,
        BuybackTotal, NetSettlementAmount,
        ExpiresAtUtc, Notes, CreatedBy
    )
    VALUES
    (
        @OrderId, @OrderNo, @IdempotencyKey, @OriginalOrderId, @Channel, @OrganizationId, @CleanBranch, @WarehouseRef,
        @TxnType, @CustomerRef, @CustomerName, @CustomerPhone, @ShippingAddress,
        @InitStatus, 'UNPAID', @CurrencyCode, @ExchangeRate,
        @SubTotal, @LineDiscountTotal, @OrderDiscountAmount, @ShippingFee, @TaxAmount, @GrandTotal,
        ISNULL(@BuybackTotal, 0), @EffNet,
        @ExpiresAtUtc, @Notes, ISNULL(@CreatedBy, 'system')
    );

    INSERT INTO ord.SalesOrderLines
    (
        OrderLineId, OrderId, LineNumber, WarehouseRef, ProductRef, VariantRef, SkuCode,
        ProductNameSnapshot, UnitCodeSnapshot, Qty, OriginalUnitPrice, UnitPrice,
        LineDiscount, AllocatedOrderDiscount, TaxRate, TaxAmount, LineTotal, ReserveMessageId,
        LineType, BaseUnitCodeSnapshot, BaseQtySnapshot, ConversionFactorSnapshot,
        PricingModeSnapshot, PricingParametersJson, UnitCostSnapshot, MatchedCodeSnapshot
    )
    SELECT
        l.OrderLineId, @OrderId, l.LineNumber, l.WarehouseRef, l.ProductRef, l.VariantRef, l.SkuCode,
        l.ProductNameSnapshot, l.UnitCodeSnapshot, l.Qty, l.OriginalUnitPrice, l.UnitPrice,
        l.LineDiscount, l.AllocatedOrderDiscount, l.TaxRate, l.TaxAmount, l.LineTotal, l.ReserveMessageId,
        ISNULL(NULLIF(UPPER(l.LineType), ''), 'SALE'),
        ISNULL(l.BaseUnitCodeSnapshot, l.UnitCodeSnapshot),
        ISNULL(l.BaseQtySnapshot, l.Qty * CASE WHEN l.ConversionFactorSnapshot > 0 THEN l.ConversionFactorSnapshot ELSE 1 END),
        CASE WHEN l.ConversionFactorSnapshot > 0 THEN l.ConversionFactorSnapshot ELSE 1 END,
        ISNULL(NULLIF(UPPER(l.PricingModeSnapshot), ''), 'FIXED'),
        l.PricingParametersJson,
        l.UnitCostSnapshot,
        l.MatchedCodeSnapshot
    FROM @Lines l;

    IF NULLIF(LTRIM(RTRIM(@PromotionCode)), '') IS NOT NULL AND @OrderDiscountAmount > 0
    BEGIN
        INSERT INTO ord.OrderPromotions (OrderPromotionId, OrderId, PromotionCode, DiscountScope, DiscountAmount)
        VALUES (NEWID(), @OrderId, LTRIM(RTRIM(@PromotionCode)), 'ORDER', @OrderDiscountAmount);
    END

    INSERT INTO ord.OrderStatusHistories (OrderId, FromStatus, ToStatus, Reason, ChangedBy)
    VALUES (
        @OrderId,
        NULL,
        @InitStatus,
        CASE @TxnType
            WHEN 'BUYBACK'  THEN N'Chốt phiếu thu mua theo BuyPrice thành công'
            WHEN 'TRADE_IN' THEN N'Chốt giao dịch thu đổi (bán mới & thu mua cũ) thành công'
            ELSE N'Tạo đơn và giữ chỗ tồn kho thành công'
        END,
        ISNULL(@CreatedBy, 'system')
    );

    COMMIT TRAN;
END
GO

-- Safe Acceptance-Test Cleanup SP for Shop_OrderDb
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE ord.usp_AcceptanceTest_Cleanup
    @TestPrefix VARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Pfx VARCHAR(30) = UPPER(LTRIM(RTRIM(ISNULL(@TestPrefix, ''))));
    IF @Pfx NOT LIKE 'ACC-MSC-%' AND @Pfx NOT LIKE 'TEST-MSC-%'
        THROW 50002, N'Chỉ cho phép dọn dữ liệu kiểm thử có tiền tố ACC-MSC- hoặc TEST-MSC-.', 1;

    BEGIN TRAN;

    DECLARE @OrdIds TABLE (OrderId UNIQUEIDENTIFIER PRIMARY KEY);
    INSERT INTO @OrdIds (OrderId)
    SELECT DISTINCT o.OrderId
    FROM ord.SalesOrders o
    LEFT JOIN ord.SalesOrderLines l ON l.OrderId = o.OrderId
    WHERE UPPER(ISNULL(o.Notes, '')) LIKE '%' + @Pfx + '%'
       OR UPPER(ISNULL(o.BranchCode, '')) LIKE @Pfx + '%'
       OR UPPER(ISNULL(o.CustomerRef, '')) LIKE @Pfx + '%'
       OR UPPER(ISNULL(l.SkuCode, '')) LIKE @Pfx + '%'
       OR UPPER(ISNULL(l.MatchedCodeSnapshot, '')) LIKE @Pfx + '%';

    DELETE FROM ord.PaymentRefunds WHERE OrderId IN (SELECT OrderId FROM @OrdIds);
    DELETE FROM ord.Payments WHERE OrderId IN (SELECT OrderId FROM @OrdIds);
    DELETE FROM ord.SalesReturnLines WHERE ReturnId IN (SELECT ReturnId FROM ord.SalesReturns WHERE OrderId IN (SELECT OrderId FROM @OrdIds));
    DELETE FROM ord.SalesReturns WHERE OrderId IN (SELECT OrderId FROM @OrdIds);
    DELETE FROM ord.ShipmentLines WHERE ShipmentId IN (SELECT ShipmentId FROM ord.Shipments WHERE OrderId IN (SELECT OrderId FROM @OrdIds));
    DELETE FROM ord.Shipments WHERE OrderId IN (SELECT OrderId FROM @OrdIds);
    DELETE FROM ord.SalesInvoices WHERE OrderId IN (SELECT OrderId FROM @OrdIds);
    DELETE FROM ord.OrderPromotions WHERE OrderId IN (SELECT OrderId FROM @OrdIds);
    DELETE FROM ord.OrderStatusHistories WHERE OrderId IN (SELECT OrderId FROM @OrdIds);
    DELETE FROM ord.SalesOrderLines WHERE OrderId IN (SELECT OrderId FROM @OrdIds);
    DELETE FROM ord.SalesOrders WHERE OrderId IN (SELECT OrderId FROM @OrdIds);

    COMMIT TRAN;

    SELECT (SELECT COUNT(*) FROM @OrdIds) AS CleanedOrders, @Pfx AS TestPrefix;
END
GO

/* =========================================================================================================
   PART 4: Shop_InventoryDb — BRANCH MAPPING, BUYBACK RECEIVE (WITH MWAC COST) & TEST CLEANUP
   ========================================================================================================= */
USE [Shop_InventoryDb];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF COL_LENGTH('inv.Warehouses', 'BranchCode') IS NULL
    ALTER TABLE inv.Warehouses ADD BranchCode VARCHAR(50) NULL;
GO

-- Buyback / Trade-In inbound stock with exact BuyPrice as unit cost (MWAC update)
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE inv.usp_InventoryBalance_BuybackReceive
    @RefNo          VARCHAR(60),
    @OrganizationId UNIQUEIDENTIFIER,
    @WarehouseRef   VARCHAR(50),
    @ProductRef     UNIQUEIDENTIFIER,
    @VariantRef     UNIQUEIDENTIFIER,
    @SkuCode        VARCHAR(50),
    @ProductName    NVARCHAR(200),
    @UnitCode       VARCHAR(30)   = 'CHI',
    @Qty            DECIMAL(18,3),
    @UnitCost       DECIMAL(18,4),
    @Reason         NVARCHAR(300) = N'Thu mua / Thu đổi tại quầy POS'
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Qty <= 0
        THROW 50002, N'Số lượng thu mua nhập kho phải lớn hơn 0.', 1;
    IF @UnitCost < 0
        THROW 50002, N'Đơn giá thu mua (BuyPrice) không được âm.', 1;

    DECLARE @WhId UNIQUEIDENTIFIER;
    SELECT TOP 1 @WhId = WarehouseId
    FROM inv.Warehouses
    WHERE WarehouseCode = @WarehouseRef
      AND OrganizationId = @OrganizationId
      AND IsActive = 1;

    IF @WhId IS NULL
        THROW 50001, N'Không tìm thấy kho hàng thuộc tổ chức hiện hành để nhập hàng thu mua.', 1;

    DECLARE @LocId UNIQUEIDENTIFIER = (
        SELECT TOP 1 LocationId FROM inv.StorageLocations WHERE WarehouseId = @WhId AND IsActive = 1 ORDER BY SequenceNo, LocationCode
    );
    DECLARE @LocKey UNIQUEIDENTIFIER = ISNULL(@LocId, '00000000-0000-0000-0000-000000000000');
    DECLARE @StockUnitRef UNIQUEIDENTIFIER = '00000000-0000-0000-0000-000000000001';

    BEGIN TRAN;

    DECLARE @BalId UNIQUEIDENTIFIER;
    SELECT TOP 1 @BalId = InventoryBalanceId
    FROM inv.InventoryBalances WITH (UPDLOCK, HOLDLOCK)
    WHERE WarehouseId = @WhId AND VariantRef = @VariantRef AND OrganizationId = @OrganizationId
    ORDER BY QtyOnHand DESC;

    IF @BalId IS NOT NULL
    BEGIN
        UPDATE inv.InventoryBalances
        SET AvgCost = CASE
                          WHEN (QtyOnHand + @Qty) > 0
                              THEN CAST(((QtyOnHand * ISNULL(AvgCost, 0)) + (@Qty * @UnitCost)) / (QtyOnHand + @Qty) AS DECIMAL(18,4))
                          ELSE @UnitCost
                      END,
            QtyOnHand      = QtyOnHand + @Qty,
            LastTxnDateUtc = SYSUTCDATETIME(),
            LastReasonCode = 'POS_BUYBACK',
            UpdatedAt      = SYSUTCDATETIME()
        WHERE InventoryBalanceId = @BalId;
    END
    ELSE
    BEGIN
        DECLARE @SnapshotId UNIQUEIDENTIFIER;
        SELECT TOP 1 @SnapshotId = VariantSnapshotId
        FROM inv.CatalogVariantSnapshots
        WHERE ProductVariantId = @VariantRef;

        IF @SnapshotId IS NULL
        BEGIN
            SET @SnapshotId = @VariantRef;
            INSERT INTO inv.CatalogVariantSnapshots
            (
                VariantSnapshotId, ProductId, ProductVariantId, ProductCode, VariantCode, SKU, Barcode,
                ProductNameSnapshot, VariantNameSnapshot, BaseUnitCode, HasConversion, IsActive
            )
            VALUES
            (
                @SnapshotId, @ProductRef, @VariantRef, @SkuCode, @SkuCode, @SkuCode, NULL,
                @ProductName, @ProductName, @UnitCode, 0, 1
            );
        END

        SET @BalId = NEWID();
        INSERT INTO inv.InventoryBalances
        (
            InventoryBalanceId, OrganizationId, WarehouseId, LocationId, VariantSnapshotId, ProductRef, VariantRef, StockUnitRef,
            ProductCodeSnapshot, ProductNameSnapshot, VariantCodeSnapshot, VariantNameSnapshot,
            SKUCodeSnapshot, BaseUnitCodeSnapshot, StockUnitCodeSnapshot,
            QtyOnHand, QtyReserved, QtyAllocated, QtyBlocked, QtyDamaged, QtyInTransit, QtyInbound,
            AvgCost, LastTxnDateUtc, LastReasonCode, CreatedAt, UpdatedAt
        )
        VALUES
        (
            @BalId, @OrganizationId, @WhId, @LocId, @SnapshotId, @ProductRef, @VariantRef, @StockUnitRef,
            @SkuCode, @ProductName, @SkuCode, @ProductName,
            @SkuCode, @UnitCode, @UnitCode,
            @Qty, 0, 0, 0, 0, 0, 0,
            @UnitCost, SYSUTCDATETIME(), 'POS_BUYBACK', SYSUTCDATETIME(), SYSUTCDATETIME()
        );
    END

    COMMIT TRAN;

    SELECT @BalId AS InventoryBalanceId, @WhId AS WarehouseId, @VariantRef AS VariantRef, @Qty AS ReceivedQty, @UnitCost AS UnitCost;
END
GO

-- Safe Acceptance-Test Cleanup SP for Shop_InventoryDb
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE inv.usp_AcceptanceTest_Cleanup
    @TestPrefix VARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Pfx VARCHAR(30) = UPPER(LTRIM(RTRIM(ISNULL(@TestPrefix, ''))));
    IF @Pfx NOT LIKE 'ACC-MSC-%' AND @Pfx NOT LIKE 'TEST-MSC-%'
        THROW 50002, N'Chỉ cho phép dọn dữ liệu kiểm thử có tiền tố ACC-MSC- hoặc TEST-MSC-.', 1;

    BEGIN TRAN;

    DECLARE @WhIds TABLE (WarehouseId UNIQUEIDENTIFIER PRIMARY KEY);
    INSERT INTO @WhIds (WarehouseId)
    SELECT WarehouseId FROM inv.Warehouses
    WHERE UPPER(WarehouseCode) LIKE @Pfx + '%' OR UPPER(ISNULL(BranchCode, '')) LIKE @Pfx + '%';

    DELETE FROM inv.InventoryBalances
    WHERE WarehouseId IN (SELECT WarehouseId FROM @WhIds)
       OR UPPER(ISNULL(SKUCodeSnapshot, '')) LIKE @Pfx + '%'
       OR UPPER(ISNULL(ProductCodeSnapshot, '')) LIKE @Pfx + '%';

    DELETE FROM inv.CatalogVariantSnapshots
    WHERE UPPER(ISNULL(SKU, '')) LIKE @Pfx + '%'
       OR UPPER(ISNULL(ProductCode, '')) LIKE @Pfx + '%';

    DELETE FROM inv.StorageLocations WHERE WarehouseId IN (SELECT WarehouseId FROM @WhIds);
    DELETE FROM inv.Warehouses WHERE WarehouseId IN (SELECT WarehouseId FROM @WhIds);

    COMMIT TRAN;

    SELECT (SELECT COUNT(*) FROM @WhIds) AS CleanedWarehouses, @Pfx AS TestPrefix;
END
GO

PRINT N'=== V6.5 Multi-Store Shared Catalog, Scoped Codes & Formula/Trade-In Migration Deployed Successfully ===';
GO
