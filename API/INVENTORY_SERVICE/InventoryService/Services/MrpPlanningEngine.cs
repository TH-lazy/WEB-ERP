using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using ERP.BuildingBlocks.Exceptions;
using InventoryService.Repositories;
using Microsoft.Data.SqlClient;

namespace InventoryService.Services;

public sealed record MrpBomComponent(
    Guid ParentVariantId,
    Guid ComponentVariantId,
    decimal QtyPerParent,
    decimal ScrapRatePct = 0m);

public sealed record MrpStockPosition(
    decimal OnHand,
    decimal ScheduledReceipts,
    decimal SafetyStock);

public sealed record MrpNetRequirementLine(
    Guid ComponentVariantId,
    decimal GrossRequiredQty,
    decimal OnHandQty,
    decimal ScheduledReceiptsQty,
    decimal SafetyStockQty,
    decimal NetPurchaseSuggestionQty);

public sealed record WipCostRollupResult(
    decimal TotalWip154Cost,
    decimal FinishedGoods155UnitCost,
    decimal ScrapRatePercent);

public static class MrpPlanningEngine
{
    public static IReadOnlyList<MrpNetRequirementLine> CalculateNetRequirements(
        Guid rootFinishedVariantId,
        decimal demandQty,
        IReadOnlyList<MrpBomComponent> bomComponents,
        IReadOnlyDictionary<Guid, MrpStockPosition> stockPositions)
    {
        if (demandQty <= 0m)
            throw new BusinessException("Số lượng nhu cầu sản xuất phải lớn hơn 0.");

        var byParent = (bomComponents ?? Array.Empty<MrpBomComponent>())
            .GroupBy(c => c.ParentVariantId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var leafGross = new Dictionary<Guid, decimal>();
        var visited = new HashSet<Guid>();

        void Explode(Guid parentId, decimal parentQty, int depth)
        {
            if (depth > 12) throw new BusinessException("Phát hiện vòng lặp BOM quá độ sâu 12 cấp.");
            if (!byParent.TryGetValue(parentId, out var children)) return;

            foreach (var child in children)
            {
                var scrapMultiplier = 1m + (Math.Max(0m, child.ScrapRatePct) / 100m);
                var reqQty = Math.Round(parentQty * child.QtyPerParent * scrapMultiplier, 4, MidpointRounding.AwayFromZero);

                if (byParent.ContainsKey(child.ComponentVariantId))
                {
                    if (!visited.Add(child.ComponentVariantId))
                        throw new BusinessException("Phát hiện vòng lặp đệ quy trong cấu trúc BOM.");
                    Explode(child.ComponentVariantId, reqQty, depth + 1);
                    visited.Remove(child.ComponentVariantId);
                }
                else
                {
                    leafGross[child.ComponentVariantId] = leafGross.GetValueOrDefault(child.ComponentVariantId) + reqQty;
                }
            }
        }

        Explode(rootFinishedVariantId, demandQty, 0);

        var result = new List<MrpNetRequirementLine>();
        foreach (var (compId, gross) in leafGross)
        {
            var pos = stockPositions != null && stockPositions.TryGetValue(compId, out var sp)
                ? sp
                : new MrpStockPosition(0m, 0m, 0m);
            var net = Math.Max(0m, gross - pos.OnHand - pos.ScheduledReceipts + pos.SafetyStock);
            result.Add(new MrpNetRequirementLine(compId, gross, pos.OnHand, pos.ScheduledReceipts, pos.SafetyStock, net));
        }
        return result;
    }

    public static WipCostRollupResult RollupWipCost(
        decimal materialCostIssued,
        decimal overheadAndLaborCost,
        decimal goodCompletedQty,
        decimal scrapQty)
    {
        if (materialCostIssued < 0m || overheadAndLaborCost < 0m || goodCompletedQty <= 0m || scrapQty < 0m)
            throw new BusinessException("Thông số tính giá thành WIP 154 không hợp lệ.");

        var totalWip = materialCostIssued + overheadAndLaborCost;
        var unitCost = Math.Round(totalWip / goodCompletedQty, 2, MidpointRounding.AwayFromZero);
        var totalOutput = goodCompletedQty + scrapQty;
        var scrapPct = totalOutput > 0m ? Math.Round((scrapQty / totalOutput) * 100m, 2, MidpointRounding.AwayFromZero) : 0m;
        return new WipCostRollupResult(totalWip, unitCost, scrapPct);
    }
}

public sealed class ReleaseWorkOrderRequest
{
    [Required, StringLength(50, MinimumLength = 2)] public string WorkOrderNo { get; set; } = string.Empty;
    [Required] public Guid WarehouseId { get; set; }
    [Required] public Guid FinishedVariantId { get; set; }
    [Range(0.0001, 10_000_000)] public decimal PlannedQty { get; set; }
}

public sealed class WorkOrderMaterialLineDto
{
    public Guid VariantRef { get; set; }
    [Range(0.001, 10_000_000)] public decimal Qty { get; set; }
}

public sealed class IssueWorkOrderMaterialsRequest
{
    [Range(1, 100_000_000_000)] public decimal MaterialCost { get; set; }
    public List<WorkOrderMaterialLineDto>? Materials { get; set; }
}

public sealed class CompleteWorkOrderRequest
{
    [Range(0.0001, 10_000_000)] public decimal GoodCompletedQty { get; set; }
    [Range(0, 10_000_000)] public decimal ScrapQty { get; set; }
    [Range(0, 100_000_000_000)] public decimal OverheadLaborCost154 { get; set; }
    public string? ScrapReason { get; set; }
}

public sealed class MrpDemandLineDto
{
    public Guid ComponentVariantId { get; set; }
    public decimal GrossRequiredQty { get; set; }
    public decimal SafetyStockQty { get; set; }
}

public sealed class ManufacturingAppService
{
    private readonly ManufacturingRepository _repo;
    public ManufacturingAppService(ManufacturingRepository repo) => _repo = repo;

    public Task<List<dynamic>> GetWorkOrdersAsync(Guid orgId) => _repo.GetWorkOrdersAsync(orgId);

    public Task<List<dynamic>> CalculateMrpNetAsync(Guid orgId, List<MrpDemandLineDto> lines) =>
        _repo.CalculateMrpNetAsync(orgId, JsonSerializer.Serialize(lines));

    public async Task<dynamic?> ReleaseWorkOrderAsync(Guid orgId, ReleaseWorkOrderRequest req, string actor)
    {
        try
        {
            return await _repo.ReleaseWorkOrderAsync(orgId, req, actor);
        }
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }

    public async Task<dynamic?> IssueMaterialsAsync(Guid orgId, Guid workOrderId, decimal materialCost, string actor, List<WorkOrderMaterialLineDto>? materials = null)
    {
        var materialsJson = materials is { Count: > 0 }
            ? JsonSerializer.Serialize(materials.Select(m => new { variantRef = m.VariantRef, qty = m.Qty }))
            : null;
        try
        {
            return await _repo.IssueMaterialsAsync(orgId, workOrderId, materialCost, actor, materialsJson);
        }
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }

    public async Task<dynamic?> CompleteWorkOrderAsync(Guid orgId, Guid workOrderId, CompleteWorkOrderRequest req, string actor)
    {
        try
        {
            return await _repo.CompleteWorkOrderAsync(orgId, workOrderId, req, actor);
        }
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }
}
