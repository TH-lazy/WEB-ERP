using System.Data;
using Dapper;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Security;
using ERP.BuildingBlocks.Tenancy;
using InventoryService.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace InventoryService.Controllers
{
    public class UomReceiptLineRequest
    {
        public Guid VariantRef { get; set; }
        public Guid ProductRef { get; set; }
        public string PurchaseUnitCode { get; set; } = "KG";
        public decimal LineQty { get; set; }
        public decimal ConversionFactor { get; set; } = 1000m;
        public decimal UnitCost { get; set; }
        public decimal? LandedCostPerUnit { get; set; }
        public string? LotNumber { get; set; }
        public DateTime? ExpiryDate { get; set; }
    }

    public class UomReceiptRequest
    {
        public string WarehouseCode { get; set; } = "HCM-MAIN";
        public string RefPoNo { get; set; } = string.Empty;
        public Guid IdempotencyKey { get; set; } = Guid.NewGuid();
        public string? Notes { get; set; }
        public List<UomReceiptLineRequest> Lines { get; set; } = new();
    }

    public class BackflushLineRequest
    {
        public Guid IngredientVariantRef { get; set; }
        public string? IngredientSku { get; set; }
        public string? IngredientName { get; set; }
        public string BaseUnitCode { get; set; } = "GRAM";
        public decimal TotalBaseQty { get; set; }
        public bool AllowNegative { get; set; }
    }

    public class BackflushRequest
    {
        public string WarehouseCode { get; set; } = "HCM-MAIN";
        public string RefOrderNo { get; set; } = string.Empty;
        public Guid IdempotencyKey { get; set; } = Guid.NewGuid();
        public List<BackflushLineRequest> Lines { get; set; } = new();
    }

    public class WasteLineRequest
    {
        public Guid VariantRef { get; set; }
        public string? SkuCode { get; set; }
        public string? ProductName { get; set; }
        public string UnitCode { get; set; } = "GRAM";
        public decimal WasteQty { get; set; }
        public string? LotNumber { get; set; }
        public string? LineNotes { get; set; }
    }

    public class CreateWasteDocumentRequest
    {
        public string WarehouseCode { get; set; } = "HCM-MAIN";
        public string ReasonCode { get; set; } = "WASTE_SPILLAGE";
        public Guid IdempotencyKey { get; set; } = Guid.NewGuid();
        public string? EvidencePhotoUrl { get; set; }
        public string? Notes { get; set; }
        public List<WasteLineRequest> Lines { get; set; } = new();
    }

    public class CreateStocktakeSessionRequest
    {
        public string WarehouseCode { get; set; } = "HCM-MAIN";
        public string? Counter1 { get; set; }
        public string? Counter2 { get; set; }
        public string? Notes { get; set; }
    }

    public class StocktakeCountItemRequest
    {
        public Guid StocktakeLineId { get; set; }
        public decimal CountedQty { get; set; }
        public string? VarianceReasonCode { get; set; }
        public string? Notes { get; set; }
    }

    public class PostStocktakeRequest
    {
        public bool ApproveAndPost { get; set; } = true;
        public List<StocktakeCountItemRequest> Lines { get; set; } = new();
    }

    [ApiController]
    public class FnbInventoryController : ControllerBase
    {
        private readonly InventoryDbContext _db;
        private readonly TenantContext _tenant;
        private readonly IConfiguration _config;

        public FnbInventoryController(InventoryDbContext db, TenantContext tenant, IConfiguration config)
        {
            _db = db;
            _tenant = tenant;
            _config = config;
        }

        [HttpPost("api/fnb-inventory/receipt-uom")]
        [Authorize(Policy = "inventory.receipts.create")]
        public async Task<IActionResult> CreateUomReceipt([FromBody] UomReceiptRequest req)
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            if (req.Lines.Count == 0) throw new BusinessException("Phiếu nhập kho quy đổi ĐVT phải có ít nhất 1 dòng.");

            var tvp = new DataTable();
            tvp.Columns.Add("VariantRef", typeof(Guid));
            tvp.Columns.Add("ProductRef", typeof(Guid));
            tvp.Columns.Add("PurchaseUnitCode", typeof(string));
            tvp.Columns.Add("LineQty", typeof(decimal));
            tvp.Columns.Add("ConversionFactor", typeof(decimal));
            tvp.Columns.Add("UnitCost", typeof(decimal));
            tvp.Columns.Add("LandedCostPerUnit", typeof(decimal));
            tvp.Columns.Add("LotNumber", typeof(string));
            tvp.Columns.Add("ExpiryDate", typeof(DateTime));

            foreach (var l in req.Lines)
            {
                tvp.Rows.Add(
                    l.VariantRef, l.ProductRef, l.PurchaseUnitCode, l.LineQty,
                    l.ConversionFactor <= 0 ? 1m : l.ConversionFactor,
                    l.UnitCost,
                    (object?)l.LandedCostPerUnit ?? DBNull.Value,
                    (object?)l.LotNumber ?? DBNull.Value,
                    (object?)l.ExpiryDate ?? DBNull.Value);
            }

            try
            {
                using var conn = _db.CreateConnection();
                var p = new DynamicParameters();
                p.Add("@OrganizationId", _tenant.OrganizationId.Value);
                p.Add("@WarehouseCode", req.WarehouseCode);
                p.Add("@RefPoNo", string.IsNullOrWhiteSpace(req.RefPoNo) ? "MANUAL-UOM" : req.RefPoNo);
                p.Add("@IdempotencyKey", req.IdempotencyKey == Guid.Empty ? Guid.NewGuid() : req.IdempotencyKey);
                p.Add("@Notes", req.Notes);
                p.Add("@CreatedBy", User.Identity?.Name ?? "warehouse_staff");
                p.Add("@Lines", tvp.AsTableValuedParameter("inv.tt_ReceiptLineV3"));

                var res = await conn.QueryFirstOrDefaultAsync<dynamic>("inv.usp_ReceiptPO_CreateV3", p, commandType: CommandType.StoredProcedure);
                return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã nhập kho và quy đổi về ĐVT cơ sở thành công."));
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        [HttpPost("api/fnb-inventory/backflush")]
        [AllowAnonymous]
        public async Task<IActionResult> ExecuteBackflush([FromBody] BackflushRequest req)
        {
            var isInternal = InternalServiceKeyGuard.IsValid(Request, _config);
            if (!isInternal && User.Identity?.IsAuthenticated != true)
                return Unauthorized(ApiResponse<object>.Fail("Yêu cầu xác thực để chạy Backflush.", ErrorCodes.Unauthorized));

            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            if (req.Lines.Count == 0) throw new BusinessException("Danh sách nguyên liệu Backflush không được trống.");

            var tvp = new DataTable();
            tvp.Columns.Add("IngredientVariantRef", typeof(Guid));
            tvp.Columns.Add("IngredientSku", typeof(string));
            tvp.Columns.Add("IngredientName", typeof(string));
            tvp.Columns.Add("BaseUnitCode", typeof(string));
            tvp.Columns.Add("TotalBaseQty", typeof(decimal));
            tvp.Columns.Add("AllowNegative", typeof(bool));

            foreach (var l in req.Lines)
                tvp.Rows.Add(l.IngredientVariantRef, (object?)l.IngredientSku ?? DBNull.Value, (object?)l.IngredientName ?? DBNull.Value, l.BaseUnitCode, l.TotalBaseQty, l.AllowNegative);

            try
            {
                using var conn = isInternal ? _db.CreateSystemConnection() : _db.CreateConnection();
                var p = new DynamicParameters();
                p.Add("@OrganizationId", _tenant.OrganizationId.Value);
                p.Add("@WarehouseCode", req.WarehouseCode);
                p.Add("@RefOrderNo", req.RefOrderNo);
                p.Add("@IdempotencyKey", req.IdempotencyKey == Guid.Empty ? Guid.NewGuid() : req.IdempotencyKey);
                p.Add("@Actor", User.Identity?.Name ?? "pos_backflush");
                p.Add("@Lines", tvp.AsTableValuedParameter("inv.tt_BackflushLine"));

                var res = await conn.QueryFirstOrDefaultAsync<dynamic>("inv.usp_Backflush_IssueByBom", p, commandType: CommandType.StoredProcedure);
                return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã trừ kho nguyên vật liệu theo định mức BOM thành công."));
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        [HttpGet("api/waste-documents")]
        [Authorize(Policy = "inventory.stock.view")]
        public async Task<IActionResult> GetWasteDocuments([FromQuery] string? reasonCode = null, [FromQuery] int top = 50)
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            using var conn = _db.CreateConnection();
            var rows = await conn.QueryAsync<dynamic>(
                "inv.usp_WasteDocument_GetPaged",
                new { OrganizationId = _tenant.OrganizationId.Value, ReasonCode = reasonCode, Top = top },
                commandType: CommandType.StoredProcedure);
            return Ok(ApiResponse<object>.Ok(rows));
        }

        [HttpPost("api/waste-documents")]
        [Authorize(Policy = "inventory.adjustments.manage")]
        public async Task<IActionResult> CreateWasteDocument([FromBody] CreateWasteDocumentRequest req)
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            if (req.Lines.Count == 0) throw new BusinessException("Phiếu hủy/hao hụt phải có ít nhất 1 dòng nguyên liệu.");

            var tvp = new DataTable();
            tvp.Columns.Add("LineNumber", typeof(int));
            tvp.Columns.Add("VariantRef", typeof(Guid));
            tvp.Columns.Add("SkuCode", typeof(string));
            tvp.Columns.Add("ProductName", typeof(string));
            tvp.Columns.Add("UnitCode", typeof(string));
            tvp.Columns.Add("WasteQty", typeof(decimal));
            tvp.Columns.Add("LotNumber", typeof(string));
            tvp.Columns.Add("LineNotes", typeof(string));

            int idx = 1;
            foreach (var l in req.Lines)
                tvp.Rows.Add(idx++, l.VariantRef, (object?)l.SkuCode ?? DBNull.Value, (object?)l.ProductName ?? DBNull.Value, l.UnitCode, l.WasteQty, (object?)l.LotNumber ?? DBNull.Value, (object?)l.LineNotes ?? DBNull.Value);

            try
            {
                using var conn = _db.CreateConnection();
                var p = new DynamicParameters();
                p.Add("@OrganizationId", _tenant.OrganizationId.Value);
                p.Add("@WarehouseCode", req.WarehouseCode);
                p.Add("@ReasonCode", req.ReasonCode);
                p.Add("@IdempotencyKey", req.IdempotencyKey == Guid.Empty ? Guid.NewGuid() : req.IdempotencyKey);
                p.Add("@EvidencePhotoUrl", req.EvidencePhotoUrl);
                p.Add("@Notes", req.Notes);
                p.Add("@Actor", User.Identity?.Name ?? "staff");
                p.Add("@Lines", tvp.AsTableValuedParameter("inv.tt_WasteLine"));

                var saved = await conn.QueryFirstOrDefaultAsync<dynamic>("inv.usp_WasteDocument_CreateAndPost", p, commandType: CommandType.StoredProcedure);
                return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã ghi nhận phiếu Hủy hàng / Hao hụt thành công."));
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        [HttpGet("api/stocktakes")]
        [Authorize(Policy = "inventory.stock.view")]
        public async Task<IActionResult> GetStocktakeList([FromQuery] int top = 30)
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            using var conn = _db.CreateConnection();
            var rows = await conn.QueryAsync<dynamic>(
                "inv.usp_Stocktake_GetList",
                new { OrganizationId = _tenant.OrganizationId.Value, Top = top },
                commandType: CommandType.StoredProcedure);
            return Ok(ApiResponse<object>.Ok(rows));
        }

        [HttpPost("api/stocktakes/session")]
        [Authorize(Policy = "inventory.adjustments.manage")]
        public async Task<IActionResult> CreateStocktakeSession([FromBody] CreateStocktakeSessionRequest req)
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            try
            {
                using var conn = _db.CreateConnection();
                using var multi = await conn.QueryMultipleAsync(
                    "inv.usp_Stocktake_CreateSession",
                    new
                    {
                        OrganizationId = _tenant.OrganizationId.Value,
                        req.WarehouseCode,
                        req.Counter1,
                        req.Counter2,
                        req.Notes,
                        CreatedBy = User.Identity?.Name ?? "warehouse_staff"
                    },
                    commandType: CommandType.StoredProcedure);
                var header = await multi.ReadFirstOrDefaultAsync<dynamic>();
                var lines = (await multi.ReadAsync<dynamic>()).ToList();
                return Ok(ApiResponse<object>.Ok(new { header, lines }, "Đã khởi tạo phiên kiểm kê đa dòng."));
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        [HttpPost("api/stocktakes/{stocktakeHeaderId:guid}/post")]
        [Authorize(Policy = "inventory.adjustments.manage")]
        public async Task<IActionResult> PostStocktake(Guid stocktakeHeaderId, [FromBody] PostStocktakeRequest req)
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            var tvp = new DataTable();
            tvp.Columns.Add("StocktakeLineId", typeof(Guid));
            tvp.Columns.Add("CountedQty", typeof(decimal));
            tvp.Columns.Add("VarianceReasonCode", typeof(string));
            tvp.Columns.Add("Notes", typeof(string));

            foreach (var l in req.Lines)
                tvp.Rows.Add(l.StocktakeLineId, l.CountedQty, (object?)l.VarianceReasonCode ?? DBNull.Value, (object?)l.Notes ?? DBNull.Value);

            try
            {
                using var conn = _db.CreateConnection();
                var p = new DynamicParameters();
                p.Add("@StocktakeHeaderId", stocktakeHeaderId);
                p.Add("@OrganizationId", _tenant.OrganizationId.Value);
                p.Add("@ApproveAndPost", req.ApproveAndPost);
                p.Add("@Actor", User.Identity?.Name ?? "manager");
                p.Add("@Lines", tvp.AsTableValuedParameter("inv.tt_StocktakeCountLine"));

                var header = await conn.QueryFirstOrDefaultAsync<dynamic>("inv.usp_Stocktake_PostCounts", p, commandType: CommandType.StoredProcedure);
                return Ok(ApiResponse<object>.Ok(header ?? new { }, "Đã chốt sổ kiểm kê và đối soát chênh lệch tồn kho."));
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        [HttpGet("api/fnb-inventory/reports/ingredient-variance")]
        [Authorize(Policy = "inventory.stock.view")]
        public async Task<IActionResult> GetIngredientVarianceReport(
            [FromQuery] string? warehouseCode = null,
            [FromQuery] DateTime? fromDateUtc = null,
            [FromQuery] DateTime? toDateUtc = null)
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            using var conn = _db.CreateConnection();
            var rows = await conn.QueryAsync<dynamic>(
                "inv.usp_Report_IngredientVariance",
                new
                {
                    OrganizationId = _tenant.OrganizationId.Value,
                    WarehouseCode = warehouseCode,
                    FromDateUtc = fromDateUtc,
                    ToDateUtc = toDateUtc
                },
                commandType: CommandType.StoredProcedure);
            return Ok(ApiResponse<object>.Ok(rows));
        }
    }
}
