using System;
using AccountingService.Services;
using Xunit;

namespace ERP.UnitTests;

public class FixedAssetsDepreciationTests
{
    [Fact]
    public void CalculateMonthlyDepreciation_StraightLine_ShouldCapAtSalvageValueFloor()
    {
        // Acquisition 12,000,000, Salvage 2,000,000, UsefulLife 10 months => 1,000,000/month
        var month1 = DepreciationEngine.CalculateMonthly(
            method: "STRAIGHT_LINE",
            acquisitionCost: 12_000_000m,
            salvageValue: 2_000_000m,
            usefulLifeMonths: 10,
            accumulatedDepreciation: 0m);
        Assert.Equal(1_000_000m, month1.DepreciationAmount);
        Assert.Equal(11_000_000m, month1.NewNetBookValue);

        // Near salvage floor: remaining depreciable = 400,000 -> must cap at 400,000 so NBV == SalvageValue (2,000,000)
        var finalMonth = DepreciationEngine.CalculateMonthly(
            method: "STRAIGHT_LINE",
            acquisitionCost: 12_000_000m,
            salvageValue: 2_000_000m,
            usefulLifeMonths: 10,
            accumulatedDepreciation: 9_600_000m);
        Assert.Equal(400_000m, finalMonth.DepreciationAmount);
        Assert.Equal(2_000_000m, finalMonth.NewNetBookValue);

        // Already at salvage floor -> 0
        var stopped = DepreciationEngine.CalculateMonthly("STRAIGHT_LINE", 12_000_000m, 2_000_000m, 10, 10_000_000m);
        Assert.Equal(0m, stopped.DepreciationAmount);
        Assert.Equal(2_000_000m, stopped.NewNetBookValue);
    }

    [Fact]
    public void CalculateMonthlyDepreciation_DecliningBalance_ShouldApplyAcceleratedRateAndRespectFloor()
    {
        // Double declining (factor 2.0): monthly rate = (2 / 24) applied to NBV 24,000,000 => 2,000,000
        var res = DepreciationEngine.CalculateMonthly(
            method: "DECLINING_BALANCE",
            acquisitionCost: 24_000_000m,
            salvageValue: 2_000_000m,
            usefulLifeMonths: 24,
            accumulatedDepreciation: 0m,
            accelerationFactor: 2.0m);

        Assert.Equal(2_000_000m, res.DepreciationAmount);
        Assert.Equal(22_000_000m, res.NewNetBookValue);
    }

    [Fact]
    public void BuildDisposalJournal_ShouldClear211And214_AndRouteGainTo711OrLossTo811_Balanced()
    {
        // Cost 10,000,000, AccumDepr 6,000,000 (NBV 4,000,000), Sold for 5,000,000 => Gain 1,000,000 -> 711
        var gain = DepreciationEngine.BuildDisposalJournal(10_000_000m, 6_000_000m, 5_000_000m);
        Assert.Equal(1_000_000m, gain.GainOrLoss);
        Assert.Contains(gain.Lines, l => l.AccountCode == "711" && l.CreditAmount == 1_000_000m);
        AccountingAppService.ValidateDoubleEntryBalance(gain.Lines);

        // Sold for 2,500,000 => Loss -1,500,000 -> 811
        var loss = DepreciationEngine.BuildDisposalJournal(10_000_000m, 6_000_000m, 2_500_000m);
        Assert.Equal(-1_500_000m, loss.GainOrLoss);
        Assert.Contains(loss.Lines, l => l.AccountCode == "811" && l.DebitAmount == 1_500_000m);
        AccountingAppService.ValidateDoubleEntryBalance(loss.Lines);
    }
}
