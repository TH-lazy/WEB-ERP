using System;
using System.Collections.Generic;
using System.Linq;
using AccountingService.Models;
using AccountingService.Services;
using ERP.BuildingBlocks.Exceptions;
using Xunit;

namespace ERP.UnitTests;

public class VasAccountingFullTests
{
    [Fact]
    public void ValidateDoubleEntryBalance_ShouldRejectLineWithBothDebitAndCreditPositive()
    {
        var lines = new List<JournalLineInput>
        {
            new() { AccountCode = "111", DebitAmount = 100_000m, CreditAmount = 50_000m },
            new() { AccountCode = "511", DebitAmount = 0m, CreditAmount = 50_000m }
        };

        var ex = Assert.Throws<BusinessException>(() => AccountingAppService.ValidateDoubleEntryBalance(lines));
        Assert.Contains("độc lập", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void BuildVoidReversalLines_ShouldSwapDebitAndCreditSymmetrically_AndBalanceZeroNet()
    {
        var original = new List<JournalLineInput>
        {
            new() { AccountCode = "111", DebitAmount = 1_100_000m, CreditAmount = 0m, LineNote = "Thu tien" },
            new() { AccountCode = "511", DebitAmount = 0m, CreditAmount = 1_000_000m, LineNote = "Doanh thu" },
            new() { AccountCode = "3331", DebitAmount = 0m, CreditAmount = 100_000m, LineNote = "VAT" }
        };

        var reversed = VasAccountingEngine.BuildVoidReversalLines(original, "Sai so tien");
        AccountingAppService.ValidateDoubleEntryBalance(reversed);

        Assert.Equal(original.Count, reversed.Count);
        Assert.Equal(1_100_000m, reversed[0].CreditAmount);
        Assert.Equal(0m, reversed[0].DebitAmount);
        Assert.Equal(1_000_000m, reversed[1].DebitAmount);
        Assert.Equal(100_000m, reversed[2].DebitAmount);

        var combined = original.Concat(reversed)
            .GroupBy(x => x.AccountCode)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.DebitAmount - x.CreditAmount));
        Assert.All(combined.Values, net => Assert.Equal(0m, net));
    }

    [Fact]
    public void BuildAutoCloseTo911Lines_ShouldTransferRevenueAndExpenseTo911AndNetProfitTo421_Balanced()
    {
        var periodBalances = new List<VasAccountBalanceInput>
        {
            new("511", 0m, 10_000_000m),
            new("521", 500_000m, 0m),
            new("632", 6_000_000m, 0m),
            new("641", 1_000_000m, 0m),
            new("642", 800_000m, 0m),
            new("711", 0m, 300_000m),
            new("811", 200_000m, 0m)
        };

        var result = VasAccountingEngine.BuildAutoCloseTo911(periodBalances);

        // Net profit = (10,000,000 + 300,000) - (500,000 + 6,000,000 + 1,000,000 + 800,000 + 200,000) = 1,800,000
        Assert.Equal(1_800_000m, result.NetProfit);
        AccountingAppService.ValidateDoubleEntryBalance(result.Lines);

        // TK 911 must net to 0 after closing into 421
        var net911 = result.Lines.Where(l => l.AccountCode == "911").Sum(l => l.DebitAmount - l.CreditAmount);
        Assert.Equal(0m, net911);

        var line421 = Assert.Single(result.Lines, l => l.AccountCode == "421");
        Assert.Equal(1_800_000m, line421.CreditAmount);
        Assert.Equal(0m, line421.DebitAmount);
    }

    [Fact]
    public void BuildAutoCloseTo911_WhenNetLoss_ShouldDebit421AndCredit911()
    {
        var periodBalances = new List<VasAccountBalanceInput>
        {
            new("511", 0m, 2_000_000m),
            new("632", 3_500_000m, 0m)
        };

        var result = VasAccountingEngine.BuildAutoCloseTo911(periodBalances);
        Assert.Equal(-1_500_000m, result.NetProfit);
        AccountingAppService.ValidateDoubleEntryBalance(result.Lines);

        var line421 = Assert.Single(result.Lines, l => l.AccountCode == "421");
        Assert.Equal(1_500_000m, line421.DebitAmount);
        Assert.Equal(0m, line421.CreditAmount);
    }
}
