using CrmService.Services;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CrmService.Controllers;

[ApiController]
[Route("api/customers")]
[Authorize]
[RequireFeature("MODULE_ACCOUNTING")]
public sealed class CreditDunningController : ControllerBase
{
    private readonly CreditAndDunningAppService _service;
    private readonly TenantContext _tenant;

    public CreditDunningController(CreditAndDunningAppService service, TenantContext tenant)
    {
        _service = service;
        _tenant = tenant;
    }

    private Guid RequireOrgId() =>
        _tenant.OrganizationId ?? throw new UnauthorizedAccessException("Thiếu OrganizationId.");

    [HttpGet("{customerId:guid}/credit-check")]
    [Authorize(Policy = "crm.customers.view")]
    public async Task<IActionResult> CheckCredit(Guid customerId, [FromQuery] decimal orderTotal = 0m)
    {
        var data = await _service.CheckCreditExposureAsync(RequireOrgId(), customerId, orderTotal);
        return Ok(ApiResponse<object>.Ok(data ?? new { }, "Kiểm tra hạn mức tín dụng khách hàng thành công."));
    }

    [HttpGet("internal/{customerId:guid}/credit-check")]
    [Authorize(Policy = "internal.system")]
    public async Task<IActionResult> CheckCreditInternal(Guid customerId, [FromQuery] decimal orderTotal = 0m)
    {
        var data = await _service.CheckCreditExposureAsync(RequireOrgId(), customerId, orderTotal);
        return Ok(ApiResponse<object>.Ok(data ?? new { }));
    }

    [HttpGet("reports/ar-aging")]
    [Authorize(Policy = "crm.debt.view")]
    public async Task<IActionResult> GetArAging([FromQuery] DateTime? asOfDate = null)
    {
        var rows = await _service.GetArAgingReportAsync(RequireOrgId(), asOfDate);
        return Ok(ApiResponse<object>.Ok(rows, "Lấy báo cáo tuổi nợ phải thu AR thành công."));
    }

    [HttpPost("dunning/run")]
    [Authorize(Policy = "crm.debt.view")]
    public async Task<IActionResult> RunDunning()
    {
        var result = await _service.RunDunningBatchAsync(RequireOrgId());
        return Ok(ApiResponse<object>.Ok(result ?? new { }, "Đã chạy tác vụ nhắc nợ & kiểm soát tín dụng (Dunning)."));
    }
}
