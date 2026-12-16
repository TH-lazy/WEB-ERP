using System.Collections.Generic;
using AccountingService.Services;
using Xunit;

namespace ERP.UnitTests;

public class MultiCurrencyFxTests
{
    [Fact]
    public void ComputeRealizedFxDifference_WhenSettlementRateHigherOnAr_ShouldPostGainTo515()
    {
        // Booked AR 1,000 USD @ 25,000 VND = 25,000,000; settled @ 25,500 = 25,500,000 -> Gain +500,000 -> Credit 515
        var res = FxRevaluationEngine.ComputeRealizedFx(
            originalAmount: 1_000m,
            bookedRate: 25_000m,
            settlementRate: 25_500m,
            isAssetReceivable: true);

        Assert.Equal(500_000m, res.GainOrLossVnd);
        Assert.Equal("515", res.TargetAccountCode);
        Assert.True(res.IsGain);
        AccountingAppService.ValidateDoubleEntryBalance(res.JournalLines);
    }

    [Fact]
    public void ComputeRealizedFxDifference_WhenSettlementRateHigherOnAp_ShouldPostLossTo635()
    {
        // Booked AP 1,000 USD @ 25,000 VND; settled @ 25,400 -> must pay 400,000 VND more -> Loss -400,000 -> Debit 635
        var res = FxRevaluationEngine.ComputeRealizedFx(
            originalAmount: 1_000m,
            bookedRate: 25_000m,
            settlementRate: 25_400m,
            isAssetReceivable: false);

        Assert.Equal(-400_000m, res.GainOrLossVnd);
        Assert.Equal("635", res.TargetAccountCode);
        Assert.False(res.IsGain);
        AccountingAppService.ValidateDoubleEntryBalance(res.JournalLines);
    }

    [Fact]
    public void ComputeUnrealizedRevaluation_ShouldRouteNetDifferenceThrough413_Balanced()
    {
        var items = new List<MonetaryFxBalanceInput>
        {
            new("112", "USD", OriginalBalance: 2_000m, BookedRate: 25_000m, ClosingRate: 25_250m, IsAsset: true), // +500,000
            new("331", "USD", OriginalBalance: 1_000m, BookedRate: 25_000m, ClosingRate: 25_250m, IsAsset: false) // -250,000
        };

        var res = FxRevaluationEngine.ComputePeriodEndRevaluation(items);

        Assert.Equal(250_000m, res.NetUnrealizedVnd);
        Assert.Contains(res.JournalLines, l => l.AccountCode == "413");
        AccountingAppService.ValidateDoubleEntryBalance(res.JournalLines);
    }
}
