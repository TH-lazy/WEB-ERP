using System.ComponentModel.DataAnnotations;
using System.Data;
using Dapper;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PurchaseService.Data;
using PurchaseService.Services;

namespace PurchaseService.Controllers
{
    public sealed class CreatePurchaseReturnRequest
    {
        public Guid? PurchaseOrderId { get; set; }
        public Guid SupplierId { get; set; }
        [Range(1, 100_000_000_000)] public decimal TotalReturnAmount { get; set; }
        [Required, StringLength(500, MinimumLength = 2)] public string Reason { get; set; } = string.Empty;
        public decimal VatAmount { get; set; }
        public string? LinesJson { get; set; }
    }

    public sealed class AllocateLandedCostRequest
    {
        public Guid PurchaseOrderId { get; set; }
        public string CostType { get; set; } = "FREIGHT";
        [Range(1, 100_000_000_000)] public decimal TotalCostAmount { get; set; }
        public string AllocationMethod { get; set; } = "BY_VALUE";
        public string? AllocatedLinesJson { get; set; }
        public List<LandedCostInputLine>? Lines { get; set; }
        public string? Notes { get; set; }
    }

    public sealed class PurchaseV17Repository
    {
        private readonly PurchaseDbContext _db;
        public PurchaseV17Repository(PurchaseDbContext db) => _db = db;

        public async Task<dynamic?> CreatePurchaseReturnAsync(Guid organizationId, CreatePurchaseReturnRequest req, string actor)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "pur.usp_PurchaseReturn_Create",
                new { OrganizationId = organizationId, req.PurchaseOrderId, req.SupplierId, req.TotalReturnAmount, req.Reason, req.LinesJson, Actor = actor },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> AllocateLandedCostAsync(Guid organizationId, AllocateLandedCostRequest req, string actor)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "pur.usp_LandedCost_Allocate",
                new { OrganizationId = organizationId, req.PurchaseOrderId, req.CostType, req.TotalCostAmount, req.AllocationMethod, req.AllocatedLinesJson, req.Notes, Actor = actor },
                commandType: CommandType.StoredProcedure);
        }
    }

    [ApiController]
    [Route("api/purchaseorders")]
    [RequireFeature("MODULE_INBOUND_LITE")]
    public sealed class PurchaseV17Controller : ControllerBase
    {
        private readonly PurchaseV17AppService _service;
        private readonly TenantContext _tenant;

        public PurchaseV17Controller(PurchaseV17AppService service, TenantContext tenant)
        {
            _service = service;
            _tenant = tenant;
        }

        [HttpPost("returns")]
        [Authorize(Policy = "purchase.orders.create")]
        public async Task<IActionResult> CreateReturn([FromBody] CreatePurchaseReturnRequest req, CancellationToken ct)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var saved = await _service.CreatePurchaseReturnAsync(_tenant.OrganizationId.Value, req, User.Identity?.Name ?? "admin", ct);
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã lập phiếu trả hàng NCC, tự động khấu trừ công nợ phải trả (AP) theo FIFO và đồng bộ GL."));
        }

        [HttpPost("landed-costs")]
        [Authorize(Policy = "purchase.orders.create")]
        public async Task<IActionResult> AllocateLandedCost([FromBody] AllocateLandedCostRequest req, CancellationToken ct)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var saved = await _service.AllocateLandedCostAsync(_tenant.OrganizationId.Value, req, User.Identity?.Name ?? "admin", ct);
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã phân bổ chi phí mua hàng (Landed Cost) server-side vào đơn nhập và đồng bộ GL."));
        }
    }
}
