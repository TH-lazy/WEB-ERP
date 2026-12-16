using System.Text.RegularExpressions;
using ERP.QA.Domain.Entities;

namespace ERP.QA.Domain.Security;

public static class QaPermissions
{
    public const string DashboardView = "qa.dashboard.view";
    public const string ProjectManage = "qa.project.manage";
    public const string RequirementManage = "qa.requirement.manage";
    public const string TestCaseView = "qa.testcase.view";
    public const string TestCaseCreate = "qa.testcase.create";
    public const string TestCaseEdit = "qa.testcase.edit";
    public const string TestCaseApprove = "qa.testcase.approve";
    public const string TestPlanManage = "qa.testplan.manage";
    public const string ExecutionRun = "qa.execution.run";
    public const string ExecutionCancel = "qa.execution.cancel";
    public const string EnvironmentManage = "qa.environment.manage";
    public const string EnvironmentApprove = "qa.environment.approve";
    public const string SecurityExecute = "qa.security.execute";
    public const string PerformanceExecute = "qa.performance.execute";
    public const string ChaosExecute = "qa.chaos.execute";
    public const string DefectManage = "qa.defect.manage";
    public const string DefectVerify = "qa.defect.verify";
    public const string EvidenceView = "qa.evidence.view";
    public const string EvidenceExport = "qa.evidence.export";
    public const string ReportView = "qa.report.view";
    public const string ReportExport = "qa.report.export";
    public const string QualityGateManage = "qa.qualitygate.manage";
    public const string ReleaseApprove = "qa.release.approve";
    public const string RiskAccept = "qa.risk.accept";
    public const string AiGenerate = "qa.ai.generate";
    public const string AuditView = "qa.audit.view";

    public static readonly IReadOnlyList<string> All = new[]
    {
        DashboardView, ProjectManage, RequirementManage, TestCaseView, TestCaseCreate,
        TestCaseEdit, TestCaseApprove, TestPlanManage, ExecutionRun, ExecutionCancel,
        EnvironmentManage, EnvironmentApprove, SecurityExecute, PerformanceExecute,
        ChaosExecute, DefectManage, DefectVerify, EvidenceView, EvidenceExport,
        ReportView, ReportExport, QualityGateManage, ReleaseApprove, RiskAccept,
        AiGenerate, AuditView
    };
}

public sealed record QaPrincipal(string Username, string Role, string AccountType = "QA_STAFF")
{
    public bool IsCustomer => string.Equals(AccountType, "CUSTOMER", StringComparison.OrdinalIgnoreCase);
}

public static class QaAuthEvaluator
{
    private static readonly Dictionary<string, HashSet<string>> RolePermissions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["QA_SUPER_ADMIN"] = new(QaPermissions.All, StringComparer.OrdinalIgnoreCase),
        ["QA_ADMIN"] = new(QaPermissions.All.Where(p => p != QaPermissions.ReleaseApprove && p != QaPermissions.RiskAccept), StringComparer.OrdinalIgnoreCase),
        ["QA_MANAGER"] = new(new[]
        {
            QaPermissions.DashboardView, QaPermissions.RequirementManage, QaPermissions.TestCaseView, QaPermissions.TestCaseCreate,
            QaPermissions.TestCaseEdit, QaPermissions.TestCaseApprove, QaPermissions.TestPlanManage, QaPermissions.ExecutionRun,
            QaPermissions.ExecutionCancel, QaPermissions.DefectManage, QaPermissions.DefectVerify, QaPermissions.EvidenceView,
            QaPermissions.EvidenceExport, QaPermissions.ReportView, QaPermissions.ReportExport, QaPermissions.QualityGateManage,
            QaPermissions.AuditView
        }, StringComparer.OrdinalIgnoreCase),
        ["QA_ARCHITECT"] = new(new[]
        {
            QaPermissions.DashboardView, QaPermissions.ProjectManage, QaPermissions.RequirementManage, QaPermissions.TestCaseView,
            QaPermissions.TestCaseCreate, QaPermissions.TestCaseEdit, QaPermissions.TestCaseApprove, QaPermissions.TestPlanManage,
            QaPermissions.ExecutionRun, QaPermissions.ExecutionCancel, QaPermissions.EnvironmentManage, QaPermissions.SecurityExecute,
            QaPermissions.PerformanceExecute, QaPermissions.DefectManage, QaPermissions.DefectVerify, QaPermissions.EvidenceView,
            QaPermissions.ReportView, QaPermissions.ReportExport, QaPermissions.QualityGateManage, QaPermissions.AiGenerate, QaPermissions.AuditView
        }, StringComparer.OrdinalIgnoreCase),
        ["QA_ENGINEER"] = new(new[]
        {
            QaPermissions.DashboardView, QaPermissions.TestCaseView, QaPermissions.TestCaseCreate, QaPermissions.TestCaseEdit,
            QaPermissions.ExecutionRun, QaPermissions.ExecutionCancel, QaPermissions.DefectManage, QaPermissions.DefectVerify,
            QaPermissions.EvidenceView, QaPermissions.ReportView
        }, StringComparer.OrdinalIgnoreCase),
        ["AUTOMATION_ENGINEER"] = new(new[]
        {
            QaPermissions.DashboardView, QaPermissions.TestCaseView, QaPermissions.TestCaseCreate, QaPermissions.TestCaseEdit,
            QaPermissions.TestPlanManage, QaPermissions.ExecutionRun, QaPermissions.ExecutionCancel, QaPermissions.DefectManage,
            QaPermissions.EvidenceView, QaPermissions.ReportView, QaPermissions.AiGenerate
        }, StringComparer.OrdinalIgnoreCase),
        ["MANUAL_TESTER"] = new(new[]
        {
            QaPermissions.DashboardView, QaPermissions.TestCaseView, QaPermissions.TestCaseCreate,
            QaPermissions.DefectManage, QaPermissions.DefectVerify, QaPermissions.EvidenceView, QaPermissions.ReportView
        }, StringComparer.OrdinalIgnoreCase),
        ["DEVELOPER"] = new(new[]
        {
            QaPermissions.DashboardView, QaPermissions.TestCaseView, QaPermissions.ExecutionRun,
            QaPermissions.DefectManage, QaPermissions.EvidenceView, QaPermissions.ReportView
        }, StringComparer.OrdinalIgnoreCase),
        ["SECURITY_TESTER"] = new(new[]
        {
            QaPermissions.DashboardView, QaPermissions.TestCaseView, QaPermissions.TestCaseCreate,
            QaPermissions.ExecutionRun, QaPermissions.SecurityExecute, QaPermissions.DefectManage,
            QaPermissions.EvidenceView, QaPermissions.ReportView, QaPermissions.AuditView
        }, StringComparer.OrdinalIgnoreCase),
        ["PERFORMANCE_TESTER"] = new(new[]
        {
            QaPermissions.DashboardView, QaPermissions.TestCaseView, QaPermissions.TestCaseCreate,
            QaPermissions.ExecutionRun, QaPermissions.PerformanceExecute, QaPermissions.DefectManage,
            QaPermissions.EvidenceView, QaPermissions.ReportView
        }, StringComparer.OrdinalIgnoreCase),
        ["RELEASE_MANAGER"] = new(new[]
        {
            QaPermissions.DashboardView, QaPermissions.TestCaseView, QaPermissions.ReportView, QaPermissions.ReportExport,
            QaPermissions.QualityGateManage, QaPermissions.ReleaseApprove, QaPermissions.RiskAccept, QaPermissions.AuditView
        }, StringComparer.OrdinalIgnoreCase),
        ["AUDITOR"] = new(new[]
        {
            QaPermissions.DashboardView, QaPermissions.TestCaseView, QaPermissions.EvidenceView,
            QaPermissions.ReportView, QaPermissions.ReportExport, QaPermissions.AuditView
        }, StringComparer.OrdinalIgnoreCase),
        ["READ_ONLY_VIEWER"] = new(new[]
        {
            QaPermissions.DashboardView, QaPermissions.TestCaseView, QaPermissions.ReportView
        }, StringComparer.OrdinalIgnoreCase)
    };

    public static bool HasPermission(QaPrincipal? principal, string requiredPermission)
    {
        if (principal == null || string.IsNullOrWhiteSpace(principal.Username) || principal.IsCustomer)
            return false;

        return RolePermissions.TryGetValue(principal.Role, out var perms)
               && perms.Contains(requiredPermission);
    }

    public static string? RequiredPermissionForTestType(string testType) => testType.ToUpperInvariant() switch
    {
        "SECURITY" => QaPermissions.SecurityExecute,
        "PERFORMANCE" => QaPermissions.PerformanceExecute,
        "CHAOS" or "RESILIENCE" => QaPermissions.ChaosExecute,
        _ => QaPermissions.ExecutionRun
    };
}

public sealed record EnvironmentGuardResult(bool IsAllowed, string Reason);

/// <summary>
/// Fail-Closed Environment Guard (ADR-002):
/// Validates ACTUAL target URL, DB host/name, fingerprint, verification flag, and test-type policy —
/// NEVER trusts environment name alone.
/// </summary>
public static class EnvironmentGuard
{
    private static readonly string[] RestrictedTestTypes =
    {
        "DESTRUCTIVE", "LOAD", "STRESS", "SPIKE", "PERFORMANCE", "SECURITY", "ACTIVE_SCAN", "CHAOS", "RESILIENCE", "CONCURRENCY"
    };

    private static readonly string[] ProductionHostMarkers =
    {
        "prod.", ".prod", "production", "live.", "erp-prod", "shop-prod"
    };

    public static EnvironmentGuardResult Evaluate(QaEnvironment? env, string testType, QaPrincipal principal, bool isMutating = false)
    {
        if (env == null)
            return new(false, "ENV_GUARD_DENY: Target environment is null (fail-closed).");

        if (principal.IsCustomer)
            return new(false, "ENV_GUARD_DENY: Customer accounts are strictly forbidden from QA execution.");

        var reqPerm = QaAuthEvaluator.RequiredPermissionForTestType(testType);
        if (reqPerm != null && !QaAuthEvaluator.HasPermission(principal, reqPerm))
            return new(false, $"ENV_GUARD_DENY: Principal '{principal.Username}' ({principal.Role}) lacks required permission '{reqPerm}' for test type '{testType}'.");

        if (!env.IsVerified || string.IsNullOrWhiteSpace(env.TargetFingerprint))
            return new(false, $"ENV_GUARD_DENY: Environment '{env.EnvCode}' is NOT verified or lacks target fingerprint (fail-closed).");

        var normalizedType = testType.Trim().ToUpperInvariant();
        var isRestricted = isMutating || RestrictedTestTypes.Contains(normalizedType, StringComparer.OrdinalIgnoreCase);

        // Inspect ACTUAL target URL & DB host/name — never trust EnvCode label alone!
        var targetCombined = $"{env.BaseUrl} {env.DatabaseHostRef} {env.DatabaseNameRef}".ToLowerInvariant();
        var looksLikeProduction = env.IsProductionLike
            || env.EnvTier.StartsWith("PRODUCTION", StringComparison.OrdinalIgnoreCase)
            || ProductionHostMarkers.Any(m => targetCombined.Contains(m, StringComparison.OrdinalIgnoreCase));

        if (looksLikeProduction && isRestricted)
            return new(false, $"ENV_GUARD_DENY: Blocked restricted/mutating test type '{normalizedType}' against production-like target '{env.BaseUrl}' / '{env.DatabaseHostRef}'.");

        // Explicitly protect shared local ADMIN Shop_* business databases from mutating/load/chaos runs
        var targetsSharedRealDb = string.Equals(env.DatabaseHostRef?.Trim(), "ADMIN", StringComparison.OrdinalIgnoreCase)
            && (env.DatabaseNameRef?.StartsWith("Shop_", StringComparison.OrdinalIgnoreCase) == true)
            && !string.Equals(env.DatabaseNameRef?.Trim(), "Shop_QaDb", StringComparison.OrdinalIgnoreCase);

        if (targetsSharedRealDb && (isMutating || normalizedType is "DESTRUCTIVE" or "CHAOS" or "CONCURRENCY" or "LOAD" or "STRESS"))
            return new(false, $"ENV_GUARD_DENY: Shared business database '{env.DatabaseHostRef}/{env.DatabaseNameRef}' permits READONLY checks only.");

        if (!env.AllowedTestTypes.Any(t => string.Equals(t, normalizedType, StringComparison.OrdinalIgnoreCase) || t == "*"))
            return new(false, $"ENV_GUARD_DENY: Test type '{normalizedType}' is not in AllowedTestTypes for environment '{env.EnvCode}'.");

        return new(true, $"ENV_GUARD_ALLOW: Verified '{env.EnvCode}' ({env.TargetFingerprint}) for '{normalizedType}'.");
    }

    private static readonly HashSet<string> AllowedChaosRunners = new(StringComparer.OrdinalIgnoreCase)
    {
        "toxiproxy-erp-faults",
        "dr-restore-drill"
    };

    /// <summary>
    /// Strict fail-closed gate for Chaos Engineering & DR drills:
    /// ONLY permits whitelisted runners on explicitly isolated QA targets (EnvTier == "QA_ISOLATED").
    /// </summary>
    public static EnvironmentGuardResult EvaluateChaosRunner(QaEnvironment? env, QaPrincipal principal, string runnerId)
    {
        if (string.IsNullOrWhiteSpace(runnerId) || !AllowedChaosRunners.Contains(runnerId.Trim()))
            return new(false, $"ERR_ENV_GUARD_BLOCKED: Chaos runner '{runnerId}' is not on the approved allowlist.");

        if (env == null)
            return new(false, "ERR_ENV_GUARD_BLOCKED: Target environment is null (fail-closed).");

        if (!string.Equals(env.EnvTier?.Trim(), "QA_ISOLATED", StringComparison.OrdinalIgnoreCase))
            return new(false, $"ERR_ENV_GUARD_BLOCKED: Chaos execution is restricted exclusively to EnvTier='QA_ISOLATED' (got '{env.EnvTier}').");

        var baseCheck = Evaluate(env, "CHAOS", principal, isMutating: true);
        if (!baseCheck.IsAllowed)
            return new(false, $"ERR_ENV_GUARD_BLOCKED: {baseCheck.Reason}");

        return new(true, $"ENV_GUARD_ALLOW: Chaos runner '{runnerId}' authorized on isolated QA '{env.EnvCode}'.");
    }
}

public static class SecretRedactor
{
    private static readonly (Regex Pattern, string Replacement)[] Rules =
    {
        (new Regex(@"Bearer\s+[A-Za-z0-9\-_]+\.[A-Za-z0-9\-_]+\.[A-Za-z0-9\-_]+", RegexOptions.IgnoreCase), "Bearer [REDACTED_JWT]"),
        (new Regex(@"(Password|Pwd|SecretKey|RefreshToken|ApiKey|X-Webhook-Signature)\s*[:=]\s*[^;\s""',}]+", RegexOptions.IgnoreCase), "$1=[REDACTED]"),
        (new Regex(@"(""password""|""refreshToken""|""accessToken""|""secretKey"")\s*:\s*""[^""]+""", RegexOptions.IgnoreCase), "$1:\"[REDACTED]\""),
        (new Regex(@"CCCD\s*=\s*\d{9,12}", RegexOptions.IgnoreCase), "CCCD=[REDACTED_PII]")
    };

    public static string Redact(string? input)
    {
        if (string.IsNullOrEmpty(input)) return string.Empty;
        var output = input;
        foreach (var (pattern, replacement) in Rules)
            output = pattern.Replace(output, replacement);
        return output;
    }
}
