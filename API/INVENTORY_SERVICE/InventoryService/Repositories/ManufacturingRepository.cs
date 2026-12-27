using System.Data;
using Dapper;
using InventoryService.Data;
using InventoryService.Services;

namespace InventoryService.Repositories;

public sealed class ManufacturingRepository
{
    private readonly InventoryDbContext _db;
    public ManufacturingRepository(InventoryDbContext db) => _db = db;

    public async Task<List<dynamic>> GetWorkOrdersAsync(Guid orgId)
    {
        using var conn = _db.CreateConnection();
        var rows = await conn.QueryAsync<dynamic>(
            "mfg.usp_WorkOrder_GetAll",
            new { OrganizationId = orgId },
            commandType: CommandType.StoredProcedure);
        return rows.ToList();
    }

    public async Task<List<dynamic>> CalculateMrpNetAsync(Guid orgId, string demandLinesJson)
    {
        using var conn = _db.CreateConnection();
        var rows = await conn.QueryAsync<dynamic>(
            "mfg.usp_Mrp_CalculateNetRequirements",
            new { OrganizationId = orgId, DemandLinesJson = demandLinesJson },
            commandType: CommandType.StoredProcedure);
        return rows.ToList();
    }

    public async Task<dynamic?> ReleaseWorkOrderAsync(Guid orgId, ReleaseWorkOrderRequest req, string actor)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "mfg.usp_WorkOrder_Release",
            new { OrganizationId = orgId, req.WorkOrderNo, req.WarehouseId, req.FinishedVariantId, req.PlannedQty, Actor = actor },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<dynamic?> IssueMaterialsAsync(Guid orgId, Guid workOrderId, decimal materialCost, string actor, string? materialsJson = null)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "mfg.usp_WorkOrder_IssueMaterials",
            new { OrganizationId = orgId, WorkOrderId = workOrderId, MaterialCost = materialCost, Actor = actor, MaterialsJson = materialsJson },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<dynamic?> CompleteWorkOrderAsync(Guid orgId, Guid workOrderId, CompleteWorkOrderRequest req, string actor)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "mfg.usp_WorkOrder_CompleteAndPostWip",
            new
            {
                OrganizationId = orgId,
                WorkOrderId = workOrderId,
                req.GoodCompletedQty,
                req.ScrapQty,
                req.OverheadLaborCost154,
                req.ScrapReason,
                Actor = actor
            },
            commandType: CommandType.StoredProcedure);
    }
}

public sealed class StandardCostRepository
{
    private readonly InventoryDbContext _db;
    public StandardCostRepository(InventoryDbContext db) => _db = db;

    public async Task<List<dynamic>> GetAllAsync(Guid orgId)
    {
        using var conn = _db.CreateConnection();
        var rows = await conn.QueryAsync<dynamic>(
            "inv.usp_StandardCost_GetAll",
            new { OrganizationId = orgId },
            commandType: CommandType.StoredProcedure);
        return rows.ToList();
    }

    public async Task<dynamic?> GetEffectiveAsync(Guid orgId, Guid productVariantId, DateTime? asOfDate)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "inv.usp_StandardCost_GetEffective",
            new { OrganizationId = orgId, ProductVariantId = productVariantId, AsOfDate = asOfDate?.Date },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<dynamic?> SetEffectiveAsync(Guid orgId, Guid productVariantId, decimal standardUnitCost, DateTime effectiveFrom, string actor)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "inv.usp_StandardCost_SetEffective",
            new
            {
                OrganizationId = orgId,
                ProductVariantId = productVariantId,
                StandardUnitCost = standardUnitCost,
                EffectiveFrom = effectiveFrom.Date,
                Actor = actor
            },
            commandType: CommandType.StoredProcedure);
    }
}

public sealed class PurchaseIntegrationInventoryRepository
{
    private readonly InventoryDbContext _db;
    public PurchaseIntegrationInventoryRepository(InventoryDbContext db) => _db = db;

    public async Task IssuePurchaseReturnAsync(Guid messageId, Guid orgId, string returnNo, string warehouseRef, Guid variantRef, decimal qty)
    {
        using var conn = _db.CreateSystemConnection();
        await conn.ExecuteAsync(
            "inv.usp_PurchaseReturn_Issue",
            new
            {
                MessageId = messageId,
                OrganizationId = orgId,
                ReturnNo = returnNo,
                WarehouseRef = warehouseRef,
                VariantRef = variantRef,
                Qty = qty
            },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<dynamic?> ApplyLandedCostAsync(Guid messageId, Guid orgId, string warehouseRef, Guid variantRef, decimal landedCostPerUnit, string sourceDocumentNo)
    {
        using var conn = _db.CreateSystemConnection();
        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "inv.usp_CostLayer_ApplyLandedCost",
            new
            {
                MessageId = messageId,
                OrganizationId = orgId,
                WarehouseRef = warehouseRef,
                VariantRef = variantRef,
                LandedCostPerUnit = landedCostPerUnit,
                SourceDocumentNo = sourceDocumentNo
            },
            commandType: CommandType.StoredProcedure);
    }
}
