namespace ERP.BuildingBlocks.Security;

public sealed record LoginScopeDecision(
    bool IsAllowed,
    Guid? EffectiveOrganizationId,
    bool IsCrossStoreEcosystemSso,
    string? DenialReason = null);

/// <summary>
/// Pure domain policy kiểm soát phạm vi đăng nhập giữa Multi-Store Single-Industry
/// (STAFF cô lập 100% theo Store; CUSTOMER hỗ trợ 2 chế độ ISOLATED và ECOSYSTEM_SSO).
/// </summary>
public static class TenantAuthPolicy
{
    public const string ModeIsolated = "ISOLATED";
    public const string ModeEcosystemSso = "ECOSYSTEM_SSO";

    public static LoginScopeDecision EvaluateLoginScope(
        string? accountType,
        Guid? userOrgId,
        Guid? userEcosystemId,
        Guid? targetOrgId,
        Guid? targetOrgEcosystemId,
        string? targetOrgAuthMode,
        string? targetOrgName = null)
    {
        if (!targetOrgId.HasValue || targetOrgId.Value == Guid.Empty)
            return new LoginScopeDecision(true, userOrgId, false);

        var storeLabel = string.IsNullOrWhiteSpace(targetOrgName)
            ? targetOrgId.Value.ToString()
            : targetOrgName;

        var isCustomer = string.Equals(accountType?.Trim(), "CUSTOMER", StringComparison.OrdinalIgnoreCase);

        if (!isCustomer)
        {
            if (userOrgId.HasValue && userOrgId.Value == targetOrgId.Value)
                return new LoginScopeDecision(true, targetOrgId.Value, false);

            return new LoginScopeDecision(
                false,
                null,
                false,
                $"Tài khoản quản trị không thuộc cửa hàng '{storeLabel}'. Vui lòng đăng nhập đúng cổng quản trị của cửa hàng bạn phụ trách.");
        }

        // Customer thuộc trực tiếp cửa hàng đích
        if (userOrgId.HasValue && userOrgId.Value == targetOrgId.Value)
            return new LoginScopeDecision(true, targetOrgId.Value, false);

        // Customer đăng nhập liên chuỗi trong cùng Ecosystem (ECOSYSTEM_SSO)
        var isEcoSso = string.Equals(targetOrgAuthMode?.Trim(), ModeEcosystemSso, StringComparison.OrdinalIgnoreCase);
        if (isEcoSso
            && userEcosystemId.HasValue && userEcosystemId.Value != Guid.Empty
            && targetOrgEcosystemId.HasValue && targetOrgEcosystemId.Value == userEcosystemId.Value)
        {
            return new LoginScopeDecision(true, targetOrgId.Value, true);
        }

        return new LoginScopeDecision(
            false,
            null,
            false,
            $"Cửa hàng '{storeLabel}' áp dụng chế độ cô lập tài khoản khách hàng ({ModeIsolated}) hoặc không thuộc hệ sinh thái tài khoản của bạn.");
    }
}
