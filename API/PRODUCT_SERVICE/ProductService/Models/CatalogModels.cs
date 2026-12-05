namespace ProductService.Models
{
    public class ProductFilterQuery
    {
        public Guid? OrganizationId { get; set; }
        public string? BranchCode { get; set; }
        public string? IndustryCode { get; set; }
        public string? Search { get; set; }
        public Guid? CategoryId { get; set; }
        public Guid? BrandId { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public bool? IsActive { get; set; } = true;
        public bool? IsSellable { get; set; }
        public string? InventoryTrackingType { get; set; }
        public string? LifecycleStatus { get; set; }
        public string? StorefrontVisibility { get; set; }
        public bool ForStorefront { get; set; }
        public string SortBy { get; set; } = "code_asc"; // code_asc | name_asc | price_asc | price_desc | newest
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 50;
    }

    public class CreateProductRequest
    {
        public Guid? OrganizationId { get; set; }
        public string? IndustryCode { get; set; }
        public string ProductCode { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string? ShortName { get; set; }
        public Guid CategoryId { get; set; }
        public Guid? BrandId { get; set; }
        public Guid? BaseUnitId { get; set; }
        public string ProductType { get; set; } = "Simple"; // Simple / Variant / Service
        public string? Barcode { get; set; }
        public string? Sku { get; set; }
        public string? ManufacturerPartNo { get; set; }
        public string InventoryTrackingType { get; set; } = "STANDARD"; // STANDARD | SERIAL_IMEI | LOT_EXPIRY | WEIGHT_FORMULA | COMBO_BUNDLE
        public int WarrantyMonths { get; set; } = 12;
        public string WarrantyType { get; set; } = "MANUFACTURER"; // MANUFACTURER | STORE | EXCHANGE_1_1 | LIFETIME_CARE | NO_WARRANTY
        public decimal ReorderPoint { get; set; } = 5;
        public string? SpecificationsJson { get; set; }
        public string? Description { get; set; }
        public bool IsSellable { get; set; } = true;
        public bool IsPurchasable { get; set; } = true;
        public bool HasVariant { get; set; }
        public decimal? DefaultPrice { get; set; }
        public string? LifecycleStatus { get; set; }
        public string? StorefrontVisibility { get; set; }
        public DateTime? ReleaseAtUtc { get; set; }
        public string? StatusReason { get; set; }
    }

    public class UpdateProductRequest
    {
        public string ProductName { get; set; } = string.Empty;
        public string? ShortName { get; set; }
        public Guid CategoryId { get; set; }
        public Guid? BrandId { get; set; }
        public Guid? BaseUnitId { get; set; }
        public string? Barcode { get; set; }
        public string? Sku { get; set; }
        public string? ManufacturerPartNo { get; set; }
        public string InventoryTrackingType { get; set; } = "STANDARD";
        public int WarrantyMonths { get; set; } = 12;
        public string WarrantyType { get; set; } = "MANUFACTURER";
        public decimal ReorderPoint { get; set; } = 5;
        public string? SpecificationsJson { get; set; }
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
        public bool IsSellable { get; set; } = true;
        public bool IsPurchasable { get; set; } = true;
        public string? LifecycleStatus { get; set; }
        public string? StorefrontVisibility { get; set; }
        public DateTime? ReleaseAtUtc { get; set; }
        public string? StatusReason { get; set; }
    }

    public class UpdateProductLifecycleRequest
    {
        public string LifecycleStatus { get; set; } = "ACTIVE";
        public string? StorefrontVisibility { get; set; }
        public DateTime? ReleaseAtUtc { get; set; }
        public string? StatusReason { get; set; }
    }

    public class CreateVariantRequest
    {
        public string VariantCode { get; set; } = string.Empty;
        public string VariantName { get; set; } = string.Empty;
        public string? Barcode { get; set; }
        public string? Sku { get; set; }
        public string? Description { get; set; }
        public decimal? Price { get; set; }
        public decimal? BuyPrice { get; set; }
    }

    public class SetVariantPriceRequest
    {
        public decimal Price { get; set; }
        public string? BranchCode { get; set; }
        public decimal? BuyPrice { get; set; }
        public decimal? OriginalPrice { get; set; }
    }

    public class UpsertBranchVariantCatalogRequest
    {
        public string BranchCode { get; set; } = string.Empty;
        public string? WarehouseRef { get; set; }
        public bool IsSellable { get; set; } = true;
        public bool IsActive { get; set; } = true;
        public decimal? SellingPrice { get; set; }
        public decimal? OriginalPrice { get; set; }
        public decimal? BuyPrice { get; set; }
        public string PricingMode { get; set; } = "FIXED";
        public Guid? PricingFormulaId { get; set; }
        public string? PriceScheduleItemCode { get; set; }
        public string? PricingParamsJson { get; set; }
    }

    public class AssignCatalogCodeRequest
    {
        public string ScopeType { get; set; } = "ORGANIZATION"; // ORGANIZATION | BRANCH
        public string? BranchCode { get; set; }
        public string CodeType { get; set; } = "SKU"; // PRODUCT_CODE | SKU | BARCODE
        public string CodeValue { get; set; } = string.Empty;
        public string TargetType { get; set; } = "VARIANT"; // PRODUCT | VARIANT
        public Guid ProductId { get; set; }
        public Guid? ProductVariantId { get; set; }
        public DateTime? EffectiveFromUtc { get; set; }
        public DateTime? EffectiveToUtc { get; set; }
        public bool ConfirmOverride { get; set; }
        public bool ReassignPrevious { get; set; }
        public string? Reason { get; set; }
    }

    public class RetireCatalogCodeRequest
    {
        public DateTime? EffectiveToUtc { get; set; }
        public string? Reason { get; set; }
    }

    public class CatalogLookupCandidate
    {
        public string MatchedScope { get; set; } = "ORGANIZATION";
        public string CodeType { get; set; } = string.Empty;
        public Guid? CodeAssignmentId { get; set; }
        public string TargetType { get; set; } = "VARIANT";
        public bool OverridesOrgCode { get; set; }
        public string MatchedCode { get; set; } = string.Empty;
        public string? BranchCode { get; set; }
        public Guid OrganizationId { get; set; }
        public Guid? CategoryId { get; set; }
        public Guid ProductId { get; set; }
        public string ProductCode { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string? IndustryCode { get; set; }
        public string? InventoryTrackingType { get; set; }
        public bool HasVariant { get; set; }
        public string LifecycleStatus { get; set; } = "ACTIVE";
        public string StorefrontVisibility { get; set; } = "PUBLISHED";
        public DateTime? ReleaseAtUtc { get; set; }
        public string? StatusReason { get; set; }
        public bool ProductIsSellable { get; set; }
        public string BaseUnitCode { get; set; } = "PCS";
        public string? BaseUnitName { get; set; }
        public decimal DefaultVatRate { get; set; } = 10m;
        public Guid? VariantId { get; set; }
        public string? VariantCode { get; set; }
        public string? VariantName { get; set; }
        public string SkuCode { get; set; } = string.Empty;
        public string? Barcode { get; set; }
        public bool IsSellable { get; set; } = true;
        public decimal CurrentPrice { get; set; }
        public decimal OriginalPrice { get; set; }
        public decimal BuyPrice { get; set; }
        public string PricingMode { get; set; } = "FIXED";
        public Guid? PricingFormulaId { get; set; }
        public string? PriceScheduleItemCode { get; set; }
        public string? PricingParamsJson { get; set; }
        public string? BranchWarehouseRef { get; set; }
        public Guid? PriceScheduleId { get; set; }
        public decimal? ScheduleSellPrice { get; set; }
        public decimal? ScheduleBuyPrice { get; set; }
        public string? ScheduleUnitCode { get; set; }
        public decimal? ScheduleGoldPurityPercent { get; set; }
        public DateTime? ScheduleBusinessDate { get; set; }
        public DateTime? ScheduleEffectiveFromUtc { get; set; }
        public string? SchedulePriceSourceStatus { get; set; }
        public string? EffectiveFormulaCode { get; set; }
        public string? EffectiveFormulaName { get; set; }
        public string EffectiveCalculationMode { get; set; } = "FIXED_UNIT_PRICE";
        public string? VisibleFieldsJson { get; set; }
        public bool AllowManualPriceEdit { get; set; } = true;
        public string? FormulaDefaultUnitCode { get; set; }
        public decimal FormulaDefaultLaborFee { get; set; }
        public decimal FormulaDefaultStoneFee { get; set; }
        public decimal FormulaDefaultCraftFee { get; set; }
        public decimal FormulaDefaultPrepFee { get; set; }
        public decimal FormulaDefaultWastagePct { get; set; }
        public decimal FormulaDefaultTaxRate { get; set; }
        public decimal? FormulaDefaultGoldPurityPercent { get; set; }
        public bool FormulaApplyPurityFactor { get; set; }
    }

    public class CatalogLookupVariantOption
    {
        public Guid VariantId { get; set; }
        public Guid ProductId { get; set; }
        public string VariantCode { get; set; } = string.Empty;
        public string VariantName { get; set; } = string.Empty;
        public string SkuCode { get; set; } = string.Empty;
        public string? Barcode { get; set; }
        public bool IsSellable { get; set; } = true;
        public decimal CurrentPrice { get; set; }
        public decimal OriginalPrice { get; set; }
        public decimal BuyPrice { get; set; }
        public string PricingMode { get; set; } = "FIXED";
        public Guid? PricingFormulaId { get; set; }
        public string? PriceScheduleItemCode { get; set; }
        public string? PricingParamsJson { get; set; }
        public string? BranchWarehouseRef { get; set; }
        public Guid? PriceScheduleId { get; set; }
        public decimal? ScheduleSellPrice { get; set; }
        public decimal? ScheduleBuyPrice { get; set; }
        public string? ScheduleUnitCode { get; set; }
        public decimal? ScheduleGoldPurityPercent { get; set; }
        public DateTime? ScheduleBusinessDate { get; set; }
        public DateTime? ScheduleEffectiveFromUtc { get; set; }
        public string? SchedulePriceSourceStatus { get; set; }
        public string? EffectiveFormulaCode { get; set; }
        public string? EffectiveFormulaName { get; set; }
        public string EffectiveCalculationMode { get; set; } = "FIXED_UNIT_PRICE";
        public string? VisibleFieldsJson { get; set; }
        public bool AllowManualPriceEdit { get; set; } = true;
        public string? FormulaDefaultUnitCode { get; set; }
        public decimal FormulaDefaultLaborFee { get; set; }
        public decimal FormulaDefaultStoneFee { get; set; }
        public decimal FormulaDefaultCraftFee { get; set; }
        public decimal FormulaDefaultPrepFee { get; set; }
        public decimal FormulaDefaultWastagePct { get; set; }
        public decimal FormulaDefaultTaxRate { get; set; }
        public decimal? FormulaDefaultGoldPurityPercent { get; set; }
        public bool FormulaApplyPurityFactor { get; set; }
    }

    public class CatalogLookupResult
    {
        public string ResolutionStatus { get; set; } = "RESOLVED_VARIANT"; // RESOLVED_VARIANT | REQUIRES_VARIANT_SELECTION
        public bool RequiresVariantSelection { get; set; }
        public string MatchType { get; set; } = "VARIANT";
        public string MatchedScope { get; set; } = "ORGANIZATION";
        public string MatchedCode { get; set; } = string.Empty;
        public bool OverridesOrgCode { get; set; }
        public Guid OrganizationId { get; set; }
        public string? BranchCode { get; set; }
        public Guid ProductId { get; set; }
        public string ProductCode { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string? IndustryCode { get; set; }
        public string? InventoryTrackingType { get; set; }
        public string LifecycleStatus { get; set; } = "ACTIVE";
        public string StorefrontVisibility { get; set; } = "PUBLISHED";
        public DateTime? ReleaseAtUtc { get; set; }
        public string? StatusReason { get; set; }
        public Guid? VariantId { get; set; }
        public string? VariantCode { get; set; }
        public string? VariantName { get; set; }
        public string SkuCode { get; set; } = string.Empty;
        public string? Barcode { get; set; }
        public string BaseUnitCode { get; set; } = "PCS";
        public decimal DefaultVatRate { get; set; } = 10m;
        public decimal CurrentPrice { get; set; }
        public decimal OriginalPrice { get; set; }
        public decimal BuyPrice { get; set; }
        public bool IsSellable { get; set; } = true;
        public string PricingMode { get; set; } = "FIXED";
        public Guid? PricingFormulaId { get; set; }
        public string? PriceScheduleItemCode { get; set; }
        public string? PricingParamsJson { get; set; }
        public string? BranchWarehouseRef { get; set; }
        public Guid? PriceScheduleId { get; set; }
        public decimal? ScheduleSellPrice { get; set; }
        public decimal? ScheduleBuyPrice { get; set; }
        public string? ScheduleUnitCode { get; set; }
        public decimal? ScheduleGoldPurityPercent { get; set; }
        public DateTime? ScheduleBusinessDate { get; set; }
        public DateTime? ScheduleEffectiveFromUtc { get; set; }
        public string? SchedulePriceSourceStatus { get; set; }
        public string? EffectiveFormulaCode { get; set; }
        public string? EffectiveFormulaName { get; set; }
        public string EffectiveCalculationMode { get; set; } = "FIXED_UNIT_PRICE";
        public string? VisibleFieldsJson { get; set; }
        public bool AllowManualPriceEdit { get; set; } = true;
        public string? FormulaDefaultUnitCode { get; set; }
        public decimal FormulaDefaultLaborFee { get; set; }
        public decimal FormulaDefaultStoneFee { get; set; }
        public decimal FormulaDefaultCraftFee { get; set; }
        public decimal FormulaDefaultPrepFee { get; set; }
        public decimal FormulaDefaultWastagePct { get; set; }
        public decimal FormulaDefaultTaxRate { get; set; }
        public decimal? FormulaDefaultGoldPurityPercent { get; set; }
        public bool FormulaApplyPurityFactor { get; set; }
        public List<CatalogLookupVariantOption> Variants { get; set; } = new();
        public List<UnitConversionEdge> UnitConversions { get; set; } = new();
    }

    public class TradeInCalculationRequest
    {
        public ERP.BuildingBlocks.Pricing.FormulaPricingEngine.CalculationInput Sale { get; set; } = new();
        public ERP.BuildingBlocks.Pricing.FormulaPricingEngine.BuybackInput Buyback { get; set; } = new();
    }

    public class UpsertUnitConversionRequest
    {
        public Guid FromUnitId { get; set; }
        public Guid ToUnitId { get; set; }
        public decimal MultiplyValue { get; set; }
        public string? Notes { get; set; }
    }

    public class UnitConversionEdge
    {
        public Guid ConversionId { get; set; }
        public Guid ProductId { get; set; }
        public Guid FromUnitId { get; set; }
        public string FromUnitCode { get; set; } = string.Empty;
        public string FromUnitName { get; set; } = string.Empty;
        public Guid ToUnitId { get; set; }
        public string ToUnitCode { get; set; } = string.Empty;
        public string ToUnitName { get; set; } = string.Empty;
        public decimal MultiplyValue { get; set; }
        public string? Notes { get; set; }
    }

    public class UnitConversionResult
    {
        public Guid ProductId { get; set; }
        public string FromUnitCode { get; set; } = string.Empty;
        public string ToUnitCode { get; set; } = string.Empty;
        public decimal InputQty { get; set; }
        public decimal ConversionFactor { get; set; }
        public decimal OutputQty { get; set; }
        public List<string> Path { get; set; } = new();
    }

    public class CategoryDto
    {
        public Guid CategoryId { get; set; }
        public Guid? OrganizationId { get; set; }
        public string? IndustryCode { get; set; }
        public string CategoryCode { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public Guid? ParentCategoryId { get; set; }
        public int DisplayOrder { get; set; }
        public string? AttributeSchemaJson { get; set; }
        public decimal DefaultVatRate { get; set; } = 10m;
        public bool ShowOnBackoffice { get; set; } = true;
        public bool ShowOnStorefront { get; set; } = true;
        public Guid? DefaultPricingFormulaId { get; set; }
        public string? DefaultPriceScheduleItemCode { get; set; }
        public string? DefaultFormulaCode { get; set; }
        public string? DefaultFormulaName { get; set; }
        public string? DefaultCalculationMode { get; set; }
        public bool IsActive { get; set; }
        public int ProductCount { get; set; }
        public int TotalProductCount { get; set; }
    }

    public class CategoryTreeNode : CategoryDto
    {
        public List<CategoryTreeNode> Children { get; set; } = new();
    }

    public class CreateCategoryRequest
    {
        public string CategoryCode { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string? IndustryCode { get; set; }
        public Guid? ParentCategoryId { get; set; }
        public int DisplayOrder { get; set; }
        public string? AttributeSchemaJson { get; set; }
        public decimal DefaultVatRate { get; set; } = 10m;
        public bool ShowOnBackoffice { get; set; } = true;
        public bool ShowOnStorefront { get; set; } = true;
        public Guid? DefaultPricingFormulaId { get; set; }
        public string? DefaultPriceScheduleItemCode { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class UpdateCategoryRequest
    {
        public string CategoryName { get; set; } = string.Empty;
        public string? IndustryCode { get; set; }
        public Guid? ParentCategoryId { get; set; }
        public int DisplayOrder { get; set; }
        public string? AttributeSchemaJson { get; set; }
        public decimal DefaultVatRate { get; set; } = 10m;
        public bool ShowOnBackoffice { get; set; } = true;
        public bool ShowOnStorefront { get; set; } = true;
        public Guid? DefaultPricingFormulaId { get; set; }
        public string? DefaultPriceScheduleItemCode { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class MergeCategoryRequest
    {
        public Guid SourceCategoryId { get; set; }
        public Guid TargetCategoryId { get; set; }
        public bool DeactivateSource { get; set; } = true;
    }

    public class PriceScheduleDto
    {
        public Guid PriceScheduleId { get; set; }
        public Guid OrganizationId { get; set; }
        public string? BranchCode { get; set; }
        public string IndustryCode { get; set; } = string.Empty;
        public string ItemCode { get; set; } = string.Empty;
        public string ItemName { get; set; } = string.Empty;
        public string UnitCode { get; set; } = "KG";
        public decimal BuyPrice { get; set; }
        public decimal SellPrice { get; set; }
        public decimal? GoldPurityPercent { get; set; }
        public string PricingMode { get; set; } = "DAILY_MARKET";
        public DateTime EffectiveFromUtc { get; set; }
        public DateTime? EffectiveToUtc { get; set; }
        public DateTime? BusinessDate { get; set; }
        public bool IsPublishedToBoard { get; set; } = true;
        public int DisplayOrder { get; set; } = 100;
        public string? BoardGroupName { get; set; }
        public string? Note { get; set; }
        public bool IsActive { get; set; }
        public bool IsCurrentlyEffective { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    public class UpsertPriceScheduleRequest
    {
        public Guid? PriceScheduleId { get; set; }
        public string? BranchCode { get; set; }
        public string IndustryCode { get; set; } = string.Empty;
        public string ItemCode { get; set; } = string.Empty;
        public string ItemName { get; set; } = string.Empty;
        public string UnitCode { get; set; } = "KG";
        public decimal BuyPrice { get; set; }
        public decimal SellPrice { get; set; }
        public decimal? GoldPurityPercent { get; set; }
        public string PricingMode { get; set; } = "DAILY_MARKET";
        public DateTime? EffectiveFromUtc { get; set; }
        public DateTime? EffectiveToUtc { get; set; }
        public bool IsPublishedToBoard { get; set; } = true;
        public int DisplayOrder { get; set; } = 100;
        public string? BoardGroupName { get; set; }
        public string? Note { get; set; }
    }

    public class DailyPriceBoardItemDto
    {
        public Guid PriceScheduleId { get; set; }
        public Guid OrganizationId { get; set; }
        public string? BranchCode { get; set; }
        public string IndustryCode { get; set; } = string.Empty;
        public string ItemCode { get; set; } = string.Empty;
        public string ItemName { get; set; } = string.Empty;
        public string UnitCode { get; set; } = "KG";
        public decimal BuyPrice { get; set; }
        public decimal SellPrice { get; set; }
        public decimal? GoldPurityPercent { get; set; }
        public string PricingMode { get; set; } = "DAILY_MARKET";
        public DateTime EffectiveFromUtc { get; set; }
        public DateTime? EffectiveToUtc { get; set; }
        public DateTime BusinessDate { get; set; }
        public bool IsPublishedToBoard { get; set; } = true;
        public int DisplayOrder { get; set; } = 100;
        public string? BoardGroupName { get; set; }
        public string? Note { get; set; }
        public string? CreatedBy { get; set; }
        public decimal? PreviousBuyPrice { get; set; }
        public decimal? PreviousSellPrice { get; set; }
        public decimal BuyDelta { get; set; }
        public decimal SellDelta { get; set; }
        public decimal SellDeltaPercent { get; set; }
        public string PriceSourceStatus { get; set; } = "CARRIED_FORWARD"; // UPDATED_TODAY | CARRIED_FORWARD
    }

    /// <summary>
    /// V8.0 (AC-P04): Strict Whitelist DTO cho Bảng Giá Niêm Yết công khai (/price-board).
    /// TUYỆT ĐỐI KHÔNG chứa giá vốn (AvgCost/LatestCost/UnitCost), biên lợi nhuận (Margin), hay ghi chú nội bộ.
    /// </summary>
    public sealed class PublicPriceBoardItemDto
    {
        public string ItemCode { get; set; } = string.Empty;
        public string ItemName { get; set; } = string.Empty;
        public string UnitCode { get; set; } = "KG";
        public decimal BuyPrice { get; set; }
        public decimal SellPrice { get; set; }
        public decimal? GoldPurityPercent { get; set; }
        public string PricingMode { get; set; } = "DAILY_MARKET";
        public DateTime EffectiveFromUtc { get; set; }
        public DateTime BusinessDate { get; set; }
        public int DisplayOrder { get; set; } = 100;
        public string? BoardGroupName { get; set; }
        public decimal? PreviousBuyPrice { get; set; }
        public decimal? PreviousSellPrice { get; set; }
        public decimal BuyDelta { get; set; }
        public decimal SellDelta { get; set; }
        public decimal SellDeltaPercent { get; set; }
        public string PriceSourceStatus { get; set; } = "CARRIED_FORWARD";
    }

    public sealed class PriceBoardOrgInfoDto
    {
        public Guid OrganizationId { get; set; }
        public string OrganizationCode { get; set; } = string.Empty;
        public string OrganizationName { get; set; } = string.Empty;
        public string? PrimaryIndustryCode { get; set; }
        public string? PrimaryColor { get; set; }
        public string? Hotline { get; set; }
        public string? Headquarters { get; set; }
        public DateTime TargetBusinessDate { get; set; }
        public DateTime ServerUtcNow { get; set; }
    }

    public sealed class DailyPriceBoardResponseDto
    {
        public PriceBoardOrgInfoDto? Organization { get; set; }
        public List<DailyPriceBoardItemDto> Items { get; set; } = new();
        public int UpdatedTodayCount { get; set; }
        public int CarriedForwardCount { get; set; }
        public int PublishedCount { get; set; }
    }

    public sealed class PublicPriceBoardResponseDto
    {
        public PriceBoardOrgInfoDto? Organization { get; set; }
        public List<PublicPriceBoardItemDto> Items { get; set; } = new();
        public int UpdatedTodayCount { get; set; }
        public int CarriedForwardCount { get; set; }
        public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;
    }

    public class BulkPublishPriceScheduleItemRequest
    {
        public string ItemCode { get; set; } = string.Empty;
        public string ItemName { get; set; } = string.Empty;
        public string UnitCode { get; set; } = "KG";
        public decimal BuyPrice { get; set; }
        public decimal SellPrice { get; set; }
        public decimal? GoldPurityPercent { get; set; }
        public string PricingMode { get; set; } = "DAILY_MARKET";
        public bool IsPublishedToBoard { get; set; } = true;
        public int DisplayOrder { get; set; } = 100;
        public string? BoardGroupName { get; set; }
        public string? Note { get; set; }
    }

    public class BulkPublishPriceScheduleRequest
    {
        public string? BranchCode { get; set; }
        public string IndustryCode { get; set; } = string.Empty;
        public DateTime? EffectiveFromUtc { get; set; }
        public List<BulkPublishPriceScheduleItemRequest> Items { get; set; } = new();
    }

    public class BindFormulaCategoriesRequest
    {
        public List<Guid> CategoryIds { get; set; } = new();
        public string? DefaultScheduleItemCode { get; set; }
        public bool ApplyScheduleCode { get; set; }
    }

    public class PricingFormulaDto
    {
        public Guid FormulaId { get; set; }
        public Guid OrganizationId { get; set; }
        public string IndustryCode { get; set; } = string.Empty;
        public string FormulaCode { get; set; } = string.Empty;
        public string FormulaName { get; set; } = string.Empty;
        public string FormulaType { get; set; } = "JEWELRY_GOLD_CRAFT";
        public string CalculationMode { get; set; } = "GOLD_TLV_PLUS_LABOR";
        public string? FormulaGroupName { get; set; }
        public string ExpressionText { get; set; } = string.Empty;
        public string DefaultUnitCode { get; set; } = "CHI";
        public string? DefaultScheduleItemCode { get; set; }
        public decimal? DefaultGoldPurityPercent { get; set; }
        public bool ApplyPurityFactor { get; set; }
        public string? VisibleFieldsJson { get; set; }
        public bool AllowManualPriceEdit { get; set; } = true;
        public decimal DefaultLaborFee { get; set; }
        public decimal DefaultStoneFee { get; set; }
        public decimal DefaultCraftFee { get; set; }
        public decimal DefaultPrepFee { get; set; }
        public decimal DefaultWastagePct { get; set; }
        public decimal DefaultTaxRate { get; set; }
        public bool IsActive { get; set; }
        public int AssignedCategoryCount { get; set; }
        public string? AssignedCategoryIdsCsv { get; set; }
    }

    public class UpsertPricingFormulaRequest
    {
        public Guid? FormulaId { get; set; }
        public string IndustryCode { get; set; } = string.Empty;
        public string FormulaCode { get; set; } = string.Empty;
        public string FormulaName { get; set; } = string.Empty;
        public string FormulaType { get; set; } = "JEWELRY_GOLD_CRAFT";
        public string? CalculationMode { get; set; }
        public string? FormulaGroupName { get; set; }
        public string ExpressionText { get; set; } = string.Empty;
        public string DefaultUnitCode { get; set; } = "CHI";
        public string? DefaultScheduleItemCode { get; set; }
        public decimal? DefaultGoldPurityPercent { get; set; }
        public bool ApplyPurityFactor { get; set; }
        public string? VisibleFieldsJson { get; set; }
        public bool AllowManualPriceEdit { get; set; } = true;
        public decimal DefaultLaborFee { get; set; }
        public decimal DefaultStoneFee { get; set; }
        public decimal DefaultCraftFee { get; set; }
        public decimal DefaultPrepFee { get; set; }
        public decimal DefaultWastagePct { get; set; }
        public decimal DefaultTaxRate { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class CreateBrandRequest
    {
        public string BrandCode { get; set; } = string.Empty;
        public string BrandName { get; set; } = string.Empty;
    }

    public class CreateUnitRequest
    {
        public string UnitCode { get; set; } = string.Empty;
        public string UnitName { get; set; } = string.Empty;
    }

    public class VariantCostSnapshotItem
    {
        public Guid ProductVariantId { get; set; }
        public string? WarehouseRef { get; set; } = "ALL";
        public decimal AvgCost { get; set; }
        public decimal LatestReceiptCost { get; set; }
        public decimal NextFifoCost { get; set; }
    }

    public class SyncCostSnapshotsRequest
    {
        public Guid OrganizationId { get; set; }
        public List<VariantCostSnapshotItem> Items { get; set; } = new();
    }

    public class BulkPriceUpdateItem
    {
        public Guid ProductVariantId { get; set; }
        public decimal NewSellingPrice { get; set; }
        public decimal? MinSellingPrice { get; set; }
        public decimal? TargetMarginPercent { get; set; }
        public string? AutoPriceMode { get; set; }
        public decimal? CostSnapshot { get; set; }
    }

    public class BulkPriceUpdateRequest
    {
        public string? BranchCode { get; set; }
        public string? ChangeReason { get; set; }
        public List<BulkPriceUpdateItem> Items { get; set; } = new();
    }

    public class UpsertPriceListRequest
    {
        public Guid? PriceListId { get; set; }
        public string PriceListCode { get; set; } = string.Empty;
        public string PriceListName { get; set; } = string.Empty;
        public string ChannelScope { get; set; } = "ALL";
        public string? CustomerGroupCode { get; set; }
        public string? BranchCode { get; set; }
        public int Priority { get; set; } = 100;
        public DateTime? EffectiveFromUtc { get; set; }
        public DateTime? EffectiveToUtc { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class ResolvePriceRequest
    {
        public Guid VariantId { get; set; }
        public string? BranchCode { get; set; }
        public string Channel { get; set; } = "POS";
        public string? CustomerGroupCode { get; set; }
        public DateTime? AtUtc { get; set; }
    }
}
