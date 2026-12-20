using System;
using System.Collections.Generic;
using CrmService.Services;
using ERP.BuildingBlocks.Exceptions;
using Xunit;

namespace ERP.UnitTests;

public class CreditLimitAndAgingTests
{
    [Fact]
    public void EvaluateCreditExposure_WhenExceedingLimitWithoutOverride_ShouldRejectWithErrCreditLimitExceeded()
    {
        var decision = CreditAndDunningEngine.EvaluateCreditExposure(
            creditLimit: 10_000_000m,
            currentOpenDebt: 7_500_000m,
            newOrderTotal: 3_000_000m,
            isCreditFrozen: false,
            hasManagerOverride: false);

        Assert.False(decision.IsAllowed);
        Assert.Equal("ERR_CREDIT_LIMIT_EXCEEDED", decision.ErrorCode);
        Assert.Equal(500_000m, decision.ExceededAmount);
    }

    [Fact]
    public void EvaluateCreditExposure_WhenWithinLimitOrManagerOverride_ShouldAllow()
    {
        var within = CreditAndDunningEngine.EvaluateCreditExposure(10_000_000m, 4_000_000m, 5_000_000m, false, false);
        Assert.True(within.IsAllowed);

        var overridden = CreditAndDunningEngine.EvaluateCreditExposure(10_000_000m, 9_000_000m, 3_000_000m, false, true);
        Assert.True(overridden.IsAllowed);
    }

    [Fact]
    public void ClassifyAgingBuckets_ShouldPlaceInvoicesInExactFourBuckets()
    {
        var asOf = new DateTime(2026, 12, 16);
        var items = new List<AgingDebtLine>
        {
            new(Guid.NewGuid(), "KH A", asOf.AddDays(-10), 1_000_000m),  // 0-30
            new(Guid.NewGuid(), "KH B", asOf.AddDays(-45), 2_000_000m),  // 31-60
            new(Guid.NewGuid(), "KH C", asOf.AddDays(-75), 3_000_000m),  // 61-90
            new(Guid.NewGuid(), "KH D", asOf.AddDays(-120), 4_000_000m), // >90
        };

        var summary = CreditAndDunningEngine.ComputeAgingBuckets(items, asOf);

        Assert.Equal(1_000_000m, summary.Bucket0To30);
        Assert.Equal(2_000_000m, summary.Bucket31To60);
        Assert.Equal(3_000_000m, summary.Bucket61To90);
        Assert.Equal(4_000_000m, summary.BucketOver90);
        Assert.Equal(10_000_000m, summary.TotalOutstanding);
    }

    [Fact]
    public void EvaluateDunningAction_WhenPastFreezeThreshold_ShouldTriggerCreditFreeze()
    {
        var action = CreditAndDunningEngine.EvaluateDunningLevel(overdueDays: 65, freezeAfterDays: 60);
        Assert.Equal("FREEZE_CREDIT", action.ActionType);
        Assert.True(action.ShouldFreezeCredit);

        var reminder = CreditAndDunningEngine.EvaluateDunningLevel(overdueDays: 15, freezeAfterDays: 60);
        Assert.Equal("REMINDER_L1", reminder.ActionType);
        Assert.False(reminder.ShouldFreezeCredit);
    }
}
