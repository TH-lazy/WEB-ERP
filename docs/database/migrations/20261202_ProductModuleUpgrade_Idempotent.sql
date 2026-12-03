/* ============================================================================
   ERP ELITE — Product Module Upgrade (Idempotent, Zero-Downtime SQL Migration)
   Date: 2026-12-02 (Hardened: 2026-12-03)
   Architecture Compliance:
     - 100% Stored Procedure architecture (tuân thủ CONTRACT02 — Zero Inline T-SQL).
     - Hoàn toàn Idempotent (CREATE TABLE IF NOT EXISTS + CREATE OR ALTER PROCEDURE).
     - KHÔNG có thao tác phá hủy dữ liệu (không DROP/TRUNCATE/ALTER destructive).
     - Tương thích sqlcmd mặc định (không cần cờ -I) nhờ tường minh
       SET ANSI_NULLS ON & SET QUOTED_IDENTIFIER ON ở đầu mỗi batch.
   Scope:
     1. Shop_CatalogDb:
        - Bảng cat.StorefrontDisplayConfigs + UX_StorefrontDisplayConfigs_Org_Industry
        - Index IX_ProductImages_Product_Active_Order (chỉ tạo nếu chưa có
          IX_cat_ProductImages_Product_Order trên runtime DB)
        - 6 Stored Procedures:
          cat.usp_ProductImage_GetByProduct
          cat.usp_ProductImage_Add
          cat.usp_ProductImage_Reorder
          cat.usp_ProductImage_Deactivate
          cat.usp_StorefrontDisplayConfig_Get
          cat.usp_StorefrontDisplayConfig_Upsert
     2. Shop_InventoryDb:
        - Index IX_StorageLocations_Warehouse_Active_Code
        - Index IX_InventoryBalances_Org_ProductRef
        - 5 Stored Procedures:
          inv.usp_StorageLocation_GetAll
          inv.usp_StorageLocation_Upsert
          inv.usp_ProductLocation_GetByRef
          inv.usp_Warehouse_GetCodeById
          inv.usp_InventoryBalance_AssignLocation (ACID + UPDLOCK, HOLDLOCK,
            tách biệt tuyệt đối theo StockUnitRef, bảo toàn QtyAllocated/QtyBlocked
            và tính lại giá vốn bình quân gia quyền MWAC khi gộp kệ)
   ============================================================================ */

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-------------------------------------------------------------------------------
-- PART 1: Shop_CatalogDb
-------------------------------------------------------------------------------
USE [Shop_CatalogDb];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'cat.StorefrontDisplayConfigs', N'U') IS NULL
BEGIN
    CREATE TABLE cat.StorefrontDisplayConfigs (
        ConfigId       UNIQUEIDENTIFIER NOT NULL
            CONSTRAINT PK_StorefrontDisplayConfigs PRIMARY KEY DEFAULT NEWID(),
        OrganizationId UNIQUEIDENTIFIER NOT NULL,
        IndustryCode   VARCHAR(50)      NOT NULL,
        LayoutPreset   VARCHAR(40)      NOT NULL
            CONSTRAINT DF_StorefrontDisplayConfigs_LayoutPreset DEFAULT ('STANDARD'),
        ConfigJson     NVARCHAR(MAX)    NOT NULL,
        IsActive       BIT              NOT NULL
            CONSTRAINT DF_StorefrontDisplayConfigs_IsActive DEFAULT ((1)),
        UpdatedBy      NVARCHAR(100)    NULL,
        CreatedAtUtc   DATETIME2(7)     NOT NULL
            CONSTRAINT DF_StorefrontDisplayConfigs_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc   DATETIME2(7)     NOT NULL
            CONSTRAINT DF_StorefrontDisplayConfigs_UpdatedAtUtc DEFAULT (SYSUTCDATETIME())
    );
END
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'UX_StorefrontDisplayConfigs_Org_Industry'
      AND object_id = OBJECT_ID(N'cat.StorefrontDisplayConfigs')
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_StorefrontDisplayConfigs_Org_Industry
        ON cat.StorefrontDisplayConfigs (OrganizationId, IndustryCode);
END
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- Tránh tạo trùng index cùng key (ProductId, IsActive, DisplayOrder) khi runtime
-- đã có sẵn IX_cat_ProductImages_Product_Order trên bảng cat.ProductImages (~96k dòng).
IF OBJECT_ID(N'cat.ProductImages', N'U') IS NOT NULL
AND NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'cat.ProductImages')
      AND name IN (N'IX_cat_ProductImages_Product_Order', N'IX_ProductImages_Product_Active_Order')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_ProductImages_Product_Active_Order
        ON cat.ProductImages (ProductId, IsActive, DisplayOrder)
        INCLUDE (ImageUrl, CreatedAt, UpdatedAt);
END
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_ProductImage_GetByProduct
    @ProductId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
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
    @SetAsPrimary   BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NULLIF(LTRIM(RTRIM(@ImageUrl)), '') IS NULL
        THROW 50002, N'URL hình ảnh sản phẩm không được để trống.', 1;

    IF NOT EXISTS (SELECT 1 FROM cat.Products WHERE ProductId = @ProductId)
        THROW 50001, N'Không tìm thấy sản phẩm để thêm hình ảnh.', 1;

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
    @OrderedIdsJson NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS (SELECT 1 FROM cat.Products WHERE ProductId = @ProductId)
        THROW 50001, N'Không tìm thấy sản phẩm để sắp xếp hình ảnh.', 1;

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

    EXEC cat.usp_ProductImage_GetByProduct @ProductId = @ProductId;
END
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_ProductImage_Deactivate
    @ProductId      UNIQUEIDENTIFIER,
    @ProductImageId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE cat.ProductImages
    SET IsActive = 0,
        UpdatedAt = SYSUTCDATETIME()
    WHERE ProductId = @ProductId
      AND ProductImageId = @ProductImageId
      AND IsActive = 1;

    SELECT @@ROWCOUNT AS AffectedRows;
END
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_StorefrontDisplayConfig_Get
    @OrganizationId UNIQUEIDENTIFIER,
    @IndustryCode   VARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP 1 ConfigId, OrganizationId, IndustryCode, LayoutPreset, ConfigJson, IsActive, UpdatedBy, UpdatedAtUtc
    FROM cat.StorefrontDisplayConfigs
    WHERE OrganizationId = @OrganizationId
      AND IndustryCode = @IndustryCode
      AND IsActive = 1;
END
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE cat.usp_StorefrontDisplayConfig_Upsert
    @ConfigId       UNIQUEIDENTIFIER,
    @OrganizationId UNIQUEIDENTIFIER,
    @IndustryCode   VARCHAR(50),
    @LayoutPreset   VARCHAR(40),
    @ConfigJson     NVARCHAR(MAX),
    @UpdatedBy      NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NULLIF(LTRIM(RTRIM(@IndustryCode)), '') IS NULL
        THROW 50002, N'Mã ngành hàng (IndustryCode) không được để trống.', 1;

    IF @ConfigJson IS NULL OR ISJSON(@ConfigJson) <> 1
        THROW 50002, N'Cấu hình hiển thị Storefront (ConfigJson) phải là chuỗi JSON hợp lệ.', 1;

    BEGIN TRAN;
    IF EXISTS (
        SELECT 1 FROM cat.StorefrontDisplayConfigs WITH (UPDLOCK, HOLDLOCK)
        WHERE OrganizationId = @OrganizationId AND IndustryCode = @IndustryCode
    )
    BEGIN
        UPDATE cat.StorefrontDisplayConfigs
        SET LayoutPreset = @LayoutPreset,
            ConfigJson = @ConfigJson,
            IsActive = 1,
            UpdatedBy = @UpdatedBy,
            UpdatedAtUtc = SYSUTCDATETIME()
        WHERE OrganizationId = @OrganizationId AND IndustryCode = @IndustryCode;
    END
    ELSE
    BEGIN
        INSERT INTO cat.StorefrontDisplayConfigs
            (ConfigId, OrganizationId, IndustryCode, LayoutPreset, ConfigJson, IsActive, UpdatedBy, CreatedAtUtc, UpdatedAtUtc)
        VALUES
            (@ConfigId, @OrganizationId, @IndustryCode, @LayoutPreset, @ConfigJson, 1, @UpdatedBy, SYSUTCDATETIME(), SYSUTCDATETIME());
    END
    COMMIT TRAN;

    SELECT TOP 1 ConfigId, OrganizationId, IndustryCode, LayoutPreset, ConfigJson, IsActive, UpdatedBy, UpdatedAtUtc
    FROM cat.StorefrontDisplayConfigs
    WHERE OrganizationId = @OrganizationId AND IndustryCode = @IndustryCode;
END
GO

-------------------------------------------------------------------------------
-- PART 2: Shop_InventoryDb
-------------------------------------------------------------------------------
USE [Shop_InventoryDb];
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'inv.StorageLocations', N'U') IS NOT NULL
AND NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_StorageLocations_Warehouse_Active_Code'
      AND object_id = OBJECT_ID(N'inv.StorageLocations')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_StorageLocations_Warehouse_Active_Code
        ON inv.StorageLocations (WarehouseId, IsActive, LocationCode)
        INCLUDE (LocationName, LocationType, SequenceNo, IsPickable, IsSellable, IsQuarantine);
END
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'inv.InventoryBalances', N'U') IS NOT NULL
AND NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_InventoryBalances_Org_ProductRef'
      AND object_id = OBJECT_ID(N'inv.InventoryBalances')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_InventoryBalances_Org_ProductRef
        ON inv.InventoryBalances (OrganizationId, ProductRef, WarehouseId)
        INCLUDE (VariantRef, LocationId, StockUnitRef, SKUCodeSnapshot, QtyOnHand, QtyReserved, QtyAvailable);
END
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE inv.usp_StorageLocation_GetAll
    @OrganizationId  UNIQUEIDENTIFIER = NULL,
    @WarehouseId     UNIQUEIDENTIFIER = NULL,
    @IncludeInactive BIT = 0
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        l.LocationId,
        l.WarehouseId,
        w.WarehouseCode,
        w.WarehouseName,
        l.LocationCode,
        l.LocationName,
        l.LocationType,
        l.ParentLocationId,
        l.SequenceNo,
        l.IsPickable,
        l.IsSellable,
        l.IsQuarantine,
        l.IsActive,
        COUNT(DISTINCT CASE WHEN b.QtyOnHand > 0 THEN b.VariantRef END) AS SkuCount,
        ISNULL(SUM(b.QtyOnHand), 0) AS TotalQtyOnHand
    FROM inv.StorageLocations l
    INNER JOIN inv.Warehouses w ON w.WarehouseId = l.WarehouseId
    LEFT JOIN inv.InventoryBalances b
        ON b.WarehouseId = l.WarehouseId
       AND b.LocationId = l.LocationId
    WHERE (@OrganizationId IS NULL
           OR @OrganizationId = '00000000-0000-0000-0000-000000000000'
           OR w.OrganizationId = @OrganizationId)
      AND (@WarehouseId IS NULL OR l.WarehouseId = @WarehouseId)
      AND (@IncludeInactive = 1 OR l.IsActive = 1)
    GROUP BY
        l.LocationId, l.WarehouseId, w.WarehouseCode, w.WarehouseName,
        l.LocationCode, l.LocationName, l.LocationType, l.ParentLocationId,
        l.SequenceNo, l.IsPickable, l.IsSellable, l.IsQuarantine, l.IsActive
    ORDER BY w.WarehouseCode ASC, ISNULL(l.SequenceNo, 9999) ASC, l.LocationCode ASC;
END
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE inv.usp_StorageLocation_Upsert
    @LocationId       UNIQUEIDENTIFIER = NULL,
    @OrganizationId   UNIQUEIDENTIFIER,
    @WarehouseId      UNIQUEIDENTIFIER,
    @LocationCode     VARCHAR(50),
    @LocationName     NVARCHAR(200),
    @LocationType     VARCHAR(30) = 'SHELF',
    @ParentLocationId UNIQUEIDENTIFIER = NULL,
    @SequenceNo       INT = NULL,
    @IsPickable       BIT = 1,
    @IsSellable       BIT = 1,
    @IsQuarantine     BIT = 0,
    @IsActive         BIT = 1,
    @ActorUsername    VARCHAR(100) = 'system'
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @LocationCode = LTRIM(RTRIM(ISNULL(@LocationCode, '')));
    SET @LocationName = LTRIM(RTRIM(ISNULL(@LocationName, N'')));

    IF @LocationCode = ''
        THROW 50002, N'Mã vị trí kệ (LocationCode) không được để trống.', 1;

    IF @LocationName = N''
        THROW 50002, N'Tên vị trí lưu trữ (LocationName) không được để trống.', 1;

    DECLARE @WhCode VARCHAR(50), @WhName NVARCHAR(200);
    SELECT @WhCode = WarehouseCode, @WhName = WarehouseName
    FROM inv.Warehouses
    WHERE WarehouseId = @WarehouseId
      AND (@OrganizationId = '00000000-0000-0000-0000-000000000000' OR OrganizationId = @OrganizationId);

    IF @WhCode IS NULL
        THROW 50001, N'Không tìm thấy kho hàng thuộc doanh nghiệp hiện hành.', 1;

    IF @ParentLocationId = '00000000-0000-0000-0000-000000000000'
        SET @ParentLocationId = NULL;

    IF @ParentLocationId IS NOT NULL
    BEGIN
        IF @LocationId IS NOT NULL AND @ParentLocationId = @LocationId
            THROW 50002, N'Vị trí cha (ParentLocationId) không được trùng với chính vị trí hiện tại.', 1;

        IF NOT EXISTS (
            SELECT 1
            FROM inv.StorageLocations
            WHERE LocationId = @ParentLocationId
              AND WarehouseId = @WarehouseId
        )
            THROW 50001, N'Không tìm thấy vị trí cha hợp lệ trong cùng kho hàng.', 1;
    END

    BEGIN TRAN;

    IF EXISTS (
        SELECT 1 FROM inv.StorageLocations WITH (UPDLOCK, HOLDLOCK)
        WHERE WarehouseId = @WarehouseId
          AND LocationCode = @LocationCode
          AND (@LocationId IS NULL
               OR @LocationId = '00000000-0000-0000-0000-000000000000'
               OR LocationId <> @LocationId)
    )
    BEGIN
        ROLLBACK TRAN;
        THROW 50003, N'Mã vị trí kệ đã tồn tại trong kho hàng này.', 1;
    END

    DECLARE @TargetId UNIQUEIDENTIFIER;
    IF @LocationId IS NOT NULL AND @LocationId <> '00000000-0000-0000-0000-000000000000'
    BEGIN
        SET @TargetId = @LocationId;
        UPDATE inv.StorageLocations
        SET LocationCode = @LocationCode,
            LocationName = @LocationName,
            LocationType = @LocationType,
            ParentLocationId = @ParentLocationId,
            SequenceNo = @SequenceNo,
            IsPickable = @IsPickable,
            IsSellable = @IsSellable,
            IsQuarantine = @IsQuarantine,
            IsActive = @IsActive,
            UpdatedBy = @ActorUsername,
            UpdatedAt = SYSUTCDATETIME()
        WHERE LocationId = @TargetId AND WarehouseId = @WarehouseId;

        IF @@ROWCOUNT = 0
        BEGIN
            ROLLBACK TRAN;
            THROW 50001, N'Không tìm thấy vị trí lưu trữ cần cập nhật.', 1;
        END
    END
    ELSE
    BEGIN
        SET @TargetId = NEWID();
        INSERT INTO inv.StorageLocations
            (LocationId, WarehouseId, LocationCode, LocationName, LocationType, ParentLocationId, SequenceNo,
             IsPickable, IsSellable, IsQuarantine, IsActive, CreatedBy, CreatedAt, UpdatedBy, UpdatedAt)
        VALUES
            (@TargetId, @WarehouseId, @LocationCode, @LocationName, @LocationType, @ParentLocationId, @SequenceNo,
             @IsPickable, @IsSellable, @IsQuarantine, @IsActive, @ActorUsername, SYSUTCDATETIME(), @ActorUsername, SYSUTCDATETIME());
    END
    COMMIT TRAN;

    SELECT
        l.LocationId,
        l.WarehouseId,
        @WhCode AS WarehouseCode,
        @WhName AS WarehouseName,
        l.LocationCode,
        l.LocationName,
        l.LocationType,
        l.ParentLocationId,
        l.SequenceNo,
        l.IsPickable,
        l.IsSellable,
        l.IsQuarantine,
        l.IsActive,
        COUNT(DISTINCT CASE WHEN b.QtyOnHand > 0 THEN b.VariantRef END) AS SkuCount,
        CAST(ISNULL(SUM(b.QtyOnHand), 0) AS DECIMAL(18,3)) AS TotalQtyOnHand
    FROM inv.StorageLocations l
    LEFT JOIN inv.InventoryBalances b
        ON b.WarehouseId = l.WarehouseId
       AND b.LocationId = l.LocationId
    WHERE l.LocationId = @TargetId
    GROUP BY
        l.LocationId, l.WarehouseId, l.LocationCode, l.LocationName, l.LocationType,
        l.ParentLocationId, l.SequenceNo, l.IsPickable, l.IsSellable, l.IsQuarantine, l.IsActive;
END
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE inv.usp_ProductLocation_GetByRef
    @OrganizationId UNIQUEIDENTIFIER = NULL,
    @ProductRef     UNIQUEIDENTIFIER = NULL,
    @VariantRef     UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        b.InventoryBalanceId,
        b.WarehouseId,
        w.WarehouseCode,
        w.WarehouseName,
        b.LocationId,
        ISNULL(l.LocationCode, 'UNASSIGNED') AS LocationCode,
        ISNULL(l.LocationName, N'Chưa gán vị trí kệ') AS LocationName,
        ISNULL(l.LocationType, 'UNASSIGNED') AS LocationType,
        b.ProductRef,
        b.VariantRef,
        b.StockUnitRef,
        ISNULL(b.SKUCodeSnapshot, b.VariantCodeSnapshot) AS SkuCode,
        b.ProductNameSnapshot,
        b.VariantNameSnapshot,
        b.StockUnitCodeSnapshot,
        b.QtyOnHand,
        b.QtyReserved,
        b.QtyAllocated,
        b.QtyBlocked,
        ISNULL(b.QtyAvailable, b.QtyOnHand - b.QtyReserved - b.QtyAllocated - b.QtyBlocked) AS QtyAvailable,
        b.UpdatedAt
    FROM inv.InventoryBalances b
    INNER JOIN inv.Warehouses w ON w.WarehouseId = b.WarehouseId
    LEFT JOIN inv.StorageLocations l ON l.LocationId = b.LocationId
    WHERE (@OrganizationId IS NULL
           OR @OrganizationId = '00000000-0000-0000-0000-000000000000'
           OR b.OrganizationId = @OrganizationId)
      AND (@ProductRef IS NULL OR b.ProductRef = @ProductRef)
      AND (@VariantRef IS NULL OR b.VariantRef = @VariantRef)
    ORDER BY w.WarehouseCode ASC, ISNULL(l.LocationCode, 'ZZZ') ASC, b.SKUCodeSnapshot ASC, b.StockUnitCodeSnapshot ASC;
END
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE inv.usp_Warehouse_GetCodeById
    @WarehouseId    UNIQUEIDENTIFIER,
    @OrganizationId UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP 1 WarehouseCode
    FROM inv.Warehouses
    WHERE WarehouseId = @WarehouseId
      AND (@OrganizationId IS NULL
           OR @OrganizationId = '00000000-0000-0000-0000-000000000000'
           OR OrganizationId = @OrganizationId);
END
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE inv.usp_InventoryBalance_AssignLocation
    @OrganizationId   UNIQUEIDENTIFIER,
    @WarehouseId      UNIQUEIDENTIFIER,
    @VariantRef       UNIQUEIDENTIFIER,
    @FromLocationId   UNIQUEIDENTIFIER = NULL,
    @TargetLocationId UNIQUEIDENTIFIER,
    @MoveQty          DECIMAL(18,3) = NULL,
    @ActorUsername    VARCHAR(100) = 'system',
    @StockUnitRef     UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @FromLocationId = '00000000-0000-0000-0000-000000000000'
        SET @FromLocationId = NULL;

    IF @StockUnitRef = '00000000-0000-0000-0000-000000000000'
        SET @StockUnitRef = NULL;

    IF @FromLocationId IS NOT NULL AND @FromLocationId = @TargetLocationId
        THROW 50002, N'Vị trí kệ đích trùng với vị trí hiện tại của mặt hàng.', 1;

    DECLARE @FromLocationKey UNIQUEIDENTIFIER = ISNULL(@FromLocationId, '00000000-0000-0000-0000-000000000000');

    BEGIN TRAN;

    DECLARE @TargetLocCode VARCHAR(50), @TargetLocName NVARCHAR(200);
    SELECT @TargetLocCode = l.LocationCode, @TargetLocName = l.LocationName
    FROM inv.StorageLocations l
    INNER JOIN inv.Warehouses w ON w.WarehouseId = l.WarehouseId
    WHERE l.LocationId = @TargetLocationId
      AND l.WarehouseId = @WarehouseId
      AND l.IsActive = 1
      AND (@OrganizationId = '00000000-0000-0000-0000-000000000000' OR w.OrganizationId = @OrganizationId);

    IF @TargetLocCode IS NULL
    BEGIN
        ROLLBACK TRAN;
        THROW 50001, N'Không tìm thấy vị trí kệ đích đang hoạt động trong kho đã chọn.', 1;
    END

    -- Chặn chọn mơ hồ khi cùng (WarehouseId, FromLocationId, VariantRef) có >= 2 StockUnitRef đang có tồn > 0
    IF @StockUnitRef IS NULL
    BEGIN
        DECLARE @ActiveUnitCount INT;
        SELECT @ActiveUnitCount = COUNT(DISTINCT StockUnitRef)
        FROM inv.InventoryBalances WITH (UPDLOCK, HOLDLOCK)
        WHERE WarehouseId = @WarehouseId
          AND LocationKey = @FromLocationKey
          AND VariantRef = @VariantRef
          AND QtyOnHand > 0
          AND (@OrganizationId = '00000000-0000-0000-0000-000000000000' OR OrganizationId = @OrganizationId);

        IF @ActiveUnitCount > 1
        BEGIN
            ROLLBACK TRAN;
            THROW 50002, N'SKU đang có nhiều đơn vị tính tồn kho (StockUnitRef) tại cùng vị trí nguồn; vui lòng chỉ định StockUnitRef cụ thể.', 1;
        END
    END

    DECLARE
        @SourceId UNIQUEIDENTIFIER,
        @RowOrgId UNIQUEIDENTIFIER,
        @SourceLocId UNIQUEIDENTIFIER,
        @VariantSnapshotId UNIQUEIDENTIFIER,
        @ProductRef UNIQUEIDENTIFIER,
        @RowStockUnitRef UNIQUEIDENTIFIER,
        @ProductCodeSnapshot VARCHAR(50),
        @ProductNameSnapshot NVARCHAR(200),
        @VariantCodeSnapshot VARCHAR(50),
        @VariantNameSnapshot NVARCHAR(200),
        @SKUCodeSnapshot VARCHAR(50),
        @BarcodeSnapshot VARCHAR(50),
        @BaseUnitCodeSnapshot VARCHAR(50),
        @StockUnitCodeSnapshot VARCHAR(50),
        @QtyOnHand DECIMAL(18,3),
        @QtyReserved DECIMAL(18,3),
        @QtyAllocated DECIMAL(18,3),
        @QtyBlocked DECIMAL(18,3),
        @QtyDamaged DECIMAL(18,3),
        @QtyInTransit DECIMAL(18,3),
        @QtyInbound DECIMAL(18,3),
        @QtyAvailable DECIMAL(21,3),
        @AvgCost DECIMAL(18,4);

    SELECT TOP 1
        @SourceId = InventoryBalanceId,
        @RowOrgId = OrganizationId,
        @SourceLocId = LocationId,
        @VariantSnapshotId = VariantSnapshotId,
        @ProductRef = ProductRef,
        @RowStockUnitRef = StockUnitRef,
        @ProductCodeSnapshot = ProductCodeSnapshot,
        @ProductNameSnapshot = ProductNameSnapshot,
        @VariantCodeSnapshot = VariantCodeSnapshot,
        @VariantNameSnapshot = VariantNameSnapshot,
        @SKUCodeSnapshot = SKUCodeSnapshot,
        @BarcodeSnapshot = BarcodeSnapshot,
        @BaseUnitCodeSnapshot = BaseUnitCodeSnapshot,
        @StockUnitCodeSnapshot = StockUnitCodeSnapshot,
        @QtyOnHand = QtyOnHand,
        @QtyReserved = QtyReserved,
        @QtyAllocated = QtyAllocated,
        @QtyBlocked = QtyBlocked,
        @QtyDamaged = QtyDamaged,
        @QtyInTransit = QtyInTransit,
        @QtyInbound = QtyInbound,
        @QtyAvailable = ISNULL(QtyAvailable, QtyOnHand - QtyReserved - QtyAllocated - QtyBlocked),
        @AvgCost = AvgCost
    FROM inv.InventoryBalances WITH (UPDLOCK, HOLDLOCK)
    WHERE WarehouseId = @WarehouseId
      AND LocationKey = @FromLocationKey
      AND VariantRef = @VariantRef
      AND (@OrganizationId = '00000000-0000-0000-0000-000000000000' OR OrganizationId = @OrganizationId)
      AND (@StockUnitRef IS NULL OR StockUnitRef = @StockUnitRef)
    ORDER BY QtyOnHand DESC, StockUnitRef ASC;

    IF @SourceId IS NULL
    BEGIN
        ROLLBACK TRAN;
        THROW 50001, N'Không tìm thấy số dư tồn kho nguồn của SKU tại kho/vị trí chỉ định.', 1;
    END

    IF @SourceLocId = @TargetLocationId
    BEGIN
        ROLLBACK TRAN;
        THROW 50002, N'Vị trí kệ đích trùng với vị trí hiện tại của mặt hàng.', 1;
    END

    DECLARE @ActualMoveQty DECIMAL(18,3) = ISNULL(@MoveQty, @QtyOnHand);
    IF @ActualMoveQty <= 0
    BEGIN
        ROLLBACK TRAN;
        THROW 50002, N'Số lượng chuyển vị trí kệ phải lớn hơn 0.', 1;
    END

    -- Bắt buộc khớp đúng khóa duy nhất UX_InventoryBalances_Key (WarehouseId, LocationKey, VariantRef, StockUnitRef)
    -- tuyệt đối KHÔNG gộp lẫn hai StockUnitRef khác nhau.
    DECLARE
        @TargetBalanceId UNIQUEIDENTIFIER,
        @TargetOrgId UNIQUEIDENTIFIER;

    SELECT TOP 1
        @TargetBalanceId = InventoryBalanceId,
        @TargetOrgId = OrganizationId
    FROM inv.InventoryBalances WITH (UPDLOCK, HOLDLOCK)
    WHERE WarehouseId = @WarehouseId
      AND LocationKey = @TargetLocationId
      AND VariantRef = @VariantRef
      AND StockUnitRef = @RowStockUnitRef;

    IF @TargetBalanceId IS NOT NULL AND @TargetOrgId <> @RowOrgId
    BEGIN
        ROLLBACK TRAN;
        THROW 50002, N'Xung đột doanh nghiệp (OrganizationId) giữa số dư nguồn và số dư đích.', 1;
    END

    DECLARE @Mode VARCHAR(20);
    -- Chỉ cho phép REASSIGNED toàn dòng khi không có bất kỳ ràng buộc tồn kho nào
    -- (QtyReserved, QtyAllocated, QtyBlocked, QtyDamaged, QtyInTransit, QtyInbound đều = 0)
    IF @TargetBalanceId IS NULL
       AND @ActualMoveQty = @QtyOnHand
       AND @QtyReserved = 0
       AND @QtyAllocated = 0
       AND @QtyBlocked = 0
       AND @QtyDamaged = 0
       AND @QtyInTransit = 0
       AND @QtyInbound = 0
    BEGIN
        UPDATE inv.InventoryBalances
        SET LocationId = @TargetLocationId,
            LastTxnDateUtc = SYSUTCDATETIME(),
            LastReasonCode = 'BIN_ASSIGN',
            UpdatedBy = @ActorUsername,
            UpdatedAt = SYSUTCDATETIME()
        WHERE InventoryBalanceId = @SourceId;
        SET @Mode = 'REASSIGNED';
    END
    ELSE
    BEGIN
        IF @QtyAvailable <= 0 OR @ActualMoveQty > @QtyAvailable
        BEGIN
            ROLLBACK TRAN;
            THROW 50002, N'Số lượng chuyển vượt quá tồn khả dụng hiện có tại vị trí nguồn (đã trừ giữ chỗ, phân bổ và khóa tồn).', 1;
        END

        UPDATE inv.InventoryBalances
        SET QtyOnHand = QtyOnHand - @ActualMoveQty,
            LastTxnDateUtc = SYSUTCDATETIME(),
            LastReasonCode = 'BIN_ASSIGN',
            UpdatedBy = @ActorUsername,
            UpdatedAt = SYSUTCDATETIME()
        WHERE InventoryBalanceId = @SourceId;

        IF @TargetBalanceId IS NOT NULL
        BEGIN
            -- Bảo toàn định giá tồn kho theo bình quân gia quyền MWAC khi gộp vào kệ đích
            UPDATE inv.InventoryBalances
            SET AvgCost = CASE
                              WHEN (QtyOnHand + @ActualMoveQty) > 0
                                  THEN CAST(((QtyOnHand * AvgCost) + (@ActualMoveQty * @AvgCost)) / (QtyOnHand + @ActualMoveQty) AS DECIMAL(18,4))
                              ELSE AvgCost
                          END,
                QtyOnHand = QtyOnHand + @ActualMoveQty,
                LastTxnDateUtc = SYSUTCDATETIME(),
                LastReasonCode = 'BIN_ASSIGN',
                UpdatedBy = @ActorUsername,
                UpdatedAt = SYSUTCDATETIME()
            WHERE InventoryBalanceId = @TargetBalanceId;
            SET @Mode = 'MERGED';
        END
        ELSE
        BEGIN
            INSERT INTO inv.InventoryBalances
                (InventoryBalanceId, OrganizationId, WarehouseId, LocationId, VariantSnapshotId,
                 ProductRef, VariantRef, StockUnitRef, ProductCodeSnapshot, ProductNameSnapshot,
                 VariantCodeSnapshot, VariantNameSnapshot, SKUCodeSnapshot, BarcodeSnapshot,
                 BaseUnitCodeSnapshot, StockUnitCodeSnapshot, QtyOnHand, QtyReserved,
                 QtyAllocated, QtyBlocked, QtyDamaged, QtyInTransit, QtyInbound, AvgCost,
                 LastTxnDateUtc, LastReasonCode, CreatedBy, CreatedAt, UpdatedBy, UpdatedAt)
            VALUES
                (NEWID(), @RowOrgId, @WarehouseId, @TargetLocationId, @VariantSnapshotId,
                 @ProductRef, @VariantRef, @RowStockUnitRef, @ProductCodeSnapshot, @ProductNameSnapshot,
                 @VariantCodeSnapshot, @VariantNameSnapshot, @SKUCodeSnapshot, @BarcodeSnapshot,
                 @BaseUnitCodeSnapshot, @StockUnitCodeSnapshot, @ActualMoveQty, 0,
                 0, 0, 0, 0, 0, @AvgCost,
                 SYSUTCDATETIME(), 'BIN_ASSIGN', @ActorUsername, SYSUTCDATETIME(), @ActorUsername, SYSUTCDATETIME());
            SET @Mode = 'SPLIT_MOVED';
        END
    END

    COMMIT TRAN;

    SELECT
        @WarehouseId AS WarehouseId,
        @VariantRef AS VariantRef,
        @RowStockUnitRef AS StockUnitRef,
        @SourceLocId AS FromLocationId,
        @TargetLocationId AS TargetLocationId,
        @TargetLocCode AS TargetLocationCode,
        @TargetLocName AS TargetLocationName,
        @ActualMoveQty AS MovedQty,
        @Mode AS Mode;
END
GO
