using System.ComponentModel.DataAnnotations;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Tenancy;
using InventoryService.Repositories;
using InventoryService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace InventoryService.Controllers;

public sealed class SetStandardCostRequest
{
    [Required] public Guid ProductVariantId { get; set; }
    [Range(0, 100_000_000_000)] public decimal StandardUnitCost { get; set; }
    public DateTime? EffectiveFrom { get; set; }
}

public sealed class InternalPurchaseReturnIssueRequest
{
    public Guid MessageId { get; set; }
    public Guid OrganizationId { get; set; }
    [Required] public string ReturnNo { get; set; } = string.Empty;
    [Required] public string WarehouseRef { get; set; } = string.Empty;
    public Guid VariantRef { get; set; }
    [Range(0.001, 10_000_000)] public decimal Qty { get; set; }
}

public sealed class InternalApplyLandedCostRequest
{
    public Guid MessageId { get; set; }
    public Guid OrganizationId { get; set; }
    [Required] public string WarehouseRef { get; set; } = string.Empty;
    public Guid VariantRef { get; set; }
    [Range(0.0001, 100_000_000_000)] public decimal LandedCostPerUnit { get; set; }
    [Required] public string SourceDocumentNo { get; set; } = string.Empty;
}

[ApiController]
[Route("api/manufacturing")]
[Authorize]
[RequireFeature("MODULE_FNB_BOM")]
public sealed class ManufacturingController : ControllerBase
{
    private readonly ManufacturingAppService _service;
    private readonly PurchaseIntegrationInventoryRepository _purInvRepo;
    private readonly TenantContext _tenant;

    public ManufacturingController(
        ManufacturingAppService service,
        PurchaseIntegrationInventoryRepository purInvRepo,
        TenantContext tenant)
    {
        _service = service;
        _purInvRepo = purInvRepo;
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
        var data = await _service.IssueMaterialsAsync(RequireOrgId(), workOrderId, req.MaterialCost, CurrentActor(), req.Materials);
        return Ok(ApiResponse<object>.Ok(data ?? new { }, "Đã xuất nguyên vật liệu vào dở dang WIP 154."));
    }

    [HttpPost("work-orders/{workOrderId:guid}/complete")]
    [Authorize(Policy = "inventory.stock.manage")]
    public async Task<IActionResult> CompleteWorkOrder(Guid workOrderId, [FromBody] CompleteWorkOrderRequest req)
    {
        var data = await _service.CompleteWorkOrderAsync(RequireOrgId(), workOrderId, req, CurrentActor());
        return Ok(ApiResponse<object>.Ok(data ?? new { }, "Đã nghiệm thu thành phẩm (TK 155), cộng tồn kho và kết chuyển giá thành WIP 154."));
    }

    [HttpPost("internal/purchase-return-issue")]
    [Authorize(Policy = "internal.system")]
    public async Task<IActionResult> IssuePurchaseReturnInternal([FromBody] InternalPurchaseReturnIssueRequest req)
    {
        if (req.MessageId == Guid.Empty)
            throw new ERP.BuildingBlocks.Exceptions.BusinessException("Bắt buộc có MessageId ổn định để xử lý trả hàng nhà cung cấp.");
        await _purInvRepo.IssuePurchaseReturnAsync(req.MessageId, req.OrganizationId, req.ReturnNo, req.WarehouseRef, req.VariantRef, req.Qty);
        return Ok(ApiResponse<object>.Ok(new { req.ReturnNo, req.VariantRef, req.Qty }, "Đã trừ tồn kho trả hàng NCC."));
    }

    [HttpPost("internal/apply-landed-cost")]
    [Authorize(Policy = "internal.system")]
    public async Task<IActionResult> ApplyLandedCostInternal([FromBody] InternalApplyLandedCostRequest req)
    {
        if (req.MessageId == Guid.Empty || string.IsNullOrWhiteSpace(req.SourceDocumentNo))
            throw new ERP.BuildingBlocks.Exceptions.BusinessException("Bắt buộc có MessageId và chứng từ nhập kho để phân bổ chi phí.");
        var data = await _purInvRepo.ApplyLandedCostAsync(req.MessageId, req.OrganizationId, req.WarehouseRef, req.VariantRef, req.LandedCostPerUnit, req.SourceDocumentNo);
        return Ok(ApiResponse<object>.Ok(data ?? new { }, "Đã cộng phân bổ Landed Cost vào lớp giá vốn tồn kho."));
    }
}

[ApiController]
[Route("api/standard-costing")]
[Authorize]
[RequireFeature("MODULE_ACCOUNTING")]
public sealed class StandardCostingController : ControllerBase
{
    private readonly StandardCostRepository _repo;
    private readonly TenantContext _tenant;

    public StandardCostingController(StandardCostRepository repo, TenantContext tenant)
    {
        _repo = repo;
        _tenant = tenant;
    }

    private Guid RequireOrgId() =>
        _tenant.OrganizationId ?? throw new UnauthorizedAccessException("Thiếu OrganizationId.");

    [HttpGet]
    [Authorize(Policy = "inventory.stock.view")]
    public async Task<IActionResult> GetAll()
    {
        var data = await _repo.GetAllAsync(RequireOrgId());
        return Ok(ApiResponse<object>.Ok(data));
    }

    [HttpGet("effective/{productVariantId:guid}")]
    [Authorize(Policy = "inventory.stock.view")]
    public async Task<IActionResult> GetEffective(Guid productVariantId, [FromQuery] DateTime? asOfDate = null)
    {
        var data = await _repo.GetEffectiveAsync(RequireOrgId(), productVariantId, asOfDate);
        return Ok(ApiResponse<object>.Ok(data ?? new { }));
    }

    [HttpPost]
    [Authorize(Policy = "inventory.stock.manage")]
    public async Task<IActionResult> SetEffective([FromBody] SetStandardCostRequest req)
    {
        try
        {
            var data = await _repo.SetEffectiveAsync(
                RequireOrgId(),
                req.ProductVariantId,
                req.StandardUnitCost,
                req.EffectiveFrom ?? DateTime.UtcNow,
                User?.Identity?.Name ?? "cost_accountant");
            return Ok(ApiResponse<object>.Ok(data ?? new { }, "Đã thiết lập giá thành định mức (Standard Cost)."));
        }
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }
}
