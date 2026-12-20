using AccountingService.Services;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AccountingService.Controllers;

[ApiController]
[Route("api/accounting/fixed-assets")]
[Authorize]
[RequireFeature("MODULE_ACCOUNTING")]
public sealed class FixedAssetsController : ControllerBase
{
    private readonly FixedAssetsAppService _service;
    private readonly TenantContext _tenant;

    public FixedAssetsController(FixedAssetsAppService service, TenantContext tenant)
    {
        _service = service;
        _tenant = tenant;
    }

    private Guid RequireOrgId() =>
        _tenant.OrganizationId ?? throw new UnauthorizedAccessException("Thiếu OrganizationId.");

    private string CurrentActor() => User?.Identity?.Name ?? "ketoan";

    [HttpGet]
    [Authorize(Policy = "accounting.ledger.view")]
    public async Task<IActionResult> GetAll()
    {
        var data = await _service.GetAllAsync(RequireOrgId());
        return Ok(ApiResponse<object>.Ok(data));
    }

    [HttpPost]
    [Authorize(Policy = "accounting.ledger.post")]
    public async Task<IActionResult> Register([FromBody] RegisterFixedAssetRequest req)
    {
        var data = await _service.RegisterAsync(RequireOrgId(), req, CurrentActor());
        return Ok(ApiResponse<object>.Ok(data ?? new { }, "Đã ghi tăng tài sản cố định."));
    }

    [HttpPost("depreciation/run")]
    [Authorize(Policy = "accounting.ledger.post")]
    public async Task<IActionResult> RunMonthlyDepreciation([FromBody] RunDepreciationBatchRequest req)
    {
        var data = await _service.RunMonthlyDepreciationAsync(RequireOrgId(), req, CurrentActor());
        return Ok(ApiResponse<object>.Ok(data ?? new { }, "Đã chạy trích khấu hao tháng tự động (Nợ 641/642/627 / Có 214)."));
    }

    [HttpPost("{assetId:guid}/dispose")]
    [Authorize(Policy = "accounting.ledger.post")]
    public async Task<IActionResult> Dispose(Guid assetId, [FromBody] DisposeFixedAssetRequest req)
    {
        var data = await _service.DisposeAsync(RequireOrgId(), assetId, req, CurrentActor());
        return Ok(ApiResponse<object>.Ok(data ?? new { }, "Đã thanh lý tài sản cố định và hạch toán 211/214 -> 711/811."));
    }
}
