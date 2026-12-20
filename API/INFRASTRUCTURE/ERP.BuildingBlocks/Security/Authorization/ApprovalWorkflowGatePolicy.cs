using ERP.BuildingBlocks.Exceptions;

namespace ERP.BuildingBlocks.Security.Authorization;

/// <summary>
/// V17.2 (GAP-P08): Chính sách cưỡng chế phê duyệt theo ngưỡng giá trị chứng từ & kiểm tra vai trò (Role) từ JWT đã xác thực.
/// </summary>
public static class ApprovalWorkflowGatePolicy
{
    public static void EnsureApproverHasRequiredRole(IEnumerable<string>? jwtRoles, string? requiredRole)
    {
        if (string.IsNullOrWhiteSpace(requiredRole)) return;

        var roles = (jwtRoles ?? Array.Empty<string>())
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r.Trim().ToUpperInvariant())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (roles.Contains("SUPER_ADMIN") || roles.Contains("SYSTEM_ADMIN"))
            return;

        var target = requiredRole.Trim().ToUpperInvariant();
        if (!roles.Contains(target))
        {
            throw new ForbiddenException($"Tài khoản không có vai trò '{target}' bắt buộc để phê duyệt cấp này.");
        }
    }

    public static string DetermineInitialDocumentStatus(decimal totalAmount, decimal? thresholdAmount, string defaultStatus = "APPROVED")
    {
        if (thresholdAmount.HasValue && thresholdAmount.Value > 0m && totalAmount > thresholdAmount.Value)
        {
            return "PENDING_APPROVAL";
        }
        return defaultStatus;
    }

    public static string ResolveStatusAfterDecision(string? decision)
    {
        var norm = (decision ?? string.Empty).Trim().ToUpperInvariant();
        return norm switch
        {
            "APPROVE" or "APPROVED" => "APPROVED",
            "REJECT" or "REJECTED" => "REJECTED",
            _ => throw new BusinessException($"Quyết định phê duyệt không hợp lệ: '{decision}'.")
        };
    }
}
