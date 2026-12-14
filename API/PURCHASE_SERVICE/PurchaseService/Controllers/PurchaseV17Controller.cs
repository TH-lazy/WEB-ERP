using System.ComponentModel.DataAnnotations;
using System.Data;
using Dapper;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using PurchaseService.Data;

namespace PurchaseService.Controllers
{
    public sealed class CreatePurchaseReturnRequest
    {
        public Guid? PurchaseOrderId { get; set; }
        public Guid SupplierId { get; set; }
        [Range(1, 100_000_000_000)] public decimal TotalReturnAmount { get; set; }
        [Required, StringLength(500, MinimumLength = 2)] public string Reason { get; set; } = string.Empty;
        public string? LinesJson { get; set; }
    }

    public sealed class AllocateLandedCostRequest
    {
        public Guid PurchaseOrderId { get; set; }
        public string CostType { get; set; } = "FREIGHT";
        [Range(1, 100_000_000_000)] public decimal TotalCostAmount { get; set; }
        public string AllocationMethod { get; set; } = "BY_VALUE";
        public string? AllocatedLinesJson { get; set; }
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
    public sealed class PurchaseV17Controller : ControllerBase
    {
        private readonly PurchaseV17Repository _repo;
        private readonly TenantContext _tenant;

        public PurchaseV17Controller(PurchaseV17Repository repo, TenantContext tenant)
        {
            _repo = repo;
            _tenant = tenant;
        }

        [HttpPost("returns")]
        [Authorize(Policy = "purchase.orders.create")]
        public async Task<IActionResult> CreateReturn([FromBody] CreatePurchaseReturnRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            try
            {
                var saved = await _repo.CreatePurchaseReturnAsync(_tenant.OrganizationId.Value, req, User.Identity?.Name ?? "admin");
                return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã lập phiếu trả hàng NCC và tự động khấu trừ công nợ phải trả (AP)."));
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        [HttpPost("landed-costs")]
        [Authorize(Policy = "purchase.orders.create")]
        public async Task<IActionResult> AllocateLandedCost([FromBody] AllocateLandedCostRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            try
            {
                var saved = await _repo.AllocateLandedCostAsync(_tenant.OrganizationId.Value, req, User.Identity?.Name ?? "admin");
                return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã phân bổ chi phí mua hàng (Landed Cost) vào đơn nhập."));
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }
    }
}
