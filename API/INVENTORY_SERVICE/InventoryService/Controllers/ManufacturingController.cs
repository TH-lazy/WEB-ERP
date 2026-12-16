using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Tenancy;
using InventoryService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InventoryService.Controllers;

[ApiController]
[Route("api/manufacturing")]
[Authorize]
public sealed class ManufacturingController : ControllerBase
{
    private readonly ManufacturingAppService _service;
    private readonly TenantContext _tenant;

    public ManufacturingController(ManufacturingAppService service, TenantContext tenant)
    {
        _service = service;
        _tenant = tenant;
    }

    private Guid RequireOrgId() =>
        _tenant.OrganizationId ?? throw new UnauthorizedAccessException("Thiếu OrganizationId.");

    private string CurrentActor() => User?.Identity?.Name ?? "planner";

    [HttpGet("work-orders")]
    [Authorize(Policy = "inventory.stock.view")]
    public async Task<IActionResult> GetWorkOrders()
    {
        var data = await _service.GetWorkOrdersAsync(RequireOrgId());
        return Ok(ApiResponse<object>.Ok(data));
    }

    [HttpPost("mrp/net-requirements")]
    [Authorize(Policy = "inventory.stock.view")]
    public async Task<IActionResult> CalculateMrp([FromBody] List<MrpDemandLineDto> lines)
    {
        var data = await _service.CalculateMrpNetAsync(RequireOrgId(), lines);
        return Ok(ApiResponse<object>.Ok(data, "Đã tính toán nhu cầu vật tư ròng MRP."));
    }

    [HttpPost("work-orders/release")]
    [Authorize(Policy = "inventory.stock.manage")]
    public async Task<IActionResult> ReleaseWorkOrder([FromBody] ReleaseWorkOrderRequest req)
    {
        var data = await _service.ReleaseWorkOrderAsync(RequireOrgId(), req, CurrentActor());
        return Ok(ApiResponse<object>.Ok(data ?? new { }, "Đã phát hành lệnh sản xuất (Work Order)."));
    }

    [HttpPost("work-orders/{workOrderId:guid}/issue-materials")]
    [Authorize(Policy = "inventory.stock.manage")]
    public async Task<IActionResult> IssueMaterials(Guid workOrderId, [FromBody] IssueWorkOrderMaterialsRequest req)
    {
        var data = await _service.IssueMaterialsAsync(RequireOrgId(), workOrderId, req.MaterialCost, CurrentActor());
        return Ok(ApiResponse<object>.Ok(data ?? new { }, "Đã xuất nguyên vật liệu vào dở dang WIP 154."));
    }

    [HttpPost("work-orders/{workOrderId:guid}/complete")]
    [Authorize(Policy = "inventory.stock.manage")]
    public async Task<IActionResult> CompleteWorkOrder(Guid workOrderId, [FromBody] CompleteWorkOrderRequest req)
    {
        var data = await _service.CompleteWorkOrderAsync(RequireOrgId(), workOrderId, req, CurrentActor());
        return Ok(ApiResponse<object>.Ok(data ?? new { }, "Đã nghiệm thu thành phẩm (TK 155) và kết chuyển giá thành WIP 154."));
    }
}
