using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Tenancy;
using IdentityService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityService.Controllers;

[ApiController]
[Route("api/hrm/payroll")]
[Authorize]
[RequireFeature("MODULE_ACCOUNTING")]
public sealed class PayrollController : ControllerBase
{
    private readonly PayrollAppService _service;
    private readonly TenantContext _tenant;

    public PayrollController(PayrollAppService service, TenantContext tenant)
    {
        _service = service;
        _tenant = tenant;
    }

    private Guid RequireOrgId() =>
        _tenant.OrganizationId ?? throw new UnauthorizedAccessException("Thiếu OrganizationId.");

    [HttpGet("runs")]
    [Authorize(Policy = "identity.users.manage")]
    public async Task<IActionResult> GetRuns()
    {
        var data = await _service.GetRunsAsync(RequireOrgId());
        return Ok(ApiResponse<object>.Ok(data));
    }

    [HttpPost("runs/generate")]
    [Authorize(Policy = "identity.users.manage")]
    public async Task<IActionResult> GenerateRun([FromBody] GeneratePayrollRunRequest req)
    {
        var data = await _service.GenerateRunAsync(RequireOrgId(), req);
        return Ok(ApiResponse<object>.Ok(data, "Đã tính bảng lương theo kỳ hiệu lực và vùng lương tối thiểu đã chọn."));
    }

    [HttpPost("runs/{payrollRunId:guid}/lock")]
    [Authorize(Policy = "identity.users.manage")]
    public async Task<IActionResult> LockAndEmitGl(Guid payrollRunId)
    {
        var data = await _service.LockAndEmitGlAsync(RequireOrgId(), payrollRunId, User.Identity?.Name ?? "hr_manager");
        return Ok(ApiResponse<object>.Ok(data ?? new { }, "Đã chốt kỳ lương và phát sự kiện hạch toán GL 334/338/3335."));
    }
}
