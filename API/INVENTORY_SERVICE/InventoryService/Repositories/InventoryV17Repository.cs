using System.Data;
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

        public async Task<dynamic?> ReserveBulkAsync(BulkReserveRequest req)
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
            p.Add("@RefNo", req.RefNo);
            p.Add("@Lines", tvp.AsTableValuedParameter("inv.tt_ReserveLine"));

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
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "inv.usp_Assembly_Create",
                new
                {
                    OrganizationId = organizationId,
                    req.WarehouseRef,
                    req.FinishedVariantRef,
                    req.FinishedSkuCode,
                    req.FinishedProductName,
                    req.QuantityToBuild,
                    req.ComponentsJson,
                    req.TotalComponentCost,
                    req.LaborOverheadCost,
                    req.Notes,
                    Actor = actor
                },
                commandType: CommandType.StoredProcedure);
        }
    }
}
