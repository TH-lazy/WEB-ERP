using AccountingService.Models;
using AccountingService.Services;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AccountingService.Controllers
{
    [ApiController]
    [Route("api/accounting")]
    public class AccountingController : ControllerBase
    {
        private readonly AccountingAppService _service;
        private readonly TenantContext _tenant;

        public AccountingController(AccountingAppService service, TenantContext tenant)
        {
            _service = service;
            _tenant = tenant;
        }

        [HttpGet("accounts")]
        [Authorize(Policy = "accounting.ledger.view")]
        [RequireFeature("MODULE_ACCOUNTING")]
        public async Task<IActionResult> GetAccounts()
        {
            var list = await _service.GetChartOfAccountsAsync();
            return Ok(ApiResponse<object>.Ok(list));
        }

        [HttpGet("journals")]
        [Authorize(Policy = "accounting.ledger.view")]
        [RequireFeature("MODULE_ACCOUNTING")]
        public async Task<IActionResult> GetJournals(
            [FromQuery] Guid? organizationId = null,
            [FromQuery] string? sourceType = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            var orgId = _tenant.OrganizationId ?? organizationId;
            var paged = await _service.GetJournalsPagedAsync(orgId, sourceType, page, pageSize);
            return Ok(ApiResponse<object>.Ok(paged));
        }

        [HttpPost("journals")]
        [Authorize(Policy = "accounting.ledger.post")]
        [RequireFeature("MODULE_ACCOUNTING")]
        public async Task<IActionResult> PostJournal([FromBody] PostJournalRequest req)
        {
            var orgId = _tenant.OrganizationId ?? req.OrganizationId;
            if (!orgId.HasValue || orgId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu ngữ cảnh OrganizationId hợp lệ.", ErrorCodes.ValidationError));
            req.CreatedBy ??= User.Identity?.Name ?? "ketoan";
            var res = await _service.PostJournalAsync(orgId.Value, req);
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Ghi sổ cái bút toán kép thành công."));
        }

        [HttpGet("reports/trial-balance")]
        [Authorize(Policy = "accounting.reports.view")]
        [RequireFeature("MODULE_ACCOUNTING")]
        public async Task<IActionResult> GetTrialBalance(
            [FromQuery] Guid? organizationId = null,
            [FromQuery] int days = 90)
        {
            var orgId = _tenant.OrganizationId ?? organizationId;
            var rows = await _service.GetTrialBalanceAsync(orgId, days);
            return Ok(ApiResponse<object>.Ok(rows));
        }

        [HttpGet("reports/income-statement")]
        [Authorize(Policy = "accounting.reports.view")]
        [RequireFeature("MODULE_ACCOUNTING")]
        public async Task<IActionResult> GetIncomeStatement(
            [FromQuery] Guid? organizationId = null,
            [FromQuery] int days = 90)
        {
            var orgId = _tenant.OrganizationId ?? organizationId;
            var pnl = await _service.GetIncomeStatementAsync(orgId, days);
            return Ok(ApiResponse<object>.Ok(pnl ?? new { }));
        }

        [HttpGet("reports/dashboard-pnl-trend")]
        [Authorize(Policy = "accounting.reports.view")]
        [RequireFeature("MODULE_ACCOUNTING")]
        public async Task<IActionResult> GetDashboardPnlTrend(
            [FromQuery] Guid? organizationId = null,
            [FromQuery] int days = 90)
        {
            var orgId = _tenant.OrganizationId ?? organizationId;
            var trend = await _service.GetDashboardPnlTrendAsync(orgId, days);
            return Ok(ApiResponse<object>.Ok(trend));
        }

        [HttpPost("events/order-paid")]
        [Authorize(Policy = "internal.system")]
        public async Task<IActionResult> OnOrderPaid([FromBody] AccountingOrderPaidEvent evt)
        {
            if (evt.OrganizationId == Guid.Empty && _tenant.OrganizationId.HasValue)
                evt.OrganizationId = _tenant.OrganizationId.Value;
            var res = await _service.HandleOrderPaidEventAsync(evt);
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã hạch toán bút toán OrderPaid (Idempotent)."));
        }

        [HttpPost("events/order-shipped")]
        [Authorize(Policy = "internal.system")]
        public async Task<IActionResult> OnOrderShipped([FromBody] AccountingOrderShippedEvent evt)
        {
            if (evt.OrganizationId == Guid.Empty && _tenant.OrganizationId.HasValue)
                evt.OrganizationId = _tenant.OrganizationId.Value;
            var res = await _service.HandleOrderShippedEventAsync(evt);
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã hạch toán giá vốn xuất kho OrderShipped (Idempotent)."));
        }

        [HttpPost("events/grn-received")]
        [Authorize(Policy = "internal.system")]
        public async Task<IActionResult> OnGrnReceived([FromBody] AccountingGrnReceivedEvent evt)
        {
            if (evt.OrganizationId == Guid.Empty && _tenant.OrganizationId.HasValue)
                evt.OrganizationId = _tenant.OrganizationId.Value;
            var res = await _service.HandleGrnReceivedEventAsync(evt);
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã hạch toán nhập kho GrnReceived Nợ 156 / Có 331 (Idempotent)."));
        }

        [HttpPost("events/order-returned")]
        [Authorize(Policy = "internal.system")]
        public async Task<IActionResult> OnOrderReturned([FromBody] AccountingOrderReturnedEvent evt)
        {
            if (evt.OrganizationId == Guid.Empty && _tenant.OrganizationId.HasValue)
                evt.OrganizationId = _tenant.OrganizationId.Value;
            var res = await _service.HandleOrderReturnedEventAsync(evt);
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã hạch toán giảm trừ doanh thu & đảo giá vốn OrderReturned (Idempotent)."));
        }

        [HttpPost("events/purchase-return")]
        [Authorize(Policy = "internal.system")]
        public async Task<IActionResult> OnPurchaseReturn([FromBody] AccountingPurchaseReturnEvent evt)
        {
            if (evt.OrganizationId == Guid.Empty && _tenant.OrganizationId.HasValue)
                evt.OrganizationId = _tenant.OrganizationId.Value;
            var res = await _service.HandlePurchaseReturnEventAsync(evt);
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã hạch toán trả hàng NCC Nợ 331 / Có 156 + 1331 (Idempotent)."));
        }

        [HttpPost("events/landed-cost")]
        [Authorize(Policy = "internal.system")]
        public async Task<IActionResult> OnLandedCost([FromBody] AccountingLandedCostEvent evt)
        {
            if (evt.OrganizationId == Guid.Empty && _tenant.OrganizationId.HasValue)
                evt.OrganizationId = _tenant.OrganizationId.Value;
            var res = await _service.HandleLandedCostEventAsync(evt);
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã hạch toán chi phí mua hàng Landed Cost Nợ 156 / Có 331 (Idempotent)."));
        }
    }
}
