using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Pricing;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductService.Models;
using ProductService.Services;

namespace ProductService.Controllers
{
    [ApiController]
    [Route("api/pricing")]
    public class PricingController : ControllerBase
    {
        private readonly MasterDataService _service;
        private readonly TenantContext _tenant;
        private readonly CurrentUserContext _current;

        public PricingController(MasterDataService service, TenantContext tenant, CurrentUserContext current)
        {
            _service = service;
            _tenant = tenant;
            _current = current;
        }

        [HttpGet("schedules")]
        [AllowAnonymous]
        public async Task<IActionResult> GetSchedules(
            [FromQuery] Guid? organizationId = null,
            [FromQuery] string? branchCode = null,
            [FromQuery] string? industryCode = null,
            [FromQuery] DateTime? atUtc = null,
            [FromQuery] bool includeHistory = false)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, organizationId, branchCode, requireOrganization: false);
            if (scope.OrganizationId == Guid.Empty)
                return Ok(ApiResponse<List<PriceScheduleDto>>.Ok(new List<PriceScheduleDto>(), "Chưa xác định cửa hàng hiện tại."));

            var data = await _service.GetPriceSchedulesAsync(scope.OrganizationId, industryCode, atUtc, includeHistory, scope.BranchCode);
            return Ok(ApiResponse<List<PriceScheduleDto>>.Ok(data, "Lấy bảng quy định giá theo thời điểm thành công."));
        }

        [HttpPost("schedules")]
        [Authorize(Policy = "pricing.prices.manage")]
        public async Task<IActionResult> UpsertSchedule([FromBody] UpsertPriceScheduleRequest request)
        {
            var isOrgLevel = string.IsNullOrWhiteSpace(request.BranchCode) && string.IsNullOrWhiteSpace(_tenant.BranchCode);
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, null, request.BranchCode, requireOrganization: true, isOrgLevelMutation: isOrgLevel);
            request.BranchCode = string.IsNullOrWhiteSpace(request.BranchCode) ? scope.BranchCode : request.BranchCode.Trim().ToUpperInvariant();
            var (priceScheduleId, itemCode) = await _service.UpsertPriceScheduleAsync(scope.OrganizationId, request, _current.Username ?? "admin");
            return Ok(ApiResponse<object>.Ok(new { priceScheduleId, itemCode }, $"Lưu quy định giá ({itemCode}) thành công."));
        }

        [HttpDelete("schedules/{priceScheduleId:guid}")]
        [Authorize(Policy = "pricing.prices.manage")]
        public async Task<IActionResult> DeactivateSchedule(Guid priceScheduleId)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, null, null, requireOrganization: true, isOrgLevelMutation: true);
            await _service.DeactivatePriceScheduleAsync(priceScheduleId, scope.OrganizationId);
            return Ok(ApiResponse<object>.Ok(new { priceScheduleId }, "Đã ngừng áp dụng mức giá này."));
        }

        [HttpGet("formulas")]
        [AllowAnonymous]
        public async Task<IActionResult> GetFormulas(
            [FromQuery] Guid? organizationId = null,
            [FromQuery] string? industryCode = null,
            [FromQuery] bool includeInactive = false)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, organizationId, null, requireOrganization: false);
            if (scope.OrganizationId == Guid.Empty)
                return Ok(ApiResponse<List<PricingFormulaDto>>.Ok(new List<PricingFormulaDto>(), "Chưa xác định cửa hàng hiện tại."));

            var data = await _service.GetPricingFormulasAsync(scope.OrganizationId, industryCode, includeInactive);
            return Ok(ApiResponse<List<PricingFormulaDto>>.Ok(data, "Lấy mẫu công thức bán hàng thành công."));
        }

        [HttpPost("formulas")]
        [Authorize(Policy = "pricing.prices.manage")]
        public async Task<IActionResult> UpsertFormula([FromBody] UpsertPricingFormulaRequest request)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, null, null, requireOrganization: true, isOrgLevelMutation: true);
            var (formulaId, formulaCode) = await _service.UpsertPricingFormulaAsync(scope.OrganizationId, request);
            return Ok(ApiResponse<object>.Ok(new { formulaId, formulaCode }, $"Lưu mẫu công thức tính giá ({formulaCode}) thành công."));
        }

        // =====================================================================
        // V8.0 (IMP-ARCH-002): BẢNG GIÁ NGÀY CARRY-FORWARD, PUBLIC TV BOARD & GÁN CÔNG THỨC DANH MỤC
        // =====================================================================

        [HttpGet("daily-board")]
        [Authorize(Policy = "pricing.prices.view")]
        public async Task<IActionResult> GetDailyBoard(
            [FromQuery] string? branchCode = null,
            [FromQuery] string? industryCode = null,
            [FromQuery] DateTime? businessDate = null,
            [FromQuery] bool publishedOnly = false,
            [FromQuery] bool changedTodayOnly = false)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(_tenant, _current, null, branchCode, requireOrganization: true);
            var data = await _service.GetDailyPriceBoardAsync(
                scope.OrganizationId, scope.BranchCode, industryCode, businessDate, publishedOnly, changedTodayOnly);
            return Ok(ApiResponse<DailyPriceBoardResponseDto>.Ok(data, "Lấy bảng giá hiệu lực theo ngày (Carry-Forward) thành công."));
        }

        [HttpPost("schedules/bulk-publish")]
        [Authorize(Policy = "pricing.prices.manage")]
        public async Task<IActionResult> BulkPublishSchedules([FromBody] BulkPublishPriceScheduleRequest request)
        {
            var isOrgLevel = string.IsNullOrWhiteSpace(request.BranchCode) && string.IsNullOrWhiteSpace(_tenant.BranchCode);
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, null, request.BranchCode, requireOrganization: true, isOrgLevelMutation: isOrgLevel);
            request.BranchCode = string.IsNullOrWhiteSpace(request.BranchCode) ? scope.BranchCode : request.BranchCode.Trim().ToUpperInvariant();
            var res = await _service.BulkPublishPriceSchedulesAsync(scope.OrganizationId, request, _current.Username ?? "admin");
            return Ok(ApiResponse<object>.Ok(res, "Công bố phiên giá mới hàng loạt thành công."));
        }

        [HttpGet("public/price-board")]
        [AllowAnonymous]
        public async Task<IActionResult> GetPublicPriceBoard(
            [FromQuery] string? orgCode = null,
            [FromQuery] Guid? organizationId = null,
            [FromQuery] string? branchCode = null,
            [FromQuery] string? industryCode = null,
            [FromQuery] DateTime? businessDate = null)
        {
            var effectiveOrgId = organizationId ?? _tenant.OrganizationId;
            var data = await _service.GetPublicPriceBoardAsync(orgCode, effectiveOrgId, branchCode, industryCode, businessDate);
            return Ok(ApiResponse<PublicPriceBoardResponseDto>.Ok(data, "Lấy bảng giá niêm yết công khai thành công."));
        }

        [HttpPost("formulas/{formulaId:guid}/bind-categories")]
        [Authorize(Policy = "pricing.prices.manage")]
        public async Task<IActionResult> BindFormulaCategories(Guid formulaId, [FromBody] BindFormulaCategoriesRequest request)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, null, null, requireOrganization: true, isOrgLevelMutation: true);
            var boundCount = await _service.BindFormulaCategoriesAsync(scope.OrganizationId, formulaId, request);
            return Ok(ApiResponse<object>.Ok(
                new { formulaId, boundCategoryCount = boundCount },
                $"Đã gán công thức mặc định cho {boundCount} danh mục thành công."));
        }

        [HttpPost("calculate")]
        [AllowAnonymous]
        public IActionResult Calculate([FromBody] FormulaPricingEngine.CalculationInput input)
        {
            try
            {
                var result = FormulaPricingEngine.Calculate(input);
                return Ok(ApiResponse<FormulaPricingEngine.CalculationResult>.Ok(result, "Tính giá theo công thức thành công."));
            }
            catch (ArgumentException ex)
            {
                throw new BusinessException(ex.Message);
            }
            catch (OverflowException)
            {
                throw new BusinessException("Giá trị tính giá vượt quá giới hạn số học cho phép.");
            }
        }

        /// <summary>
        /// Tính giá trị thu mua vàng / hàng theo BuyPrice tại thời điểm giao dịch.
        /// </summary>
        [HttpPost("calculate-buyback")]
        [AllowAnonymous]
        public IActionResult CalculateBuyback([FromBody] FormulaPricingEngine.BuybackInput input)
        {
            try
            {
                var result = FormulaPricingEngine.CalculateBuyback(input);
                return Ok(ApiResponse<FormulaPricingEngine.BuybackResult>.Ok(result, "Tính giá trị thu mua theo BuyPrice thành công."));
            }
            catch (ArgumentException ex)
            {
                throw new BusinessException(ex.Message);
            }
            catch (OverflowException)
            {
                throw new BusinessException("Giá trị tính giá vượt quá giới hạn số học cho phép.");
            }
        }

        /// <summary>
        /// Tính chênh lệch giao dịch thu đổi (Bán mới − Thu mua cũ theo BuyPrice).
        /// </summary>
        [HttpPost("calculate-trade-in")]
        [AllowAnonymous]
        public IActionResult CalculateTradeIn([FromBody] TradeInCalculationRequest request)
        {
            try
            {
                var result = FormulaPricingEngine.CalculateTradeIn(request.Sale, request.Buyback);
                return Ok(ApiResponse<FormulaPricingEngine.TradeInResult>.Ok(result, "Tính chênh lệch thu đổi thành công."));
            }
            catch (ArgumentException ex)
            {
                throw new BusinessException(ex.Message);
            }
            catch (OverflowException)
            {
                throw new BusinessException("Giá trị tính giá vượt quá giới hạn số học cho phép.");
            }
        }

        // =====================================================================
        // V7.0: QUẢN LÝ GIÁ BÁN, BẢNG GIÁ ĐA CẤP, BIÊN LỢI NHUẬN & ĐỒNG BỘ GIÁ VỐN
        // =====================================================================

        [HttpGet("matrix")]
        [Authorize(Policy = "pricing.prices.view")]
        public async Task<IActionResult> GetPricingMatrix(
            [FromQuery] string? branchCode = null,
            [FromQuery] string? search = null,
            [FromQuery] Guid? categoryId = null,
            [FromQuery] string marginStatus = "ALL",
            [FromQuery] decimal lowMarginThreshold = 10m,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(_tenant, _current, null, branchCode, requireOrganization: true);
            var data = await _service.GetPricingMatrixPagedAsync(
                scope.OrganizationId, scope.BranchCode, search, categoryId, marginStatus, lowMarginThreshold, page, pageSize);
            return Ok(ApiResponse<object>.Ok(data, "Lấy ma trận quản lý giá & biên lợi nhuận thành công."));
        }

        [HttpPost("bulk-update")]
        [Authorize(Policy = "pricing.prices.manage")]
        public async Task<IActionResult> BulkUpdatePricing([FromBody] BulkPriceUpdateRequest request)
        {
            var isOrgLevel = string.IsNullOrWhiteSpace(request.BranchCode) && string.IsNullOrWhiteSpace(_tenant.BranchCode);
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, null, request.BranchCode, requireOrganization: true, isOrgLevelMutation: isOrgLevel);
            request.BranchCode = string.IsNullOrWhiteSpace(request.BranchCode) ? scope.BranchCode : request.BranchCode.Trim().ToUpperInvariant();
            var updatedCount = await _service.BulkUpdatePricingAsync(scope.OrganizationId, request, _current.Username ?? "admin");
            return Ok(ApiResponse<object>.Ok(new { updatedCount }, $"Đã cập nhật giá bán cho {updatedCount} SKU thành công."));
        }

        [HttpGet("price-lists")]
        [Authorize(Policy = "pricing.prices.view")]
        public async Task<IActionResult> GetPriceLists([FromQuery] bool includeInactive = false)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(_tenant, _current, null, null, requireOrganization: true);
            var data = await _service.GetPriceListsAsync(scope.OrganizationId, includeInactive);
            return Ok(ApiResponse<List<dynamic>>.Ok(data, "Lấy danh sách bảng giá đa cấp thành công."));
        }

        [HttpPost("price-lists")]
        [Authorize(Policy = "pricing.prices.manage")]
        public async Task<IActionResult> UpsertPriceList([FromBody] UpsertPriceListRequest request)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(_tenant, _current, null, request.BranchCode, requireOrganization: true);
            var id = await _service.UpsertPriceListAsync(scope.OrganizationId, request);
            return Ok(ApiResponse<object>.Ok(new { priceListId = id }, "Lưu bảng giá đa cấp thành công."));
        }

        [HttpPost("resolve-price")]
        [Authorize]
        public async Task<IActionResult> ResolvePrice([FromBody] ResolvePriceRequest request)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(_tenant, _current, null, request.BranchCode, requireOrganization: true);
            request.BranchCode = string.IsNullOrWhiteSpace(request.BranchCode) ? scope.BranchCode : request.BranchCode.Trim().ToUpperInvariant();
            var raw = await _service.ResolveEffectivePriceAsync(scope.OrganizationId, request);

            // BR-06: Ẩn giá vốn thô đối với tài khoản không có quyền pricing.cost.view
            var canViewCost = _current.HasPermission("pricing.cost.view")
                || _current.Roles.Any(r => string.Equals(r, "ADMIN", StringComparison.OrdinalIgnoreCase) || string.Equals(r, "ORG_ADMIN", StringComparison.OrdinalIgnoreCase));
            if (!canViewCost && raw is IDictionary<string, object> dict)
            {
                decimal effPrice = dict.TryGetValue("EffectivePrice", out var ep) && ep != null ? Convert.ToDecimal(ep) : 0m;
                decimal? minPrice = dict.TryGetValue("MinSellingPrice", out var mp) && mp != null && mp != DBNull.Value ? Convert.ToDecimal(mp) : null;
                decimal latestCost = dict.TryGetValue("LatestCost", out var lc) && lc != null ? Convert.ToDecimal(lc) : 0m;
                return Ok(ApiResponse<object>.Ok(new
                {
                    variantId = request.VariantId,
                    effectivePrice = effPrice,
                    minSellingPrice = minPrice,
                    priceSource = dict.TryGetValue("PriceSource", out var ps) ? ps : "ORG_DEFAULT",
                    priceListCode = dict.TryGetValue("PriceListCode", out var plc) ? plc : null,
                    isBelowFloorPrice = (minPrice.HasValue && effPrice < minPrice.Value) || (latestCost > 0 && effPrice < latestCost)
                }, "Giải quyết giá bán hiệu lực thành công."));
            }

            return Ok(ApiResponse<object>.Ok(raw ?? new { }, "Giải quyết giá bán hiệu lực thành công."));
        }

        [HttpPost("internal/sync-cost-snapshots")]
        [Authorize(Policy = "internal.system")]
        public async Task<IActionResult> SyncCostSnapshots([FromBody] SyncCostSnapshotsRequest request)
        {
            var synced = await _service.SyncCostSnapshotsAsync(request);
            return Ok(ApiResponse<object>.Ok(new { synced }, $"Đã đồng bộ {synced} bản ghi giá vốn từ InventoryService."));
        }
    }
}
