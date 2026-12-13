using System.Data;
using Dapper;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ProductService.Data;
using ProductService.Services;

namespace ProductService.Controllers
{
    public class UpsertRecipeLineRequest
    {
        public int LineOrder { get; set; } = 1;
        public Guid IngredientVariantId { get; set; }
        public decimal QtyPerYield { get; set; }
        public string UnitCode { get; set; } = "GRAM";
        public decimal BaseConversionFactor { get; set; } = 1m;
        public decimal WastagePct { get; set; }
        public bool IsPackaging { get; set; }
        public string ConsumeChannelScope { get; set; } = "ALL";
        public decimal UnitCostEstimate { get; set; }
        public string? Notes { get; set; }
    }

    public class UpsertRecipeRequest
    {
        public Guid? RecipeId { get; set; }
        public Guid ProductVariantId { get; set; }
        public string RecipeCode { get; set; } = string.Empty;
        public string RecipeName { get; set; } = string.Empty;
        public decimal YieldQty { get; set; } = 1m;
        public string YieldUnitCode { get; set; } = "CUP";
        public decimal ExpectedWastePct { get; set; }
        public string? Notes { get; set; }
        public List<UpsertRecipeLineRequest> Lines { get; set; } = new();
    }

    public class ExplodeOrderBomItemRequest
    {
        public Guid ProductVariantId { get; set; }
        public decimal Qty { get; set; } = 1m;
        public string Channel { get; set; } = "DINE_IN";
        public List<BomModifierOptionSpec> SelectedModifiers { get; set; } = new();
    }

    public class UpsertModifierGroupRequest
    {
        public Guid? ModifierGroupId { get; set; }
        public string GroupCode { get; set; } = string.Empty;
        public string GroupName { get; set; } = string.Empty;
        public string SelectionMode { get; set; } = "SINGLE";
        public bool IsRequired { get; set; }
        public int MinSelect { get; set; }
        public int MaxSelect { get; set; } = 1;
        public int DisplayOrder { get; set; } = 10;
    }

    public class UpsertModifierOptionRequest
    {
        public Guid? ModifierOptionId { get; set; }
        public Guid ModifierGroupId { get; set; }
        public string OptionCode { get; set; } = string.Empty;
        public string OptionName { get; set; } = string.Empty;
        public decimal ExtraPrice { get; set; }
        public string IngredientAction { get; set; } = "NONE";
        public Guid? TargetIngredientVariantId { get; set; }
        public Guid? IngredientVariantId { get; set; }
        public decimal? IngredientQty { get; set; }
        public string? IngredientUnitCode { get; set; }
        public int DisplayOrder { get; set; } = 10;
    }

    [ApiController]
    public class RecipesController : ControllerBase
    {
        private readonly CatalogDbContext _db;
        private readonly TenantContext _tenant;

        public RecipesController(CatalogDbContext db, TenantContext tenant)
        {
            _db = db;
            _tenant = tenant;
        }

        [HttpGet("api/recipes")]
        [Authorize(Policy = "product.products.view")]
        public async Task<IActionResult> GetAll([FromQuery] bool onlyActive = true)
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            using var conn = _db.CreateConnection();
            var rows = await conn.QueryAsync<dynamic>(
                "cat.usp_Recipe_GetAll",
                new { OrganizationId = _tenant.OrganizationId.Value, OnlyActive = onlyActive },
                commandType: CommandType.StoredProcedure);
            return Ok(ApiResponse<object>.Ok(rows));
        }

        [HttpGet("api/recipes/by-variant/{variantId:guid}")]
        [Authorize(Policy = "product.products.view")]
        public async Task<IActionResult> GetByVariant(Guid variantId)
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "cat.usp_Recipe_GetDetailByVariant",
                new { OrganizationId = _tenant.OrganizationId.Value, ProductVariantId = variantId },
                commandType: CommandType.StoredProcedure);
            var header = await multi.ReadFirstOrDefaultAsync<dynamic>();
            var lines = (await multi.ReadAsync<dynamic>()).ToList();
            return Ok(ApiResponse<object>.Ok(new { recipe = header, lines }));
        }

        [HttpPost("api/recipes")]
        [Authorize(Policy = "product.products.create")]
        [RequireFeature("MODULE_FNB_BOM")]
        public async Task<IActionResult> Upsert([FromBody] UpsertRecipeRequest req)
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            if (req.Lines.Count == 0)
                throw new BusinessException("Công thức pha chế phải có ít nhất 1 dòng nguyên vật liệu.");

            var tvp = new DataTable();
            tvp.Columns.Add("LineOrder", typeof(int));
            tvp.Columns.Add("IngredientVariantId", typeof(Guid));
            tvp.Columns.Add("QtyPerYield", typeof(decimal));
            tvp.Columns.Add("UnitCode", typeof(string));
            tvp.Columns.Add("BaseConversionFactor", typeof(decimal));
            tvp.Columns.Add("WastagePct", typeof(decimal));
            tvp.Columns.Add("IsPackaging", typeof(bool));
            tvp.Columns.Add("ConsumeChannelScope", typeof(string));
            tvp.Columns.Add("UnitCostEstimate", typeof(decimal));
            tvp.Columns.Add("Notes", typeof(string));

            int idx = 1;
            foreach (var l in req.Lines)
            {
                tvp.Rows.Add(
                    l.LineOrder > 0 ? l.LineOrder : idx++,
                    l.IngredientVariantId,
                    l.QtyPerYield,
                    string.IsNullOrWhiteSpace(l.UnitCode) ? "GRAM" : l.UnitCode.Trim().ToUpperInvariant(),
                    l.BaseConversionFactor <= 0 ? 1m : l.BaseConversionFactor,
                    l.WastagePct,
                    l.IsPackaging,
                    string.IsNullOrWhiteSpace(l.ConsumeChannelScope) ? "ALL" : l.ConsumeChannelScope.Trim().ToUpperInvariant(),
                    l.UnitCostEstimate,
                    (object?)l.Notes ?? DBNull.Value
                );
            }

            try
            {
                using var conn = _db.CreateConnection();
                var p = new DynamicParameters();
                p.Add("@RecipeId", req.RecipeId);
                p.Add("@OrganizationId", _tenant.OrganizationId.Value);
                p.Add("@ProductVariantId", req.ProductVariantId);
                p.Add("@RecipeCode", req.RecipeCode);
                p.Add("@RecipeName", req.RecipeName);
                p.Add("@YieldQty", req.YieldQty);
                p.Add("@YieldUnitCode", req.YieldUnitCode);
                p.Add("@ExpectedWastePct", req.ExpectedWastePct);
                p.Add("@Notes", req.Notes);
                p.Add("@Lines", tvp.AsTableValuedParameter("cat.tt_RecipeLine"));

                var saved = await conn.QueryFirstOrDefaultAsync<dynamic>("cat.usp_Recipe_Upsert", p, commandType: CommandType.StoredProcedure);
                return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã lưu công thức định mức (BOM) thành công."));
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        [HttpPost("api/recipes/explode")]
        [Authorize(Policy = "product.products.view")]
        public async Task<IActionResult> ExplodeForOrder([FromBody] List<ExplodeOrderBomItemRequest> items)
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            var merged = new Dictionary<Guid, BomExplodedIngredient>();

            using var conn = _db.CreateConnection();
            foreach (var item in items)
            {
                using var multi = await conn.QueryMultipleAsync(
                    "cat.usp_Recipe_GetDetailByVariant",
                    new { OrganizationId = _tenant.OrganizationId.Value, ProductVariantId = item.ProductVariantId },
                    commandType: CommandType.StoredProcedure);
                var header = await multi.ReadFirstOrDefaultAsync<dynamic>() as IDictionary<string, object>;
                if (header == null) continue;

                var lineRows = (await multi.ReadAsync<dynamic>()).ToList();
                var specs = lineRows.Select(r =>
                {
                    var d = (IDictionary<string, object>)r;
                    return new BomRecipeLineSpec
                    {
                        IngredientVariantId = (Guid)d["IngredientVariantId"],
                        IngredientSku = d["IngredientSku"]?.ToString() ?? "",
                        IngredientName = d["IngredientName"]?.ToString() ?? "",
                        QtyPerYield = Convert.ToDecimal(d["QtyPerYield"]),
                        UnitCode = d["UnitCode"]?.ToString() ?? "GRAM",
                        BaseConversionFactor = Convert.ToDecimal(d["BaseConversionFactor"]),
                        WastagePct = Convert.ToDecimal(d["WastagePct"]),
                        IsPackaging = Convert.ToBoolean(d["IsPackaging"]),
                        ConsumeChannelScope = d["ConsumeChannelScope"]?.ToString() ?? "ALL",
                        UnitCostEstimate = Convert.ToDecimal(d["UnitCostEstimate"])
                    };
                }).ToList();

                var exploded = BomExploderEngine.ExplodeMenuItem(
                    item.Qty,
                    Convert.ToDecimal(header["YieldQty"]),
                    Convert.ToDecimal(header["ExpectedWastePct"]),
                    item.Channel,
                    specs,
                    item.SelectedModifiers);

                foreach (var ing in exploded)
                {
                    if (merged.TryGetValue(ing.IngredientVariantId, out var ex))
                    {
                        ex.TotalBaseQty = Math.Round(ex.TotalBaseQty + ing.TotalBaseQty, 4);
                        ex.EstimatedCost = Math.Round(ex.EstimatedCost + ing.EstimatedCost, 2);
                    }
                    else
                    {
                        merged[ing.IngredientVariantId] = ing;
                    }
                }
            }

            return Ok(ApiResponse<object>.Ok(merged.Values.OrderBy(x => x.IngredientVariantId).ToList()));
        }

        [HttpGet("api/modifiers/groups")]
        [Authorize(Policy = "product.products.view")]
        public async Task<IActionResult> GetModifierGroups()
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "cat.usp_ModifierGroup_GetAll",
                new { OrganizationId = _tenant.OrganizationId.Value },
                commandType: CommandType.StoredProcedure);
            var groups = (await multi.ReadAsync<dynamic>()).ToList();
            var options = (await multi.ReadAsync<dynamic>()).ToList();
            return Ok(ApiResponse<object>.Ok(new { groups, options }));
        }

        [HttpPost("api/modifiers/groups")]
        [Authorize(Policy = "product.products.create")]
        public async Task<IActionResult> UpsertModifierGroup([FromBody] UpsertModifierGroupRequest req)
        {
            if (!_tenant.OrganizationId.HasValue) return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId."));
            using var conn = _db.CreateConnection();
            var saved = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "cat.usp_ModifierGroup_Upsert",
                new
                {
                    req.ModifierGroupId,
                    OrganizationId = _tenant.OrganizationId.Value,
                    req.GroupCode,
                    req.GroupName,
                    req.SelectionMode,
                    req.IsRequired,
                    req.MinSelect,
                    req.MaxSelect,
                    req.DisplayOrder
                },
                commandType: CommandType.StoredProcedure);
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã lưu nhóm tùy chọn / Topping."));
        }

        [HttpPost("api/modifiers/options")]
        [Authorize(Policy = "product.products.create")]
        public async Task<IActionResult> UpsertModifierOption([FromBody] UpsertModifierOptionRequest req)
        {
            using var conn = _db.CreateConnection();
            var saved = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "cat.usp_ModifierOption_Upsert",
                new
                {
                    req.ModifierOptionId,
                    req.ModifierGroupId,
                    req.OptionCode,
                    req.OptionName,
                    req.ExtraPrice,
                    req.IngredientAction,
                    req.TargetIngredientVariantId,
                    req.IngredientVariantId,
                    req.IngredientQty,
                    req.IngredientUnitCode,
                    req.DisplayOrder
                },
                commandType: CommandType.StoredProcedure);
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã lưu tùy chọn Topping gắn định mức kho."));
        }
    }
}
