using CrmService.Services;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CrmService.Controllers;

[ApiController]
[Route("api/privacy")]
[Authorize]
[RequireFeature("MODULE_WORKFLOW")]
public sealed class PrivacyComplianceController : ControllerBase
{
    private readonly PiiComplianceAppService _service;
    private readonly TenantContext _tenant;

    public PrivacyComplianceController(PiiComplianceAppService service, TenantContext tenant)
    {
        _service = service;
        _tenant = tenant;
    }

    private Guid RequireOrgId() =>
        _tenant.OrganizationId ?? throw new UnauthorizedAccessException("Thiếu OrganizationId.");

    private string CurrentActor() => User?.Identity?.Name ?? "dpo_admin";

    [HttpGet("customers/{customerId:guid}/export")]
    [Authorize(Policy = "crm.customers.view")]
    public async Task<IActionResult> ExportPii(Guid customerId)
    {
        var pkg = await _service.ExportCustomerPiiAsync(RequireOrgId(), customerId, CurrentActor());
        return Ok(ApiResponse<object>.Ok(pkg, "Xuất dữ liệu cá nhân theo NĐ 13 / GDPR thành công."));
    }

    [HttpPost("customers/{customerId:guid}/anonymize")]
    [Authorize(Policy = "crm.customers.manage")]
    public async Task<IActionResult> AnonymizePii(Guid customerId, [FromBody] AnonymizeCustomerRequest req)
    {
        var res = await _service.AnonymizeCustomerPiiAsync(RequireOrgId(), customerId, req.Reason, CurrentActor());
        return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã ẩn danh hóa dữ liệu cá nhân PII mà vẫn bảo toàn toàn vẹn kế toán/thuế."));
    }
}
