using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using IdentityService.Controllers;
using Microsoft.Data.SqlClient;

namespace IdentityService.Services;

/// <summary>
/// V17.2 (GAP-P09 / DEF-V17-014 Part 2): Proper 4-layer Service cho HRM Shifts & Attendance.
/// Đảm bảo nhân viên thường chỉ xem được bản ghi chấm công của chính mình và ẩn địa chỉ IP đồng nghiệp.
/// </summary>
public sealed class HrmShiftsAppService
{
    private readonly HrmShiftRepository _repo;

    public HrmShiftsAppService(HrmShiftRepository repo)
    {
        _repo = repo;
    }

    public static (Guid? FilterUserId, bool CanViewPeerIp) ResolveAttendancePrivacyScope(
        Guid? currentUserId,
        IEnumerable<string>? roles,
        IEnumerable<string>? permissions)
    {
        var roleSet = (roles ?? Array.Empty<string>())
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r.Trim().ToUpperInvariant())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var permSet = (permissions ?? Array.Empty<string>())
            .Where(p => !string.IsNullOrWhiteSpace(p))
            .Select(p => p.Trim().ToLowerInvariant())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var isPrivileged = roleSet.Contains("SUPER_ADMIN")
            || roleSet.Contains("SYSTEM_ADMIN")
            || roleSet.Contains("TENANT_ADMIN")
            || roleSet.Contains("HR_MANAGER")
            || roleSet.Contains("MANAGER")
            || permSet.Contains("hrm.attendance.view_all")
            || permSet.Contains("identity.users.manage");

        if (isPrivileged)
            return (null, true);

        return (currentUserId ?? Guid.Empty, false);
    }

    public static IDictionary<string, object?> ApplyAttendanceRowPrivacy(IDictionary<string, object?> row, bool canViewPeerIp)
    {
        var copy = new Dictionary<string, object?>(row, StringComparer.OrdinalIgnoreCase);
        if (!canViewPeerIp)
        {
            if (copy.ContainsKey("CheckInIp")) copy["CheckInIp"] = null;
            if (copy.ContainsKey("ClientIp")) copy["ClientIp"] = null;
        }
        return copy;
    }

    public Task<List<dynamic>> GetShiftsAsync(Guid organizationId, DateTime? fromDate, DateTime? toDate) =>
        _repo.GetShiftsAsync(organizationId, fromDate, toDate);

    public async Task<dynamic?> UpsertShiftAsync(Guid organizationId, UpsertStaffShiftRequest req, string actor)
    {
        if (req.UserId == Guid.Empty)
            throw new BusinessException("Vui lòng chọn nhân viên hợp lệ để xếp ca.");
        try { return await _repo.UpsertShiftAsync(organizationId, req, actor); }
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }

    public async Task<dynamic?> CheckInAsync(Guid organizationId, Guid userId, string username, AttendanceActionRequest req, string? ip)
    {
        try { return await _repo.CheckInAsync(organizationId, userId, username, req, ip); }
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }

    public async Task<dynamic?> CheckOutAsync(Guid organizationId, Guid userId, string? notes)
    {
        try { return await _repo.CheckOutAsync(organizationId, userId, notes); }
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }

    public async Task<PagedResult<dynamic>> GetAttendancePagedAsync(
        Guid organizationId,
        Guid? currentUserId,
        IEnumerable<string>? roles,
        IEnumerable<string>? permissions,
        int page,
        int pageSize)
    {
        var (p, ps) = PaginationGuard.ValidateAndClamp(page, pageSize, 100);
        var (filterUserId, canViewPeerIp) = ResolveAttendancePrivacyScope(currentUserId, roles, permissions);
        var paged = await _repo.GetAttendancePagedAsync(organizationId, filterUserId, p, ps);

        if (!canViewPeerIp)
        {
            paged.Items = paged.Items
                .Select(item => item is IDictionary<string, object?> dict
                    ? (dynamic)ApplyAttendanceRowPrivacy(dict, false)
                    : item)
                .ToList();
        }

        return paged;
    }
}
