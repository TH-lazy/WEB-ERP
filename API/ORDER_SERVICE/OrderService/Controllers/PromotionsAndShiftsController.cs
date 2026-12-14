using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Integrations;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderService.Models;
using OrderService.Services;

namespace OrderService.Controllers
{
    [ApiController]
    [Route("api/promotions")]
    public sealed class PromotionsController : ControllerBase
    {
        private readonly OrderV17AppService _service;
        private readonly TenantContext _tenant;
        private readonly CurrentUserContext _current;

        public PromotionsController(OrderV17AppService service, TenantContext tenant, CurrentUserContext current)
        {
            _service = service;
            _tenant = tenant;
            _current = current;
        }

        [HttpGet]
        [Authorize(Policy = "order.orders.view")]
        [RequireFeature("MODULE_PROMOTIONS")]
        public async Task<IActionResult> GetAll([FromQuery] bool includeInactive = false)
        {
            var rows = await _service.GetPromotionsAsync(_tenant.OrganizationId, includeInactive);
            return Ok(ApiResponse<object>.Ok(rows));
        }

        [HttpPost]
        [Authorize(Policy = "order.orders.update")]
        [RequireFeature("MODULE_PROMOTIONS")]
        public async Task<IActionResult> Upsert([FromBody] UpsertPromotionRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var saved = await _service.UpsertPromotionAsync(_tenant.OrganizationId.Value, req, _current.Username ?? "admin");
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã lưu chương trình khuyến mãi thành công."));
        }

        [HttpPost("evaluate")]
        [AllowAnonymous]
        public async Task<IActionResult> Evaluate([FromBody] EvaluatePromotionRequest req)
        {
            var orgId = _tenant.OrganizationId ?? req.OrganizationId ?? Guid.Empty;
            var custRef = _current.IsCustomer ? _current.Username : req.CustomerRef;
            var res = await _service.EvaluatePromotionAsync(orgId, req.PromoCode, req.Subtotal, req.ShippingFee, req.Channel, custRef);
            return Ok(ApiResponse<PromotionEvaluationResult>.Ok(res, res.Message));
        }
    }

    [ApiController]
    [Route("api/shifts")]
    public sealed class PosShiftsController : ControllerBase
    {
        private readonly OrderV17AppService _service;
        private readonly TenantContext _tenant;
        private readonly CurrentUserContext _current;

        public PosShiftsController(OrderV17AppService service, TenantContext tenant, CurrentUserContext current)
        {
            _service = service;
            _tenant = tenant;
            _current = current;
        }

        [HttpPost("open")]
        [Authorize(Policy = "order.orders.create")]
        public async Task<IActionResult> Open([FromBody] OpenPosShiftRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var shift = await _service.OpenPosShiftAsync(_tenant.OrganizationId.Value, req, _current.Username ?? "cashier");
            return Ok(ApiResponse<object>.Ok(shift ?? new { }, "Đã mở ca làm việc & chốt quỹ đầu ca thành công."));
        }

        [HttpGet("current")]
        [Authorize(Policy = "order.orders.view")]
        public async Task<IActionResult> GetCurrent([FromQuery] bool allCashiers = false, [FromQuery] bool revealExpected = false)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var canReveal = revealExpected && (_current.HasPermission("accounting.reports.view")
                || _current.Roles.Any(r => string.Equals(r, "ADMIN", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(r, "ORG_ADMIN", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(r, "SYS_ADMIN", StringComparison.OrdinalIgnoreCase)));
            var data = await _service.GetCurrentPosShiftAsync(_tenant.OrganizationId.Value, allCashiers ? null : _current.Username, maskExpectedForBlindCount: !canReveal);
            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpPost("{shiftId:guid}/cash-movement")]
        [Authorize(Policy = "order.orders.create")]
        public async Task<IActionResult> AddCashMovement(Guid shiftId, [FromBody] PosShiftCashMovementRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var data = await _service.AddCashMovementAsync(shiftId, _tenant.OrganizationId.Value, req, _current.Username ?? "cashier");
            return Ok(ApiResponse<object>.Ok(data ?? new { }, "Đã ghi nhận thu/chi két tiền trong ca."));
        }

        [HttpPost("{shiftId:guid}/close")]
        [Authorize(Policy = "order.orders.create")]
        public async Task<IActionResult> Close(Guid shiftId, [FromBody] ClosePosShiftRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var data = await _service.ClosePosShiftAsync(shiftId, _tenant.OrganizationId.Value, req, _current.Username ?? "cashier");
            return Ok(ApiResponse<object>.Ok(data ?? new { }, "Đã chốt ca làm việc và lưu chênh lệch két tiền."));
        }

        [HttpGet("history")]
        [Authorize(Policy = "order.orders.view")]
        public async Task<IActionResult> GetHistory([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var data = await _service.GetPosShiftHistoryAsync(_tenant.OrganizationId.Value, page, pageSize);
            return Ok(ApiResponse<object>.Ok(data));
        }
    }

    [ApiController]
    [Route("api/orders")]
    public sealed class OrderGovernanceController : ControllerBase
    {
        private readonly OrderV17AppService _service;
        private readonly TenantContext _tenant;
        private readonly CurrentUserContext _current;

        public OrderGovernanceController(OrderV17AppService service, TenantContext tenant, CurrentUserContext current)
        {
            _service = service;
            _tenant = tenant;
            _current = current;
        }

        [HttpGet("quarantine")]
        [Authorize(Policy = "order.orders.view")]
        public async Task<IActionResult> GetQuarantine([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var data = await _service.GetQuarantinePagedAsync(_tenant.OrganizationId.Value, page, pageSize);
            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpPost("{orderId:guid}/quarantine-decision")]
        [Authorize(Policy = "order.orders.update")]
        public async Task<IActionResult> DecideQuarantine(Guid orderId, [FromBody] QuarantineDecisionRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var data = await _service.DecideQuarantineAsync(orderId, _tenant.OrganizationId.Value, req.Decision, _current.Username ?? "admin", req.Reason);
            return Ok(ApiResponse<object>.Ok(data ?? new { }, "Đã cập nhật trạng thái kiểm duyệt đơn nghi vấn."));
        }

        [HttpGet("outbox/dead-letters")]
        [Authorize(Policy = "order.orders.update")]
        public async Task<IActionResult> GetDeadLetters([FromQuery] int top = 50)
        {
            // DEF-V17-003: Cô lập tuyệt đối Outbox DLQ theo Tenant (trừ Platform SuperAdmin)
            if (!_tenant.IsPlatformAdmin && (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty))
                return Forbid();
            var rows = await _service.GetOutboxDeadLettersAsync(_tenant.OrganizationId, _tenant.IsPlatformAdmin, top);
            return Ok(ApiResponse<object>.Ok(rows));
        }

        [HttpPost("outbox/{outboxMessageId:long}/replay")]
        [Authorize(Policy = "order.orders.update")]
        public async Task<IActionResult> ReplayDeadLetter(long outboxMessageId)
        {
            if (!_tenant.IsPlatformAdmin && (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty))
                return Forbid();
            var res = await _service.ReplayOutboxMessageAsync(outboxMessageId, _tenant.OrganizationId, _tenant.IsPlatformAdmin);
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã đưa sự kiện Outbox trở lại hàng đợi phát hành."));
        }
    }

    [ApiController]
    [Route("api/integrations")]
    public sealed class PartnerIntegrationsController : ControllerBase
    {
        [HttpPost("shipping/quote")]
        [AllowAnonymous]
        public IActionResult EstimateShipping([FromBody] ShippingQuoteApiRequest req)
        {
            var quote = VietnamShippingRateCalculator.EstimateRate(new ShippingRateRequest(
                req.CarrierCode, req.FromProvince, req.ToProvince, req.WeightGrams, req.CodAmountVnd, req.DeclaredValueVnd));
            return Ok(ApiResponse<ShippingRateQuote>.Ok(quote, "Tính phí vận chuyển 3PL thành công."));
        }

        [HttpPost("einvoice/preview-xml")]
        [Authorize(Policy = "order.orders.view")]
        public IActionResult PreviewEInvoiceXml([FromBody] EInvoiceXmlInput req)
        {
            var xml = VietnamEInvoiceXmlBuilder.BuildNd123Xml(req);
            return Ok(ApiResponse<object>.Ok(new { format = "ND123_TT78_XML", xml }, "Tạo XML hóa đơn điện tử chuẩn NĐ 123/TT 78 thành công."));
        }
    }
}
