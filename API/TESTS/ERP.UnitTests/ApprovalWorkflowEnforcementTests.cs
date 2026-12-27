using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Security.Authorization;
using PurchaseService.Services;
using Xunit;

namespace ERP.UnitTests;

public class ApprovalWorkflowEnforcementTests
{
    [Fact]
    public void ApproverWithoutRequiredRole_IsDeniedWithForbidden()
    {
        var staffRoles = new[] { "STAFF", "CASHIER" };
        Assert.Throws<ForbiddenException>(() =>
            ApprovalWorkflowGatePolicy.EnsureApproverHasRequiredRole(staffRoles, "MANAGER"));
    }

    [Fact]
    public void ApproverWithMatchingRoleOrSuperAdmin_IsAllowed()
    {
        ApprovalWorkflowGatePolicy.EnsureApproverHasRequiredRole(new[] { "MANAGER" }, "MANAGER");
        ApprovalWorkflowGatePolicy.EnsureApproverHasRequiredRole(new[] { "SUPER_ADMIN" }, "DIRECTOR");
    }

    [Fact]
    public void HighValuePo_ExceedingThreshold_EntersPendingApproval_AndBlocksGrnUntilApproved()
    {
        var initialStatus = ApprovalWorkflowGatePolicy.DetermineInitialDocumentStatus(
            totalAmount: 75_000_000m,
            thresholdAmount: 50_000_000m,
            defaultStatus: "APPROVED");

        Assert.Equal("PENDING_APPROVAL", initialStatus);
        Assert.Throws<ConflictException>(() => PurchaseAppService.EnsurePoCanReceiveGoods(initialStatus));

        var unlockedStatus = ApprovalWorkflowGatePolicy.ResolveStatusAfterDecision("APPROVED");
        Assert.Equal("APPROVED", unlockedStatus);
        PurchaseAppService.EnsurePoCanReceiveGoods(unlockedStatus);
    }

    [Fact]
    public void RejectedApprovalCallback_TransitionsToRejected_AndBlocksPosting()
    {
        var rejected = ApprovalWorkflowGatePolicy.ResolveStatusAfterDecision("REJECTED");
        Assert.Equal("REJECTED", rejected);
        Assert.Throws<ConflictException>(() => PurchaseAppService.EnsurePoCanReceiveGoods(rejected));
    }
}
