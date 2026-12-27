using System;
using System.Collections.Generic;
using PurchaseService.Services;
using Xunit;

namespace ERP.UnitTests;

public class ThreeWayMatchingTests
{
    [Fact]
    public void Evaluate_ExactMatch_ShouldReturnMatchedAndEligibleForApPosting()
    {
        var sku = Guid.NewGuid();
        var po = new List<ThreeWayPoLine> { new(sku, 10m, 100_000m) };
        var grn = new List<ThreeWayGrnLine> { new(sku, 10m, 100_000m) };
        var inv = new List<ThreeWayInvoiceLine> { new(sku, 10m, 100_000m) };

        var res = ThreeWayMatchingEngine.Evaluate(po, grn, inv, tolerancePercent: 1.0m);

        Assert.Equal(ThreeWayMatchStatus.Matched, res.Status);
        Assert.True(res.CanPostApAutomatically);
        Assert.Empty(res.Variances);
        Assert.Equal(1_000_000m, res.InvoiceTotalAmount);
    }

    [Fact]
    public void Evaluate_WithinPriceTolerance_ShouldReturnMatched()
    {
        var sku = Guid.NewGuid();
        var po = new List<ThreeWayPoLine> { new(sku, 10m, 100_000m) };
        var grn = new List<ThreeWayGrnLine> { new(sku, 10m, 100_000m) };
        var inv = new List<ThreeWayInvoiceLine> { new(sku, 10m, 100_800m) }; // +0.8% <= 1.0%

        var res = ThreeWayMatchingEngine.Evaluate(po, grn, inv, tolerancePercent: 1.0m);

        Assert.Equal(ThreeWayMatchStatus.Matched, res.Status);
        Assert.True(res.CanPostApAutomatically);
    }

    [Fact]
    public void Evaluate_QuantityOverBillExceedingGrn_ShouldReturnVarianceHold()
    {
        var sku = Guid.NewGuid();
        var po = new List<ThreeWayPoLine> { new(sku, 10m, 100_000m) };
        var grn = new List<ThreeWayGrnLine> { new(sku, 8m, 100_000m) };
        var inv = new List<ThreeWayInvoiceLine> { new(sku, 10m, 100_000m) }; // billed 10, only received 8

        var res = ThreeWayMatchingEngine.Evaluate(po, grn, inv, tolerancePercent: 1.0m);

        Assert.Equal(ThreeWayMatchStatus.VarianceHold, res.Status);
        Assert.False(res.CanPostApAutomatically);
        Assert.Contains(res.Variances, v => v.ReasonCode == "QTY_OVER_GRN");
    }

    [Fact]
    public void Evaluate_PriceVarianceExceedingTolerance_ShouldReturnVarianceHold()
    {
        var sku = Guid.NewGuid();
        var po = new List<ThreeWayPoLine> { new(sku, 10m, 100_000m) };
        var grn = new List<ThreeWayGrnLine> { new(sku, 10m, 100_000m) };
        var inv = new List<ThreeWayInvoiceLine> { new(sku, 10m, 105_000m) }; // +5% > 1%

        var res = ThreeWayMatchingEngine.Evaluate(po, grn, inv, tolerancePercent: 1.0m);

        Assert.Equal(ThreeWayMatchStatus.VarianceHold, res.Status);
        Assert.False(res.CanPostApAutomatically);
        Assert.Contains(res.Variances, v => v.ReasonCode == "PRICE_VARIANCE_EXCEEDED");
    }
}
