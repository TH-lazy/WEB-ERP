using IdentityService.Services;
using Xunit;

namespace ERP.UnitTests;

public class HrmShiftsAuthorizationTests
{
    [Fact]
    public void RegularStaff_GetAttendance_EnforcesSelfFilterUserId_AndRedactsClientIp()
    {
        var staffUserId = Guid.NewGuid();
        var (filterUserId, canViewPeerIp) = HrmShiftsAppService.ResolveAttendancePrivacyScope(
            currentUserId: staffUserId,
            roles: new[] { "STAFF", "CASHIER" },
            permissions: new[] { "pos.orders.create" });

        Assert.Equal(staffUserId, filterUserId);
        Assert.False(canViewPeerIp);

        var row = new Dictionary<string, object?>
        {
            ["UserId"] = staffUserId,
            ["Username"] = "cashier01",
            ["CheckInIp"] = "192.168.1.44"
        };
        var sanitized = HrmShiftsAppService.ApplyAttendanceRowPrivacy(row, canViewPeerIp);
        Assert.Null(sanitized["CheckInIp"]);
    }

    [Fact]
    public void ManagerWithViewAllPermission_SeesTenantAttendance_AndUnmaskedIp()
    {
        var mgrId = Guid.NewGuid();
        var (filterUserId, canViewPeerIp) = HrmShiftsAppService.ResolveAttendancePrivacyScope(
            currentUserId: mgrId,
            roles: new[] { "HR_MANAGER" },
            permissions: new[] { "hrm.attendance.view_all" });

        Assert.Null(filterUserId);
        Assert.True(canViewPeerIp);

        var row = new Dictionary<string, object?>
        {
            ["UserId"] = Guid.NewGuid(),
            ["Username"] = "staff02",
            ["CheckInIp"] = "10.0.0.15"
        };
        var sanitized = HrmShiftsAppService.ApplyAttendanceRowPrivacy(row, canViewPeerIp);
        Assert.Equal("10.0.0.15", sanitized["CheckInIp"]);
    }
}
