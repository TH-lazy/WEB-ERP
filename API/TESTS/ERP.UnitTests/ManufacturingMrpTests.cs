using System;
using System.Collections.Generic;
using InventoryService.Services;
using Xunit;

namespace ERP.UnitTests;

public class ManufacturingMrpTests
{
    [Fact]
    public void CalculateNetRequirements_MultiLevelBomWithScrapYield_ShouldExplodeAndSuggestPurchaseQty()
    {
        var fg = Guid.NewGuid();
        var subAsm = Guid.NewGuid();
        var rawSteel = Guid.NewGuid();
        var rawScrew = Guid.NewGuid();

        var bom = new List<MrpBomComponent>
        {
            new(fg, subAsm, QtyPerParent: 2m, ScrapRatePct: 0m),
            new(subAsm, rawSteel, QtyPerParent: 3m, ScrapRatePct: 10m), // 10 * 2 * 3 = 60, +10% scrap => 66
            new(fg, rawScrew, QtyPerParent: 4m, ScrapRatePct: 0m)       // 10 * 4 = 40
        };

        var stock = new Dictionary<Guid, MrpStockPosition>
        {
            [rawSteel] = new(OnHand: 20m, ScheduledReceipts: 10m, SafetyStock: 5m), // Net = 66 - 20 - 10 + 5 = 41
            [rawScrew] = new(OnHand: 50m, ScheduledReceipts: 0m, SafetyStock: 5m)   // Net = max(0, 40 - 50 + 5) = 0
        };

        var plan = MrpPlanningEngine.CalculateNetRequirements(fg, demandQty: 10m, bom, stock);

        var steelReq = Assert.Single(plan, x => x.ComponentVariantId == rawSteel);
        Assert.Equal(66m, steelReq.GrossRequiredQty);
        Assert.Equal(41m, steelReq.NetPurchaseSuggestionQty);

        var screwReq = Assert.Single(plan, x => x.ComponentVariantId == rawScrew);
        Assert.Equal(40m, screwReq.GrossRequiredQty);
        Assert.Equal(0m, screwReq.NetPurchaseSuggestionQty);
    }

    [Fact]
    public void RollupWipCost_WithScrapQuantity_ShouldComputeGoodUnitCostAndTotalWip154()
    {
        // Material cost 10,000,000 + Labor/Overhead 2,000,000 = 12,000,000 total WIP (154)
        // Planned 100, Good 96, Scrap 4 => Good Unit Cost into 155 = 12,000,000 / 96 = 125,000
        var rollup = MrpPlanningEngine.RollupWipCost(
            materialCostIssued: 10_000_000m,
            overheadAndLaborCost: 2_000_000m,
            goodCompletedQty: 96m,
            scrapQty: 4m);

        Assert.Equal(12_000_000m, rollup.TotalWip154Cost);
        Assert.Equal(125_000m, rollup.FinishedGoods155UnitCost);
        Assert.Equal(4.00m, rollup.ScrapRatePercent);
    }
}
