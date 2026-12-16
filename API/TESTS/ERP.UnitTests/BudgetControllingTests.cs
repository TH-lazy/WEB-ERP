using System.Collections.Generic;
using AccountingService.Services;
using ERP.BuildingBlocks.Exceptions;
using Xunit;

namespace ERP.UnitTests;

public class BudgetControllingTests
{
    [Fact]
    public void EvaluateBudgetAvailability_HardBlockOverrun_ShouldThrow50015Error()
    {
        var ex = Assert.Throws<BusinessException>(() =>
            BudgetControllingEngine.EvaluateBudgetAvailability(
                budgetLimit: 100_000_000m,
                actualSpent: 90_000_000m,
                requestedAmount: 15_000_000m,
                enforcementMode: "HARD_BLOCK",
                warnThresholdPercent: 85m));

        Assert.Contains("50015", ex.Message);
    }

    [Fact]
    public void EvaluateBudgetAvailability_At85PercentWarnThreshold_ShouldAllowWithWarning()
    {
        var decision = BudgetControllingEngine.EvaluateBudgetAvailability(
            budgetLimit: 100_000_000m,
            actualSpent: 75_000_000m,
            requestedAmount: 12_000_000m, // 87% >= 85%
            enforcementMode: "WARN",
            warnThresholdPercent: 85m);

        Assert.True(decision.IsAllowed);
        Assert.Equal("WARN", decision.Status);
        Assert.Equal(87.00m, decision.UtilizationPercent);
    }

    [Fact]
    public void SlicePnlByCostCenter_ShouldGroupRevenueExpenseAndNetProfitAccurately()
    {
        var entries = new List<CostCenterLedgerEntry>
        {
            new("CC-RETAIL", "511", 0m, 50_000_000m),
            new("CC-RETAIL", "632", 30_000_000m, 0m),
            new("CC-RETAIL", "641", 5_000_000m, 0m),
            new("CC-ONLINE", "511", 0m, 20_000_000m),
            new("CC-ONLINE", "641", 12_000_000m, 0m)
        };

        var slices = BudgetControllingEngine.SlicePnlByCostCenter(entries);

        var retail = Assert.Single(slices, s => s.CostCenterCode == "CC-RETAIL");
        Assert.Equal(50_000_000m, retail.Revenue);
        Assert.Equal(35_000_000m, retail.Expense);
        Assert.Equal(15_000_000m, retail.NetProfit);

        var online = Assert.Single(slices, s => s.CostCenterCode == "CC-ONLINE");
        Assert.Equal(8_000_000m, online.NetProfit);
    }
}
