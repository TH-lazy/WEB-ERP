using System.Data;
using System.Text.Json;
using Dapper;
using ERP.BuildingBlocks.Common;
using InventoryService.Data;
using InventoryService.Models;

namespace InventoryService.Repositories
{
    public sealed class InventoryV17Repository
    {
        private readonly InventoryDbContext _db;

        public InventoryV17Repository(InventoryDbContext db)
        {
            _db = db;
        }

        public async Task<dynamic?> ReserveBulkAsync(Guid organizationId, BulkReserveRequest req)
        {
            var tvp = new DataTable();
            tvp.Columns.Add("MessageId", typeof(Guid));
            tvp.Columns.Add("WarehouseRef", typeof(string));
            tvp.Columns.Add("RefLine", typeof(int));
            tvp.Columns.Add("VariantRef", typeof(Guid));
            tvp.Columns.Add("SkuCode", typeof(string));
            tvp.Columns.Add("Qty", typeof(decimal));

            foreach (var l in req.Lines)
            {
                tvp.Rows.Add(l.MessageId == Guid.Empty ? Guid.NewGuid() : l.MessageId,
                    l.WarehouseRef, l.RefLine, l.VariantRef, (object?)l.SkuCode ?? DBNull.Value, l.Qty);
            }

            var p = new DynamicParameters();
            p.Add("@OrganizationId", organizationId, DbType.Guid);
            p.Add("@RefNo", req.RefNo);
            p.Add("@Lines", tvp.AsTableValuedParameter("inv.tt_ReserveLine"));
            p.Add("@SagaId", req.SagaId, DbType.Guid);

            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "inv.usp_Reserve_Bulk", p, commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> QuickStockInAsync(Guid organizationId, QuickStockInRequest req, string actor)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "inv.usp_QuickStockIn",
                new
                {
                    OrganizationId = organizationId,
                    IdempotencyKey = req.IdempotencyKey ?? Guid.NewGuid(),
                    req.WarehouseRef,
                    req.VariantRef,
                    req.ProductRef,
                    req.SkuCode,
                    req.ProductName,
                    req.Qty,
                    req.UnitCost,
                    req.Note,
                    Actor = actor
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<PagedResult<dynamic>> GetRmaPagedAsync(Guid organizationId, string? status, int page, int pageSize)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "inv.usp_Rma_GetPaged",
                new { OrganizationId = organizationId, Status = status, Page = page, PageSize = pageSize },
                commandType: CommandType.StoredProcedure);
            var items = (await multi.ReadAsync<dynamic>()).ToList();
            var total = await multi.ReadFirstOrDefaultAsync<int>();
            return new PagedResult<dynamic> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
        }

        public async Task<dynamic?> UpsertRmaAsync(Guid organizationId, UpsertRmaTicketRequest req, string actor)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "inv.usp_Rma_Upsert",
                new
                {
                    OrganizationId = organizationId,
                    req.RmaId,
                    req.OrderNo,
                    req.SerialNo,
                    req.SkuCode,
                    req.ProductName,
                    req.CustomerName,
                    req.CustomerPhone,
                    req.IssueSummary,
                    req.ResolutionType,
                    req.ReplacementSerialNo,
                    req.Status,
                    req.EstimatedCost,
                    Actor = actor
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<PagedResult<dynamic>> GetAssembliesPagedAsync(Guid organizationId, int page, int pageSize)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "inv.usp_Assembly_GetPaged",
                new { OrganizationId = organizationId, Page = page, PageSize = pageSize },
                commandType: CommandType.StoredProcedure);
            var items = (await multi.ReadAsync<dynamic>()).ToList();
            var total = await multi.ReadFirstOrDefaultAsync<int>();
            return new PagedResult<dynamic> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
        }

        public async Task<dynamic?> CreateAssemblyAsync(Guid organizationId, CreateAssemblyOrderRequest req, string actor)
        {
            // DEF-V17-009: Chuyển danh sách linh kiện sang TVP inv.tt_AssemblyComponent để trừ kho thật có UPDLOCK, HOLDLOCK
            var components = ResolveAssemblyComponents(req);
            var tvp = new DataTable();
            tvp.Columns.Add("VariantRef", typeof(Guid));
            tvp.Columns.Add("SkuCode", typeof(string));
            tvp.Columns.Add("Qty", typeof(decimal));

            foreach (var c in components)
            {
                var totalCompQty = Math.Round(c.Qty * req.QuantityToBuild, 3, MidpointRounding.AwayFromZero);
                if (totalCompQty <= 0m) continue;
                tvp.Rows.Add(
                    c.VariantRef.HasValue && c.VariantRef.Value != Guid.Empty ? c.VariantRef.Value : DBNull.Value,
                    string.IsNullOrWhiteSpace(c.SkuCode) ? DBNull.Value : c.SkuCode.Trim(),
                    totalCompQty);
            }

            var normalizedJson = string.IsNullOrWhiteSpace(req.ComponentsJson) || req.ComponentsJson == "[]"
                ? JsonSerializer.Serialize(components)
                : req.ComponentsJson;

            var p = new DynamicParameters();
            p.Add("@OrganizationId", organizationId, DbType.Guid);
            p.Add("@WarehouseRef", req.WarehouseRef);
            p.Add("@FinishedVariantRef", req.FinishedVariantRef, DbType.Guid);
            p.Add("@FinishedSkuCode", req.FinishedSkuCode);
            p.Add("@FinishedProductName", req.FinishedProductName);
            p.Add("@QuantityToBuild", req.QuantityToBuild, DbType.Decimal);
            p.Add("@ComponentsJson", normalizedJson);
            p.Add("@Components", tvp.AsTableValuedParameter("inv.tt_AssemblyComponent"));
            p.Add("@TotalComponentCost", req.TotalComponentCost, DbType.Decimal);
            p.Add("@LaborOverheadCost", req.LaborOverheadCost, DbType.Decimal);
            p.Add("@Notes", req.Notes);
            p.Add("@Actor", actor);

            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "inv.usp_Assembly_Create", p, commandType: CommandType.StoredProcedure);
        }

        private static List<AssemblyComponentLineDto> ResolveAssemblyComponents(CreateAssemblyOrderRequest req)
        {
            if (req.Components is { Count: > 0 })
                return req.Components;

            var list = new List<AssemblyComponentLineDto>();
            if (string.IsNullOrWhiteSpace(req.ComponentsJson)) return list;
            try
            {
                using var doc = JsonDocument.Parse(req.ComponentsJson);
                if (doc.RootElement.ValueKind != JsonValueKind.Array) return list;
                foreach (var el in doc.RootElement.EnumerateArray())
                {
                    if (el.ValueKind != JsonValueKind.Object) continue;
                    Guid? varRef = null;
                    if ((el.TryGetProperty("variantRef", out var vr) || el.TryGetProperty("VariantRef", out vr))
                        && vr.ValueKind == JsonValueKind.String && Guid.TryParse(vr.GetString(), out var g))
                        varRef = g;
                    string? sku = null;
                    if (el.TryGetProperty("skuCode", out var sk) || el.TryGetProperty("SkuCode", out sk) || el.TryGetProperty("sku", out sk))
                        sku = sk.GetString();
                    decimal qty = 1m;
                    if ((el.TryGetProperty("qty", out var q) || el.TryGetProperty("Qty", out q)) && q.TryGetDecimal(out var qv))
                        qty = qv;
                    if (qty > 0m && (varRef.HasValue || !string.IsNullOrWhiteSpace(sku)))
                        list.Add(new AssemblyComponentLineDto { VariantRef = varRef, SkuCode = sku, Qty = qty });
                }
            }
            catch { /* invalid JSON handled by SQL validation */ }
            return list;
        }
    }
}
