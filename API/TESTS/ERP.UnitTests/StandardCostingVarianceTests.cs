using ERP.BuildingBlocks.Pricing;
using Xunit;

namespace ERP.UnitTests;

public class StandardCostingVarianceTests
{
    [Fact]
    public void ComputePurchasePriceVariance_UnfavorableActualGreaterThanStandard_ShouldDebitPpvAndBalance()
    {
        // Qty 100, Standard 50,000, Actual 53,000 => Inventory 156 Debit 5,000,000, PPV Debit 300,000, AP 331 Credit 5,300,000
        var res = CostLayerPricingEngine.ComputePurchasePriceVariance(
            receivedQty: 100m,
            standardUnitCost: 50_000m,
            actualUnitCost: 53_000m);

        Assert.Equal(5_000_000m, res.StandardInventoryAmount);
        Assert.Equal(5_300_000m, res.ActualPurchaseAmount);
        Assert.Equal(300_000m, res.PurchasePriceVariance);
        Assert.False(res.IsFavorable);
        Assert.Equal(res.TotalDebit, res.TotalCredit);
        Assert.Equal(5_300_000m, res.TotalDebit);
    }

    [Fact]
    public void ComputePurchasePriceVariance_FavorableActualLessThanStandard_ShouldCreditPpvAndBalance()
    {
        // Qty 100, Standard 50,000, Actual 47,500 => Inventory 156 Debit 5,000,000, AP 331 Credit 4,750,000, PPV Credit 250,000
        var res = CostLayerPricingEngine.ComputePurchasePriceVariance(
            receivedQty: 100m,
            standardUnitCost: 50_000m,
            actualUnitCost: 47_500m);

        Assert.Equal(5_000_000m, res.StandardInventoryAmount);
        Assert.Equal(4_750_000m, res.ActualPurchaseAmount);
        Assert.Equal(-250_000m, res.PurchasePriceVariance);
        Assert.True(res.IsFavorable);
        Assert.Equal(res.TotalDebit, res.TotalCredit);
        Assert.Equal(5_000_000m, res.TotalDebit);
    }

    [Fact]
    public void AllocateCostLayers_StandardMethod_ShouldValueIssueAtStandardUnitCost()
    {
        var layers = new[]
        {
            new CostLayerPricingEngine.CostLayerInput { RemainingQty = 50m, BaseUnitCost = 100_000m }
        };

        var issue = CostLayerPricingEngine.AllocateCostLayers(layers, qtyToIssue: 10m, costingMethod: "STANDARD", standardUnitCost: 95_000m);

        Assert.Equal("STANDARD", issue.CostingMethodUsed);
        Assert.Equal(950_000m, issue.TotalCost);
        Assert.Equal(95_000m, issue.EffectiveUnitCost);
        Assert.Equal(40m, issue.RemainingQty);
    }
}
