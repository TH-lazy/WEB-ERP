using System.Data;
using Dapper;
using ERP.BuildingBlocks.Common;
using ProductService.Data;
using ProductService.Models;

namespace ProductService.Repositories
{
    public class ProductRepository
    {
        private readonly CatalogDbContext _db;

        public ProductRepository(CatalogDbContext db)
        {
            _db = db;
        }

        public async Task<PagedResult<dynamic>> GetAllPagedAsync(ProductFilterQuery query)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "cat.usp_Product_GetAll",
                new
                {
                    query.OrganizationId,
                    BranchCode = string.IsNullOrWhiteSpace(query.BranchCode) ? null : query.BranchCode.Trim().ToUpperInvariant(),
                    IndustryCode = string.IsNullOrWhiteSpace(query.IndustryCode) ? null : query.IndustryCode.Trim(),
                    Search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(),
                    query.CategoryId,
                    query.BrandId,
                    query.MinPrice,
                    query.MaxPrice,
                    query.IsActive,
                    query.IsSellable,
                    InventoryTrackingType = string.IsNullOrWhiteSpace(query.InventoryTrackingType) ? null : query.InventoryTrackingType.Trim(),
                    query.SortBy,
                    query.Page,
                    query.PageSize,
                    LifecycleStatus = string.IsNullOrWhiteSpace(query.LifecycleStatus) ? null : query.LifecycleStatus.Trim().ToUpperInvariant(),
                    StorefrontVisibility = string.IsNullOrWhiteSpace(query.StorefrontVisibility) ? null : query.StorefrontVisibility.Trim().ToUpperInvariant(),
                    query.ForStorefront
                },
                commandType: CommandType.StoredProcedure);

            var items = (await multi.ReadAsync<dynamic>()).ToList();
            var totalCount = await multi.ReadFirstOrDefaultAsync<int>();

            return new PagedResult<dynamic>
            {
                Items = items,
                Page = query.Page < 1 ? 1 : query.Page,
                PageSize = query.PageSize is < 1 or > 200 ? 50 : query.PageSize,
                TotalCount = totalCount
            };
        }

        public async Task<object?> GetDetailByIdAsync(Guid productId, Guid? organizationId = null, string? branchCode = null)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "cat.usp_Product_GetById",
                new
                {
                    ProductId = productId,
                    OrganizationId = organizationId,
                    BranchCode = string.IsNullOrWhiteSpace(branchCode) ? null : branchCode.Trim().ToUpperInvariant()
                },
                commandType: CommandType.StoredProcedure);

            var product = await multi.ReadFirstOrDefaultAsync<dynamic>();
            if (product == null) return null;

            var variants = (await multi.ReadAsync<dynamic>()).ToList();
            var conversions = (await multi.ReadAsync<dynamic>()).ToList();
            var images = (await multi.ReadAsync<dynamic>()).ToList();
            var attributes = (await multi.ReadAsync<dynamic>()).ToList();
            var codeAssignments = multi.IsConsumed ? new List<dynamic>() : (await multi.ReadAsync<dynamic>()).ToList();
            var branchCatalogs = multi.IsConsumed ? new List<dynamic>() : (await multi.ReadAsync<dynamic>()).ToList();

            return new
            {
                product,
                variants,
                unitConversions = conversions,
                images,
                attributes,
                codeAssignments,
                branchCatalogs
            };
        }

        public async Task<(List<CatalogLookupCandidate> Candidates, List<CatalogLookupVariantOption> Variants, List<UnitConversionEdge> UnitConversions)>
            LookupByCodeAsync(string code, Guid organizationId, string? branchCode = null, DateTime? atUtc = null)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "cat.usp_Product_LookupByCode",
                new
                {
                    Code = code.Trim(),
                    OrganizationId = organizationId,
                    BranchCode = string.IsNullOrWhiteSpace(branchCode) ? null : branchCode.Trim().ToUpperInvariant(),
                    AtUtc = atUtc
                },
                commandType: CommandType.StoredProcedure);

            var candidates = (await multi.ReadAsync<CatalogLookupCandidate>()).ToList();
            var variants = multi.IsConsumed ? new List<CatalogLookupVariantOption>() : (await multi.ReadAsync<CatalogLookupVariantOption>()).ToList();
            var conversions = multi.IsConsumed ? new List<UnitConversionEdge>() : (await multi.ReadAsync<UnitConversionEdge>()).ToList();

            return (candidates, variants, conversions);
        }

        public async Task<dynamic> CreateAsync(Guid productId, CreateProductRequest request)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<dynamic>(
                "cat.usp_Product_Create",
                new
                {
                    ProductId = productId,
                    request.OrganizationId,
                    IndustryCode = string.IsNullOrWhiteSpace(request.IndustryCode) ? null : request.IndustryCode.Trim(),
                    ProductCode = string.IsNullOrWhiteSpace(request.ProductCode) ? null : request.ProductCode.Trim(),
                    request.ProductName,
                    request.ShortName,
                    request.CategoryId,
                    request.BrandId,
                    request.BaseUnitId,
                    request.ProductType,
                    request.Barcode,
                    SKU = request.Sku,
                    request.ManufacturerPartNo,
                    request.InventoryTrackingType,
                    request.WarrantyMonths,
                    request.WarrantyType,
                    request.ReorderPoint,
                    request.SpecificationsJson,
                    request.Description,
                    request.IsSellable,
                    request.IsPurchasable,
                    request.HasVariant,
                    request.DefaultPrice,
                    LifecycleStatus = string.IsNullOrWhiteSpace(request.LifecycleStatus) ? null : request.LifecycleStatus.Trim().ToUpperInvariant(),
                    StorefrontVisibility = string.IsNullOrWhiteSpace(request.StorefrontVisibility) ? null : request.StorefrontVisibility.Trim().ToUpperInvariant(),
                    request.ReleaseAtUtc,
                    request.StatusReason
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task UpdateAsync(Guid productId, UpdateProductRequest request, Guid? organizationId = null)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "cat.usp_Product_Update",
                new
                {
                    ProductId = productId,
                    OrganizationId = organizationId,
                    request.ProductName,
                    request.ShortName,
                    request.CategoryId,
                    request.BrandId,
                    request.BaseUnitId,
                    request.Barcode,
                    SKU = request.Sku,
                    request.ManufacturerPartNo,
                    request.InventoryTrackingType,
                    request.WarrantyMonths,
                    request.WarrantyType,
                    request.ReorderPoint,
                    request.SpecificationsJson,
                    request.Description,
                    request.IsActive,
                    request.IsSellable,
                    request.IsPurchasable,
                    LifecycleStatus = string.IsNullOrWhiteSpace(request.LifecycleStatus) ? null : request.LifecycleStatus.Trim().ToUpperInvariant(),
                    StorefrontVisibility = string.IsNullOrWhiteSpace(request.StorefrontVisibility) ? null : request.StorefrontVisibility.Trim().ToUpperInvariant(),
                    request.ReleaseAtUtc,
                    request.StatusReason
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic> UpdateLifecycleStatusAsync(Guid productId, Guid? organizationId, UpdateProductLifecycleRequest request, string? actor = null)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<dynamic>(
                "cat.usp_Product_UpdateLifecycleStatus",
                new
                {
                    ProductId = productId,
                    OrganizationId = organizationId,
                    LifecycleStatus = request.LifecycleStatus.Trim().ToUpperInvariant(),
                    StorefrontVisibility = string.IsNullOrWhiteSpace(request.StorefrontVisibility) ? null : request.StorefrontVisibility.Trim().ToUpperInvariant(),
                    request.ReleaseAtUtc,
                    request.StatusReason,
                    Actor = string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim()
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task DeactivateAsync(Guid productId, Guid? organizationId = null, string? actor = null)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "cat.usp_Product_Deactivate",
                new
                {
                    ProductId = productId,
                    OrganizationId = organizationId,
                    Actor = string.IsNullOrWhiteSpace(actor) ? "system" : actor.Trim()
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<Guid> CreateVariantAsync(Guid variantId, Guid productId, CreateVariantRequest request, Guid? organizationId = null)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<Guid>(
                "cat.usp_Variant_Create",
                new
                {
                    ProductVariantId = variantId,
                    ProductId = productId,
                    OrganizationId = organizationId,
                    request.VariantCode,
                    request.VariantName,
                    request.Barcode,
                    SKU = request.Sku,
                    request.Description,
                    request.Price,
                    request.BuyPrice
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic> SetVariantPriceAsync(
            Guid variantId,
            decimal price,
            Guid? organizationId = null,
            string? branchCode = null,
            decimal? buyPrice = null,
            decimal? originalPrice = null,
            string? actor = null)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<dynamic>(
                "cat.usp_Variant_SetPrice",
                new
                {
                    ProductVariantId = variantId,
                    Price = price,
                    OrganizationId = organizationId,
                    BranchCode = string.IsNullOrWhiteSpace(branchCode) ? null : branchCode.Trim().ToUpperInvariant(),
                    BuyPrice = buyPrice,
                    OriginalPrice = originalPrice,
                    Actor = string.IsNullOrWhiteSpace(actor) ? "system" : actor.Trim()
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<dynamic>> GetVariantPriceHistoryAsync(
            Guid variantId,
            Guid? organizationId = null,
            string? branchCode = null)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<dynamic>(
                "cat.usp_Variant_GetPriceHistory",
                new
                {
                    ProductVariantId = variantId,
                    OrganizationId = organizationId,
                    BranchCode = string.IsNullOrWhiteSpace(branchCode) ? null : branchCode.Trim().ToUpperInvariant()
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<List<UnitConversionEdge>> GetUnitConversionsAsync(Guid productId, Guid? organizationId = null)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<UnitConversionEdge>(
                "cat.usp_UnitConversion_GetByProduct",
                new { ProductId = productId, OrganizationId = organizationId },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<Guid> UpsertUnitConversionAsync(Guid productId, UpsertUnitConversionRequest request, Guid? organizationId = null)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<Guid>(
                "cat.usp_UnitConversion_Upsert",
                new
                {
                    ProductId = productId,
                    request.FromUnitId,
                    request.ToUnitId,
                    request.MultiplyValue,
                    request.Notes,
                    OrganizationId = organizationId
                },
                commandType: CommandType.StoredProcedure);
        }

        // =====================================================================
        // DANH MỤC CHI NHÁNH (cat.BranchVariantCatalogs — giá/trạng thái bán riêng)
        // =====================================================================
        public async Task<dynamic> UpsertBranchVariantCatalogAsync(
            Guid organizationId,
            Guid variantId,
            UpsertBranchVariantCatalogRequest request,
            string? actor)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<dynamic>(
                "cat.usp_BranchCatalog_Upsert",
                new
                {
                    OrganizationId = organizationId,
                    BranchCode = request.BranchCode.Trim().ToUpperInvariant(),
                    ProductVariantId = variantId,
                    request.WarehouseRef,
                    request.IsSellable,
                    request.IsActive,
                    request.SellingPrice,
                    request.OriginalPrice,
                    request.BuyPrice,
                    request.PricingMode,
                    request.PricingFormulaId,
                    request.PriceScheduleItemCode,
                    request.PricingParamsJson,
                    Actor = string.IsNullOrWhiteSpace(actor) ? "system" : actor.Trim()
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<List<dynamic>> GetBranchCatalogByProductAsync(
            Guid organizationId,
            Guid productId,
            string? branchCode = null)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<dynamic>(
                "cat.usp_BranchCatalog_GetByProduct",
                new
                {
                    OrganizationId = organizationId,
                    ProductId = productId,
                    BranchCode = string.IsNullOrWhiteSpace(branchCode) ? null : branchCode.Trim().ToUpperInvariant()
                },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        // =====================================================================
        // SỔ MÃ BÁN HÀNG THEO PHẠM VI & THỜI HẠN (cat.CatalogCodeAssignments)
        // =====================================================================
        public async Task<dynamic> AssignCatalogCodeAsync(
            Guid codeAssignmentId,
            Guid organizationId,
            AssignCatalogCodeRequest request,
            string? actor)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<dynamic>(
                "cat.usp_CatalogCode_Assign",
                new
                {
                    CodeAssignmentId = codeAssignmentId,
                    OrganizationId = organizationId,
                    request.ScopeType,
                    BranchCode = string.IsNullOrWhiteSpace(request.BranchCode) ? null : request.BranchCode.Trim().ToUpperInvariant(),
                    request.CodeType,
                    CodeValue = request.CodeValue.Trim().ToUpperInvariant(),
                    request.TargetType,
                    request.ProductId,
                    request.ProductVariantId,
                    request.EffectiveFromUtc,
                    request.EffectiveToUtc,
                    request.ConfirmOverride,
                    request.ReassignPrevious,
                    request.Reason,
                    Actor = string.IsNullOrWhiteSpace(actor) ? "system" : actor.Trim()
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic> RetireCatalogCodeAsync(
            Guid codeAssignmentId,
            Guid organizationId,
            string? branchCode,
            RetireCatalogCodeRequest request,
            string? actor)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<dynamic>(
                "cat.usp_CatalogCode_Retire",
                new
                {
                    CodeAssignmentId = codeAssignmentId,
                    OrganizationId = organizationId,
                    BranchCode = string.IsNullOrWhiteSpace(branchCode) ? null : branchCode.Trim().ToUpperInvariant(),
                    request.EffectiveToUtc,
                    request.Reason,
                    Actor = string.IsNullOrWhiteSpace(actor) ? "system" : actor.Trim()
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<List<dynamic>> ListCatalogCodesAsync(
            Guid organizationId,
            string? branchCode = null,
            Guid? productId = null,
            string? codeValue = null,
            bool includeRetired = true)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<dynamic>(
                "cat.usp_CatalogCode_List",
                new
                {
                    OrganizationId = organizationId,
                    BranchCode = string.IsNullOrWhiteSpace(branchCode) ? null : branchCode.Trim().ToUpperInvariant(),
                    ProductId = productId,
                    CodeValue = string.IsNullOrWhiteSpace(codeValue) ? null : codeValue.Trim().ToUpperInvariant(),
                    IncludeRetired = includeRetired
                },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        // =====================================================================
        // QUẢN LÝ NHIỀU HÌNH ẢNH SẢN PHẨM (100% Stored Procedure — cat.ProductImages)
        // =====================================================================
        public async Task<List<ProductImageDto>> GetProductImagesAsync(Guid productId, Guid? organizationId = null)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<ProductImageDto>(
                "cat.usp_ProductImage_GetByProduct",
                new { ProductId = productId, OrganizationId = organizationId },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<ProductImageDto> AddProductImageAsync(
            Guid productId,
            string imageUrl,
            int? displayOrder,
            bool setAsPrimary,
            Guid? organizationId = null)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<ProductImageDto>(
                "cat.usp_ProductImage_Add",
                new
                {
                    ProductImageId = Guid.NewGuid(),
                    ProductId = productId,
                    ImageUrl = imageUrl,
                    DisplayOrder = displayOrder,
                    SetAsPrimary = setAsPrimary,
                    OrganizationId = organizationId
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<List<ProductImageDto>> ReorderProductImagesAsync(
            Guid productId,
            IReadOnlyList<Guid> orderedImageIds,
            Guid? organizationId = null)
        {
            var orderedIdsJson = System.Text.Json.JsonSerializer.Serialize(orderedImageIds);
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<ProductImageDto>(
                "cat.usp_ProductImage_Reorder",
                new { ProductId = productId, OrderedIdsJson = orderedIdsJson, OrganizationId = organizationId },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<bool> DeleteProductImageAsync(Guid productId, Guid imageId, Guid? organizationId = null)
        {
            using var conn = _db.CreateConnection();
            var affected = await conn.ExecuteScalarAsync<int>(
                "cat.usp_ProductImage_Deactivate",
                new { ProductId = productId, ProductImageId = imageId, OrganizationId = organizationId },
                commandType: CommandType.StoredProcedure);
            return affected > 0;
        }

        // =====================================================================
        // CẤU HÌNH HIỂN THỊ STOREFRONT (100% Stored Procedure — cat.StorefrontDisplayConfigs)
        // =====================================================================
        public async Task<StorefrontDisplayConfigDto?> GetStorefrontDisplayConfigAsync(Guid organizationId, string industryCode)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<StorefrontDisplayConfigDto>(
                "cat.usp_StorefrontDisplayConfig_Get",
                new { OrganizationId = organizationId, IndustryCode = industryCode },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<StorefrontDisplayConfigDto?> UpsertStorefrontDisplayConfigAsync(
            Guid organizationId,
            string industryCode,
            string layoutPreset,
            string configJson,
            string? updatedBy)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<StorefrontDisplayConfigDto>(
                "cat.usp_StorefrontDisplayConfig_Upsert",
                new
                {
                    ConfigId = Guid.NewGuid(),
                    OrganizationId = organizationId,
                    IndustryCode = industryCode,
                    LayoutPreset = layoutPreset,
                    ConfigJson = configJson,
                    UpdatedBy = updatedBy
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<(dynamic? ProductInfo, List<dynamic> Conversions, List<dynamic> UnitPrices)> GetAllowedUnitsRawAsync(
            Guid organizationId, Guid productId, string? branchCode = null)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "cat.usp_Product_GetAllowedUnits",
                new
                {
                    OrganizationId = organizationId,
                    ProductId = productId,
                    BranchCode = string.IsNullOrWhiteSpace(branchCode) ? null : branchCode.Trim().ToUpperInvariant()
                },
                commandType: CommandType.StoredProcedure);

            var info = await multi.ReadFirstOrDefaultAsync<dynamic>();
            var conversions = multi.IsConsumed ? new List<dynamic>() : (await multi.ReadAsync<dynamic>()).ToList();
            var unitPrices = multi.IsConsumed ? new List<dynamic>() : (await multi.ReadAsync<dynamic>()).ToList();
            return (info, conversions, unitPrices);
        }

        public async Task<List<dynamic>> UpsertProductUnitPriceAsync(
            Guid organizationId, Guid productId, Guid? productVariantId, Guid unitId, string? branchCode, decimal sellingPrice, decimal? originalPrice)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<dynamic>(
                "cat.usp_ProductUnitPrice_Upsert",
                new
                {
                    OrganizationId = organizationId,
                    ProductId = productId,
                    ProductVariantId = productVariantId,
                    UnitId = unitId,
                    BranchCode = string.IsNullOrWhiteSpace(branchCode) ? null : branchCode.Trim().ToUpperInvariant(),
                    SellingPrice = sellingPrice,
                    OriginalPrice = originalPrice
                },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<int> DeleteUnitConversionAsync(Guid conversionId, Guid productId)
        {
            using var conn = _db.CreateConnection();
            return await conn.ExecuteScalarAsync<int>(
                "cat.usp_ProductUnitConversion_Delete",
                new { ConversionId = conversionId, ProductId = productId },
                commandType: CommandType.StoredProcedure);
        }
    }
}
