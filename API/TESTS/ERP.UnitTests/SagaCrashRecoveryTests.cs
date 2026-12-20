using ERP.BuildingBlocks.Messaging;
using InventoryService.Workers;
using Xunit;

namespace ERP.UnitTests;

public class SagaCrashRecoveryTests
{
    [Fact]
    public void ReservationLease_NotCommittedWithinTtl_IsEligibleForSweep()
    {
        var now = new DateTime(2026, 12, 15, 12, 10, 0, DateTimeKind.Utc);
        var expiredLease = new ReservationLeaseSnapshot(
            LeaseId: Guid.NewGuid(),
            OrganizationId: Guid.NewGuid(),
            SagaId: Guid.NewGuid(),
            WarehouseRef: "HCM-MAIN",
            VariantRef: Guid.NewGuid(),
            Qty: 3m,
            OrderRef: null,
            ExpiresAtUtc: now.AddMinutes(-1),
            Status: ReservationLeaseStatus.PendingCommit);

        var activeLease = expiredLease with { LeaseId = Guid.NewGuid(), ExpiresAtUtc = now.AddMinutes(4) };

        Assert.True(OrphanReservationSweeperPolicy.IsEligibleForSweep(expiredLease, now));
        Assert.False(OrphanReservationSweeperPolicy.IsEligibleForSweep(activeLease, now));
    }

    [Fact]
    public void ReservationLease_CommittedWithOrderId_IsNeverSwept()
    {
        var now = new DateTime(2026, 12, 15, 12, 30, 0, DateTimeKind.Utc);
        var committedLease = new ReservationLeaseSnapshot(
            LeaseId: Guid.NewGuid(),
            OrganizationId: Guid.NewGuid(),
            SagaId: Guid.NewGuid(),
            WarehouseRef: "HCM-MAIN",
            VariantRef: Guid.NewGuid(),
            Qty: 5m,
            OrderRef: Guid.NewGuid(),
            ExpiresAtUtc: now.AddMinutes(-20),
            Status: ReservationLeaseStatus.Committed);

        Assert.False(OrphanReservationSweeperPolicy.IsEligibleForSweep(committedLease, now));
    }

    [Fact]
    public void SagaStateMachine_Transitions_StartedToCompensatingToAborted()
    {
        var saga = OrderSagaStateMachine.Start(Guid.NewGuid(), "CREATE_ORDER", "ORD-TEST-001");
        Assert.Equal(SagaStatus.Started, saga.Status);

        saga.Advance("RESERVE_INVENTORY");
        Assert.Equal(SagaStatus.InProgress, saga.Status);
        Assert.Equal("RESERVE_INVENTORY", saga.CurrentStep);

        saga.MarkCompensating("Order DB commit crashed");
        Assert.Equal(SagaStatus.Compensating, saga.Status);
        Assert.Contains("crashed", saga.LastError ?? string.Empty);

        saga.Abort("Orphan reservations released");
        Assert.Equal(SagaStatus.Aborted, saga.Status);

        Assert.Throws<InvalidOperationException>(() => saga.Complete());
    }
}
