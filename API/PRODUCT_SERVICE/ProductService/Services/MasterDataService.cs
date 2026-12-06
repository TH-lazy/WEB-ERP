using ERP.BuildingBlocks.Caching;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Validation;
using Microsoft.Data.SqlClient;
using ProductService.Models;
using ProductService.Repositories;

namespace ProductService.Services
{
    public class MasterDataService
    {
        private readonly MasterDataRepository _repo;
        private readonly IAppCacheService _cache;
        private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);

        public MasterDataService(MasterDataRepository repo, IAppCacheService cache)
        {
            _repo = repo;
            _cache = cache;
        }

        private static Exception MapSqlException(SqlException ex) =>
            SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) ?? (Exception)ex;

        public async Task<List<CategoryDto>> GetCategoriesAsync(Guid? organizationId = null, string? industryCode = null, bool includeInactive = false)
        {
            var ind = string.IsNullOrWhiteSpace(industryCode) ? "" : industryCode.Trim().ToUpperInvariant();
            return (await _cache.GetOrSetAsync($"cat:list:{organizationId}:{ind}:{includeInactive}", () => _repo.GetCategoriesAsync(organizationId, industryCode, includeInactive), CacheTtl)) ?? new();
        }

        public async Task<List<CategoryTreeNode>> GetCategoryTreeAsync(Guid? organizationId = null, string? industryCode = null, bool includeInactive = false)
        {
            var ind = string.IsNullOrWhiteSpace(industryCode) ? "" : industryCode.Trim().ToUpperInvariant();
            return (await _cache.GetOrSetAsync($"cat:tree:{organizationId}:{ind}:{includeInactive}", async () =>
            {
                var flat = await _repo.GetCategoriesAsync(organizationId, industryCode, includeInactive);
                var nodes = flat.ToDictionary(
                    c => c.CategoryId,
                    c => new CategoryTreeNode
                    {
                        CategoryId = c.CategoryId,
                        OrganizationId = c.OrganizationId,
                        IndustryCode = c.IndustryCode,
                        CategoryCode = c.CategoryCode,
                        CategoryName = c.CategoryName,
                        ParentCategoryId = c.ParentCategoryId,
                        DisplayOrder = c.DisplayOrder,
                        AttributeSchemaJson = c.AttributeSchemaJson,
                        DefaultVatRate = c.DefaultVatRate,
                        ShowOnBackoffice = c.ShowOnBackoffice,
                        ShowOnStorefront = c.ShowOnStorefront,
                        DefaultPricingFormulaId = c.DefaultPricingFormulaId,
                        DefaultPriceScheduleItemCode = c.DefaultPriceScheduleItemCode,
                        DefaultFormulaCode = c.DefaultFormulaCode,
                        DefaultFormulaName = c.DefaultFormulaName,
                        DefaultCalculationMode = c.DefaultCalculationMode,
                        IsActive = c.IsActive,
                        ProductCount = c.ProductCount,
                        TotalProductCount = c.TotalProductCount
                    });

                var roots = new List<CategoryTreeNode>();
                foreach (var node in nodes.Values)
                {
                    if (node.ParentCategoryId.HasValue && nodes.TryGetValue(node.ParentCategoryId.Value, out var parent))
                        parent.Children.Add(node);
                    else
                        roots.Add(node);
                }

                return roots;
            }, CacheTtl)) ?? new();
        }

        public async Task<(Guid CategoryId, string CategoryCode)> CreateCategoryAsync(CreateCategoryRequest request, Guid? organizationId = null)
        {
            request.CategoryCode = MasterDataValidator.ValidateOptionalCode(request.CategoryCode, "Mã danh mục ngành");
            if (string.IsNullOrWhiteSpace(request.CategoryName))
                throw new BusinessException("Tên danh mục ngành không được để trống.");
            MasterDataValidator.ValidateVatRate(request.DefaultVatRate);

            try
            {
                var created = await _repo.CreateCategoryAsync(Guid.NewGuid(), request, organizationId);
                await InvalidateCategoryCacheAsync(organizationId, request.IndustryCode);
                return created;
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task UpdateCategoryAsync(Guid categoryId, UpdateCategoryRequest request, Guid? organizationId = null)
        {
            if (string.IsNullOrWhiteSpace(request.CategoryName))
                throw new BusinessException("Tên danh mục ngành không được để trống.");
            MasterDataValidator.ValidateVatRate(request.DefaultVatRate);

            try
            {
                await _repo.UpdateCategoryAsync(categoryId, request, organizationId);
                await InvalidateCategoryCacheAsync(organizationId, request.IndustryCode);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task<int> MergeCategoriesAsync(Guid? organizationId, MergeCategoryRequest request)
        {
            if (request.SourceCategoryId == Guid.Empty || request.TargetCategoryId == Guid.Empty)
                throw new BusinessException("Vui lòng chọn cả danh mục nguồn và danh mục đích.");

            try
            {
                var moved = await _repo.MergeCategoriesAsync(organizationId, request);
                await InvalidateCategoryCacheAsync(organizationId, null);
                return moved;
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public Task<List<PriceScheduleDto>> GetPriceSchedulesAsync(
            Guid? organizationId,
            string? industryCode,
            DateTime? atUtc,
            bool includeHistory,
            string? branchCode = null)
            => _repo.GetPriceSchedulesAsync(organizationId, industryCode, atUtc, includeHistory, branchCode);

        public async Task<(Guid PriceScheduleId, string ItemCode)> UpsertPriceScheduleAsync(Guid organizationId, UpsertPriceScheduleRequest request, string? createdBy)
        {
            if (organizationId == Guid.Empty)
                throw new BusinessException("Thiếu OrganizationId cửa hàng hiện tại.");
            request.ItemCode = MasterDataValidator.ValidateOptionalCode(request.ItemCode, "Mã mặt hàng bảng giá");
            if (string.IsNullOrWhiteSpace(request.ItemName))
                throw new BusinessException("Tên mặt hàng (ItemName) không được để trống.");
            if (request.SellPrice < 0 || request.BuyPrice < 0)
                throw new BusinessException("Đơn giá không được âm.");

            try
            {
                var id = request.PriceScheduleId.HasValue && request.PriceScheduleId.Value != Guid.Empty
                    ? request.PriceScheduleId.Value
                    : Guid.NewGuid();
                return await _repo.UpsertPriceScheduleAsync(id, organizationId, request, createdBy);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task DeactivatePriceScheduleAsync(Guid scheduleId, Guid? organizationId)
        {
            try
            {
                await _repo.DeactivatePriceScheduleAsync(scheduleId, organizationId);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task<DailyPriceBoardResponseDto> GetDailyPriceBoardAsync(
            Guid organizationId,
            string? branchCode,
            string? industryCode,
            DateTime? businessDate,
            bool publishedOnly = false,
            bool changedTodayOnly = false)
        {
            try
            {
                var (items, org) = await _repo.GetEffectivePriceBoardAsync(
                    organizationId, null, branchCode, industryCode, businessDate, publishedOnly, changedTodayOnly);
                return new DailyPriceBoardResponseDto
                {
                    Organization = org,
                    Items = items,
                    UpdatedTodayCount = items.Count(i => string.Equals(i.PriceSourceStatus, "UPDATED_TODAY", StringComparison.OrdinalIgnoreCase)),
                    CarriedForwardCount = items.Count(i => string.Equals(i.PriceSourceStatus, "CARRIED_FORWARD", StringComparison.OrdinalIgnoreCase)),
                    PublishedCount = items.Count(i => i.IsPublishedToBoard)
                };
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task<PublicPriceBoardResponseDto> GetPublicPriceBoardAsync(
            string? orgCode,
            Guid? organizationId,
            string? branchCode,
            string? industryCode,
            DateTime? businessDate)
        {
            if (string.IsNullOrWhiteSpace(orgCode) && (!organizationId.HasValue || organizationId.Value == Guid.Empty))
                throw new BusinessException("Cần cung cấp orgCode hoặc organizationId để hiển thị Bảng Giá niêm yết.");

            try
            {
                var (items, org) = await _repo.GetEffectivePriceBoardAsync(
                    organizationId, orgCode, branchCode, industryCode, businessDate, publishedOnly: true, changedTodayOnly: false);

                // Strict Whitelist Mapping (AC-P04): ZERO cost/margin/internal notes fields exposed
                var publicItems = items.Select(i => new PublicPriceBoardItemDto
                {
                    ItemCode = i.ItemCode,
                    ItemName = i.ItemName,
                    UnitCode = i.UnitCode,
                    BuyPrice = i.BuyPrice,
                    SellPrice = i.SellPrice,
                    GoldPurityPercent = i.GoldPurityPercent,
                    PricingMode = i.PricingMode,
                    EffectiveFromUtc = i.EffectiveFromUtc,
                    BusinessDate = i.BusinessDate,
                    DisplayOrder = i.DisplayOrder,
                    BoardGroupName = i.BoardGroupName,
                    PreviousBuyPrice = i.PreviousBuyPrice,
                    PreviousSellPrice = i.PreviousSellPrice,
                    BuyDelta = i.BuyDelta,
                    SellDelta = i.SellDelta,
                    SellDeltaPercent = i.SellDeltaPercent,
                    PriceSourceStatus = i.PriceSourceStatus
                }).ToList();

                return new PublicPriceBoardResponseDto
                {
                    Organization = org,
                    Items = publicItems,
                    UpdatedTodayCount = publicItems.Count(i => string.Equals(i.PriceSourceStatus, "UPDATED_TODAY", StringComparison.OrdinalIgnoreCase)),
                    CarriedForwardCount = publicItems.Count(i => string.Equals(i.PriceSourceStatus, "CARRIED_FORWARD", StringComparison.OrdinalIgnoreCase)),
                    GeneratedAtUtc = DateTime.UtcNow
                };
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task<dynamic> BulkPublishPriceSchedulesAsync(Guid organizationId, BulkPublishPriceScheduleRequest request, string actor)
        {
            if (organizationId == Guid.Empty)
                throw new BusinessException("Thiếu OrganizationId cửa hàng hiện tại.");
            if (string.IsNullOrWhiteSpace(request.IndustryCode))
                throw new BusinessException("Thiếu IndustryCode cho bảng giá.");
            if (request.Items == null || request.Items.Count == 0)
                throw new BusinessException("Danh sách mặt hàng công bố giá không được trống.");
            foreach (var it in request.Items)
            {
                if (it is null)
                    throw new BusinessException("Danh sách công bố giá chứa phần tử null không hợp lệ.");
                if (string.IsNullOrWhiteSpace(it.ItemCode) || string.IsNullOrWhiteSpace(it.ItemName))
                    throw new BusinessException("Mã mặt hàng và Tên mặt hàng không được để trống.");
                if (it.BuyPrice < 0 || it.SellPrice < 0)
                    throw new BusinessException($"Đơn giá của mã '{it.ItemCode}' không được âm.");
            }

            try
            {
                return await _repo.BulkPublishPriceSchedulesAsync(organizationId, request, actor);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task<int> BindFormulaCategoriesAsync(Guid organizationId, Guid formulaId, BindFormulaCategoriesRequest request)
        {
            if (organizationId == Guid.Empty || formulaId == Guid.Empty)
                throw new BusinessException("Thiếu OrganizationId hoặc FormulaId.");
            try
            {
                var boundCount = await _repo.BindFormulaCategoriesAsync(organizationId, formulaId, request);
                await InvalidateCategoryCacheAsync(organizationId, null);
                return boundCount;
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public Task<List<PricingFormulaDto>> GetPricingFormulasAsync(Guid? organizationId, string? industryCode, bool includeInactive)
            => _repo.GetPricingFormulasAsync(organizationId, industryCode, includeInactive);

        public async Task<(Guid FormulaId, string FormulaCode)> UpsertPricingFormulaAsync(Guid organizationId, UpsertPricingFormulaRequest request)
        {
            if (organizationId == Guid.Empty)
                throw new BusinessException("Thiếu OrganizationId cửa hàng hiện tại.");
            request.FormulaCode = MasterDataValidator.ValidateOptionalCode(request.FormulaCode, "Mã công thức");
            if (string.IsNullOrWhiteSpace(request.FormulaName))
                throw new BusinessException("Tên công thức không được để trống.");

            try
            {
                var id = request.FormulaId.HasValue && request.FormulaId.Value != Guid.Empty
                    ? request.FormulaId.Value
                    : Guid.NewGuid();
                return await _repo.UpsertPricingFormulaAsync(id, organizationId, request);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task<IEnumerable<dynamic>> GetBrandsAsync(Guid? organizationId = null, string? industryCode = null, bool includeInactive = false)
        {
            var ind = string.IsNullOrWhiteSpace(industryCode) ? "" : industryCode.Trim().ToUpperInvariant();
            return (await _cache.GetOrSetAsync($"brand:list:{organizationId}:{ind}:{includeInactive}", async () => (await _repo.GetBrandsAsync(organizationId, industryCode, includeInactive)).ToList(), CacheTtl)) ?? new();
        }

        public async Task<Guid> CreateBrandAsync(CreateBrandRequest request, Guid? organizationId = null)
        {
            if (string.IsNullOrWhiteSpace(request.BrandCode) || string.IsNullOrWhiteSpace(request.BrandName))
                throw new BusinessException("BrandCode và BrandName không được để trống.");

            try
            {
                var id = await _repo.CreateBrandAsync(Guid.NewGuid(), request, organizationId);
                await _cache.RemoveAsync($"brand:list:{organizationId}::False");
                await _cache.RemoveAsync($"brand:list:{organizationId}::True");
                return id;
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task<IEnumerable<dynamic>> GetUnitsAsync(Guid? organizationId = null, string? industryCode = null, bool includeInactive = false)
        {
            var ind = string.IsNullOrWhiteSpace(industryCode) ? "" : industryCode.Trim().ToUpperInvariant();
            return (await _cache.GetOrSetAsync($"unit:list:{organizationId}:{ind}:{includeInactive}", async () => (await _repo.GetUnitsAsync(organizationId, industryCode, includeInactive)).ToList(), CacheTtl)) ?? new();
        }

        public async Task<Guid> CreateUnitAsync(CreateUnitRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.UnitCode) || string.IsNullOrWhiteSpace(request.UnitName))
                throw new BusinessException("UnitCode và UnitName không được để trống.");

            try
            {
                var id = await _repo.CreateUnitAsync(Guid.NewGuid(), request);
                await _cache.RemoveAsync("unit:list:False");
                await _cache.RemoveAsync("unit:list:True");
                return id;
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task<int> SyncCostSnapshotsAsync(SyncCostSnapshotsRequest request)
        {
            if (request == null || request.OrganizationId == Guid.Empty || request.Items == null || request.Items.Count == 0)
                return 0;

            foreach (var item in request.Items)
            {
                if (item is null)
                    throw new BusinessException("Danh sách đồng bộ giá vốn chứa phần tử null không hợp lệ.");
            }

            int synced = 0;
            try
            {
                foreach (var item in request.Items)
                {
                    if (item.ProductVariantId == Guid.Empty) continue;
                    await _repo.UpsertVariantCostSnapshotAsync(request.OrganizationId, item);
                    synced++;
                }
                return synced;
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<object> GetPricingMatrixPagedAsync(
            Guid organizationId,
            string? branchCode,
            string? search,
            Guid? categoryId,
            string marginStatus = "ALL",
            decimal lowMarginThreshold = 10m,
            int page = 1,
            int pageSize = 20)
        {
            var (validPage, validPageSize) = PaginationGuard.ValidateAndClamp(page, pageSize, 200);
            try
            {
                return await _repo.GetPricingMatrixPagedAsync(organizationId, branchCode, search, categoryId, marginStatus, lowMarginThreshold, validPage, validPageSize);
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<int> BulkUpdatePricingAsync(Guid organizationId, BulkPriceUpdateRequest request, string changedBy)
        {
            if (request?.Items == null || request.Items.Count == 0)
                throw new BusinessException("Danh sách sản phẩm cập nhật giá không được trống.");
            foreach (var it in request.Items)
            {
                if (it is null) throw new BusinessException("Danh sách cập nhật giá chứa phần tử null không hợp lệ.");
                if (it.ProductVariantId == Guid.Empty) throw new BusinessException("ProductVariantId không hợp lệ.");
                if (it.NewSellingPrice < 0) throw new BusinessException("Giá bán mới không được âm.");
                if (it.MinSellingPrice.HasValue && it.MinSellingPrice.Value < 0) throw new BusinessException("Giá sàn không được âm.");
                if (it.TargetMarginPercent.HasValue && (it.TargetMarginPercent.Value < 0 || it.TargetMarginPercent.Value >= 100))
                    throw new BusinessException("Biên lợi nhuận mục tiêu phải nằm trong [0, 100).");
            }
            try
            {
                return await _repo.BulkUpdatePricingAsync(organizationId, request, changedBy);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public Task<List<dynamic>> GetPriceListsAsync(Guid organizationId, bool includeInactive = false) =>
            _repo.GetPriceListsAsync(organizationId, includeInactive);

        public async Task<Guid> UpsertPriceListAsync(Guid organizationId, UpsertPriceListRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.PriceListCode) || string.IsNullOrWhiteSpace(request.PriceListName))
                throw new BusinessException("Mã bảng giá và Tên bảng giá là bắt buộc.");
            try
            {
                return await _repo.UpsertPriceListAsync(organizationId, request);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public Task<dynamic?> ResolveEffectivePriceAsync(Guid organizationId, ResolvePriceRequest request) =>
            _repo.ResolveEffectivePriceAsync(organizationId, request);

        private async Task InvalidateCategoryCacheAsync(Guid? organizationId, string? industryCode)
        {
            var ind = string.IsNullOrWhiteSpace(industryCode) ? "" : industryCode.Trim().ToUpperInvariant();
            var scopes = new[] { "", ind }.Distinct();
            foreach (var s in scopes)
            {
                await _cache.RemoveAsync($"cat:list:{organizationId}:{s}:False");
                await _cache.RemoveAsync($"cat:list:{organizationId}:{s}:True");
                await _cache.RemoveAsync($"cat:tree:{organizationId}:{s}:False");
                await _cache.RemoveAsync($"cat:tree:{organizationId}:{s}:True");
                await _cache.RemoveAsync($"cat:list::{s}:False");
                await _cache.RemoveAsync($"cat:list::{s}:True");
            }
        }
    }
}
