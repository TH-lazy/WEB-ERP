using System;
using System.Collections.Generic;
using AccountingService.Services;
using Xunit;

namespace ERP.UnitTests;

public class BankReconcileAndConsolidationTests
{
    [Fact]
    public void AutoMatchBankStatements_ShouldMatchExactAndFuzzyWithin3Days_AndFlagUnmatchedAsSuspense()
    {
        var baseDate = new DateTime(2026, 12, 10);
        var bankLines = new List<BankStatementLineInput>
        {
            new(Guid.NewGuid(), baseDate, 5_000_000m, "FT2026-ORD001 Thanh toan don hang"),
            new(Guid.NewGuid(), baseDate.AddDays(2), 2_500_000m, "Chuyen khoan KH B"),
            new(Guid.NewGuid(), baseDate.AddDays(1), 999_000m, "Giao dich la khong khop")
        };

        var ledger112 = new List<LedgerBankLineInput>
        {
            new(Guid.NewGuid(), baseDate, 5_000_000m, "ORD001"),
            new(Guid.NewGuid(), baseDate, 2_500_000m, "INV-999")
        };

        var result = BankReconciliationEngine.AutoMatch(bankLines, ledger112, dateWindowDays: 3);

        Assert.Equal(2, result.MatchedCount);
        Assert.Equal(1, result.SuspenseCount);
        Assert.Contains(result.Matches, m => m.Status == "MATCHED_EXACT" && m.ConfidenceScore >= 0.95m);
        Assert.Contains(result.Matches, m => m.Status == "MATCHED_FUZZY" && m.ConfidenceScore >= 0.70m);
        Assert.Contains(result.Matches, m => m.Status == "UNMATCHED_SUSPENSE");
    }

    [Fact]
    public void ConsolidateEntities_ShouldEliminateIntercompany131_331And511_632_WhileKeepingBalanceSheetBalanced()
    {
        // Parent Entity A: Assets 200M (incl. 30M IC AR 131), Liabilities 50M, Equity 150M; Rev 100M (incl. 20M IC 511), COGS 60M
        // Subsidiary B:    Assets 120M, Liabilities 70M (incl. 30M IC AP 331), Equity 50M; Rev 80M, COGS 50M (incl. 20M IC 632)
        var entities = new List<EntityTrialBalanceSnapshot>
        {
            new(Guid.NewGuid(), "ENTITY-A", TotalAssets: 200_000_000m, TotalLiabilities: 50_000_000m, TotalEquity: 150_000_000m,
                Revenue: 100_000_000m, Cogs: 60_000_000m, IntercompanyAr131: 30_000_000m, IntercompanyAp331: 0m,
                IntercompanyRevenue511: 20_000_000m, IntercompanyCogs632: 0m),
            new(Guid.NewGuid(), "ENTITY-B", TotalAssets: 120_000_000m, TotalLiabilities: 70_000_000m, TotalEquity: 50_000_000m,
                Revenue: 80_000_000m, Cogs: 50_000_000m, IntercompanyAr131: 0m, IntercompanyAp331: 30_000_000m,
                IntercompanyRevenue511: 0m, IntercompanyCogs632: 20_000_000m)
        };

        var consolidated = ConsolidationEngine.Consolidate(entities);

        // Intercompany AR 131 & AP 331 eliminated (-30M each)
        Assert.Equal(290_000_000m, consolidated.ConsolidatedAssets);
        Assert.Equal(90_000_000m, consolidated.ConsolidatedLiabilities);
        Assert.Equal(200_000_000m, consolidated.ConsolidatedEquity);
        Assert.Equal(consolidated.ConsolidatedAssets, consolidated.ConsolidatedLiabilities + consolidated.ConsolidatedEquity);
        Assert.True(consolidated.IsBalanceSheetBalanced);

        // Intercompany Revenue 511 & COGS 632 eliminated (-20M each)
        Assert.Equal(160_000_000m, consolidated.ConsolidatedRevenue);
        Assert.Equal(90_000_000m, consolidated.ConsolidatedCogs);
        Assert.Equal(30_000_000m, consolidated.EliminatedArApAmount);
        Assert.Equal(20_000_000m, consolidated.EliminatedRevenueCogsAmount);
    }
}
