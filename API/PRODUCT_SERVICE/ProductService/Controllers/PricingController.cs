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
        [Authorize(Policy = "product.products.update")]
        public async Task<IActionResult> UpsertSchedule([FromBody] UpsertPriceScheduleRequest request)
        {
            var isOrgLevel = string.IsNullOrWhiteSpace(request.BranchCode) && string.IsNullOrWhiteSpace(_tenant.BranchCode);
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, null, request.BranchCode, requireOrganization: true, isOrgLevelMutation: isOrgLevel);
            request.BranchCode = string.IsNullOrWhiteSpace(request.BranchCode) ? scope.BranchCode : request.BranchCode.Trim().ToUpperInvariant();
            var id = await _service.UpsertPriceScheduleAsync(scope.OrganizationId, request, _current.Username ?? "admin");
            return Ok(ApiResponse<object>.Ok(new { priceScheduleId = id }, "Lưu quy định giá theo thời điểm thành công."));
        }

        [HttpDelete("schedules/{priceScheduleId:guid}")]
        [Authorize(Policy = "product.products.update")]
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
        [Authorize(Policy = "product.products.update")]
        public async Task<IActionResult> UpsertFormula([FromBody] UpsertPricingFormulaRequest request)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, null, null, requireOrganization: true, isOrgLevelMutation: true);
            var id = await _service.UpsertPricingFormulaAsync(scope.OrganizationId, request);
            return Ok(ApiResponse<object>.Ok(new { formulaId = id }, "Lưu mẫu công thức tính giá thành công."));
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
        }
    }
}
