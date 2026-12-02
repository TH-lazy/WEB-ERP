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
            [FromQuery] string? industryCode = null,
            [FromQuery] DateTime? atUtc = null,
            [FromQuery] bool includeHistory = false)
        {
            var effectiveOrg = _tenant.OrganizationId ?? organizationId;
            if (!effectiveOrg.HasValue || effectiveOrg.Value == Guid.Empty)
                return Ok(ApiResponse<List<PriceScheduleDto>>.Ok(new List<PriceScheduleDto>(), "Chưa xác định cửa hàng hiện tại."));
            var data = await _service.GetPriceSchedulesAsync(effectiveOrg, industryCode, atUtc, includeHistory);
            return Ok(ApiResponse<List<PriceScheduleDto>>.Ok(data, "Lấy bảng quy định giá theo thời điểm thành công."));
        }

        [HttpPost("schedules")]
        [Authorize(Policy = "product.products.update")]
        public async Task<IActionResult> UpsertSchedule([FromBody] UpsertPriceScheduleRequest request)
        {
            var orgId = _tenant.OrganizationId ?? throw new BusinessException("Không xác định được cửa hàng hiện tại.");
            var id = await _service.UpsertPriceScheduleAsync(orgId, request, _current.Username ?? "admin");
            return Ok(ApiResponse<object>.Ok(new { priceScheduleId = id }, "Lưu quy định giá theo thời điểm thành công."));
        }

        [HttpDelete("schedules/{priceScheduleId:guid}")]
        [Authorize(Policy = "product.products.update")]
        public async Task<IActionResult> DeactivateSchedule(Guid priceScheduleId)
        {
            await _service.DeactivatePriceScheduleAsync(priceScheduleId, _tenant.OrganizationId);
            return Ok(ApiResponse<object>.Ok(new { priceScheduleId }, "Đã ngừng áp dụng mức giá này."));
        }

        [HttpGet("formulas")]
        [AllowAnonymous]
        public async Task<IActionResult> GetFormulas(
            [FromQuery] Guid? organizationId = null,
            [FromQuery] string? industryCode = null,
            [FromQuery] bool includeInactive = false)
        {
            var effectiveOrg = _tenant.OrganizationId ?? organizationId;
            if (!effectiveOrg.HasValue || effectiveOrg.Value == Guid.Empty)
                return Ok(ApiResponse<List<PricingFormulaDto>>.Ok(new List<PricingFormulaDto>(), "Chưa xác định cửa hàng hiện tại."));
            var data = await _service.GetPricingFormulasAsync(effectiveOrg, industryCode, includeInactive);
            return Ok(ApiResponse<List<PricingFormulaDto>>.Ok(data, "Lấy mẫu công thức bán hàng thành công."));
        }

        [HttpPost("formulas")]
        [Authorize(Policy = "product.products.update")]
        public async Task<IActionResult> UpsertFormula([FromBody] UpsertPricingFormulaRequest request)
        {
            var orgId = _tenant.OrganizationId ?? throw new BusinessException("Không xác định được cửa hàng hiện tại.");
            var id = await _service.UpsertPricingFormulaAsync(orgId, request);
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
    }
}
