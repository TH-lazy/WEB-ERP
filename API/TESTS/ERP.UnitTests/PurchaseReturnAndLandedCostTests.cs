using ERP.BuildingBlocks.Exceptions;
using PurchaseService.Services;
using Xunit;

namespace ERP.UnitTests;

public class PurchaseReturnAndLandedCostTests
{
    [Fact]
    public void LandedCost_AllocateByValue_SumsExactlyWithPennyRoundingAbsorbedOnLastLine()
    {
        var lines = new List<LandedCostInputLine>
        {
            new(Guid.NewGuid(), "SKU-1", 3m, 100_000m), // 300,000
            new(Guid.NewGuid(), "SKU-2", 3m, 100_000m), // 300,000
            new(Guid.NewGuid(), "SKU-3", 3m, 100_000m)  // 300,000
        };

        var result = PurchaseV17AppService.ComputeServerSideLandedCostAllocation(1_000m, "BY_VALUE", lines);

        Assert.Equal(3, result.Count);
        Assert.Equal(1_000m, result.Sum(r => r.AllocatedAmount));
        Assert.Equal(333.33m, result[0].AllocatedAmount);
        Assert.Equal(333.33m, result[1].AllocatedAmount);
        Assert.Equal(333.34m, result[2].AllocatedAmount); // last line absorbs penny rounding
    }

    [Fact]
    public void LandedCost_AllocateByQuantity_IgnoresClientSuppliedSplitAndComputesServerSide()
    {
        var lines = new List<LandedCostInputLine>
        {
            new(Guid.NewGuid(), "SKU-A", 2m, 500_000m),
            new(Guid.NewGuid(), "SKU-B", 8m, 50_000m)
        };

        var result = PurchaseV17AppService.ComputeServerSideLandedCostAllocation(500_000m, "BY_QUANTITY", lines);

        Assert.Equal(100_000m, result[0].AllocatedAmount);
        Assert.Equal(400_000m, result[1].AllocatedAmount);
        Assert.Equal(50_000m, result[0].LandedCostPerUnit);
        Assert.Equal(50_000m, result[1].LandedCostPerUnit);
    }

    [Fact]
    public void PurchaseReturn_FifoDebtOffset_CarriesOverflowAcrossMultipleOpenDebts()
    {
        var debts = new List<SupplierDebtSnapshot>
        {
            new(Guid.NewGuid(), new DateTime(2026, 10, 1), 100_000m, 20_000m), // remaining 80,000
            new(Guid.NewGuid(), new DateTime(2026, 11, 1), 150_000m, 0m)       // remaining 150,000
        };

        var plan = PurchaseV17AppService.ComputeFifoDebtOffsets(debts, 120_000m);

        Assert.Equal(2, plan.Offsets.Count);
        Assert.Equal(80_000m, plan.Offsets[0].AppliedAmount);
        Assert.Equal("SETTLED", plan.Offsets[0].NewStatus);
        Assert.Equal(40_000m, plan.Offsets[1].AppliedAmount);
        Assert.Equal("PARTIAL", plan.Offsets[1].NewStatus);
        Assert.Equal(0m, plan.RemainingCreditMemo);
    }

    [Fact]
    public void PurchaseReturn_CrossTenantSupplier_ThrowsForbiddenOrBusinessException()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        Assert.Throws<ForbiddenException>(() => PurchaseV17AppService.EnsureSupplierBelongsToTenant(tenantA, tenantB));
    }

    [Fact]
    public void AccountingPeriodLock50012_MapsToConflictException()
    {
        var mapped = SqlErrorMapper.TryMap(50012, "Kỳ kế toán đã đóng hoặc khóa.", new Exception("SQL 50012"));
        Assert.IsType<ConflictException>(mapped);
    }
}
