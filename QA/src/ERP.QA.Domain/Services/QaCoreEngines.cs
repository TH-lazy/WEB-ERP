using System.Text.RegularExpressions;
using ERP.QA.Domain.Entities;

namespace ERP.QA.Domain.Services;

public static class TestRunStateMachine
{
    private static readonly Dictionary<TestRunState, HashSet<TestRunState>> Transitions = new()
    {
        [TestRunState.CREATED] = new() { TestRunState.QUEUED, TestRunState.CANCELLED },
        [TestRunState.QUEUED] = new() { TestRunState.PREPARING, TestRunState.CANCELLED, TestRunState.INFRASTRUCTURE_ERROR },
        [TestRunState.PREPARING] = new() { TestRunState.RUNNING, TestRunState.CANCELLED, TestRunState.INFRASTRUCTURE_ERROR },
        [TestRunState.RUNNING] = new() { TestRunState.FINALIZING, TestRunState.CANCELLED, TestRunState.TIMED_OUT, TestRunState.INTERRUPTED, TestRunState.INFRASTRUCTURE_ERROR },
        [TestRunState.FINALIZING] = new() { TestRunState.COMPLETED, TestRunState.INFRASTRUCTURE_ERROR },
        [TestRunState.INTERRUPTED] = new() { TestRunState.QUEUED, TestRunState.CANCELLED },
        [TestRunState.COMPLETED] = new(),
        [TestRunState.CANCELLED] = new(),
        [TestRunState.TIMED_OUT] = new(),
        [TestRunState.INFRASTRUCTURE_ERROR] = new() { TestRunState.QUEUED }
    };

    public static bool CanTransition(TestRunState from, TestRunState to) =>
        Transitions.TryGetValue(from, out var allowed) && allowed.Contains(to);
}

public static class QaMetricsCalculator
{
    /// <summary>
    /// Execution Pass Rate = PASS / (PASS + FAIL). Returns null (N/A) when denominator is 0.
    /// Blocked/Skipped/NotRun/Error are strictly excluded from inflating pass rate.
    /// </summary>
    public static double? ComputeExecutionPassRatePercent(int passed, int failed)
    {
        var denom = passed + failed;
        if (denom <= 0) return null;
        return Math.Round((double)passed * 100.0 / denom, 2);
    }

    public static double? ComputeCoveragePercent(int covered, int totalInScope)
    {
        if (totalInScope <= 0) return null;
        return Math.Round((double)covered * 100.0 / totalInScope, 2);
    }
}

public sealed class QualityGateInput
{
    public string ReleaseTag { get; set; } = "V6.2-PREPROD";
    public string EvaluatedBy { get; set; } = "qa-platform";
    public double MinPassRatePercent { get; set; } = 95.0;
    public IReadOnlyList<DefectRecord> Defects { get; set; } = Array.Empty<DefectRecord>();
    public IReadOnlyList<NormalizedTestResult> LatestResults { get; set; } = Array.Empty<NormalizedTestResult>();
    public IReadOnlyList<string> RequiredCriticalCaseCodes { get; set; } = Array.Empty<string>();
}

/// <summary>
/// Release Quality Gate Evaluator (Module 21 — Acceptance Scenarios #12 & #13):
/// - Any open S0_BLOCKER or S1_CRITICAL defect -> NO_GO
/// - Any security/financial/data-integrity failure -> NO_GO
/// - Any required critical test NOT_RUN or BLOCKED (or zero executed tests) -> INSUFFICIENT_EVIDENCE
/// - Pass rate >= threshold & all critical tests PASS & 0 S0/S1 open -> GO
/// </summary>
public static class QualityGateEvaluator
{
    private static readonly HashSet<string> ClosedStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "CLOSED", "VERIFIED", "REJECTED", "DUPLICATE"
    };

    public static QualityGateEvaluation Evaluate(QualityGateInput input)
    {
        var openDefects = input.Defects.Where(d => !ClosedStatuses.Contains(d.Status)).ToList();
        var openS0 = openDefects.Count(d => string.Equals(d.Severity, "S0_BLOCKER", StringComparison.OrdinalIgnoreCase));
        var openS1 = openDefects.Count(d => string.Equals(d.Severity, "S1_CRITICAL", StringComparison.OrdinalIgnoreCase));

        var passed = input.LatestResults.Count(r => r.Status == TestResultStatus.PASS);
        var failed = input.LatestResults.Count(r => r.Status == TestResultStatus.FAIL);
        var passRate = QaMetricsCalculator.ComputeExecutionPassRatePercent(passed, failed);

        var criticalMissingOrBlocked = 0;
        var resultByCode = input.LatestResults
            .GroupBy(r => r.TestCaseCode, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.Attempt).First(), StringComparer.OrdinalIgnoreCase);

        foreach (var reqCode in input.RequiredCriticalCaseCodes)
        {
            if (!resultByCode.TryGetValue(reqCode, out var res)
                || res.Status is TestResultStatus.NOT_RUN or TestResultStatus.BLOCKED or TestResultStatus.SKIPPED)
            {
                criticalMissingOrBlocked++;
            }
        }

        var hasSecFinDataFailure = input.LatestResults.Any(r =>
            r.Status == TestResultStatus.FAIL &&
            r.FailureCategory is FailureCategory.SECURITY_FAILURE or FailureCategory.DATA_INTEGRITY_FAILURE or FailureCategory.BUSINESS_RULE_FAILURE);

        var rules = new List<QualityGateRuleOutcome>
        {
            new()
            {
                RuleCode = "RULE-ZERO-S0-S1",
                Description = "Zero open S0 (Blocker) or S1 (Critical) defects",
                Passed = openS0 == 0 && openS1 == 0,
                IsNonWaivable = true,
                Detail = $"Open S0={openS0}, Open S1={openS1}"
            },
            new()
            {
                RuleCode = "RULE-CRITICAL-EXECUTED",
                Description = "All required critical tests executed with evidence (no NOT_RUN / BLOCKED)",
                Passed = criticalMissingOrBlocked == 0 && (passed + failed) > 0,
                IsNonWaivable = true,
                Detail = $"RequiredCritical={input.RequiredCriticalCaseCodes.Count}, MissingOrBlocked={criticalMissingOrBlocked}, Executed={passed + failed}"
            },
            new()
            {
                RuleCode = "RULE-NO-SEC-FIN-FAIL",
                Description = "Zero security, financial, or data-integrity failures",
                Passed = !hasSecFinDataFailure,
                IsNonWaivable = true,
                Detail = hasSecFinDataFailure ? "Detected failing security/financial/data-integrity test." : "Clean"
            },
            new()
            {
                RuleCode = "RULE-PASS-RATE",
                Description = $"Execution pass rate >= {input.MinPassRatePercent:F1}%",
                Passed = passRate.HasValue && passRate.Value >= input.MinPassRatePercent,
                IsNonWaivable = false,
                Detail = passRate.HasValue ? $"PassRate={passRate.Value:F2}% ({passed}/{passed + failed})" : "N/A (0 executed)"
            }
        };

        QualityGateVerdict verdict;
        if (openS0 > 0 || openS1 > 0 || hasSecFinDataFailure || failed > 0)
            verdict = QualityGateVerdict.NO_GO;
        else if (criticalMissingOrBlocked > 0 || !passRate.HasValue)
            verdict = QualityGateVerdict.INSUFFICIENT_EVIDENCE;
        else if (passRate.Value < input.MinPassRatePercent)
            verdict = QualityGateVerdict.NO_GO;
        else
            verdict = QualityGateVerdict.GO;

        return new QualityGateEvaluation
        {
            ReleaseTag = input.ReleaseTag,
            EvaluatedBy = input.EvaluatedBy,
            Verdict = verdict,
            ExecutionPassRatePercent = passRate,
            OpenBlockerCount = openS0,
            OpenCriticalCount = openS1,
            CriticalTestsNotRunOrBlocked = criticalMissingOrBlocked,
            Rules = rules
        };
    }
}

/// <summary>
/// Independent Decimal Financial Oracle (Module 12 — Zero dependency on ERP production code!).
/// </summary>
public static class FinancialOracleEngine
{
    public sealed record JournalLineCheck(string AccountCode, decimal Debit, decimal Credit);

    public static (bool IsValid, List<string> Violations) ValidateDoubleEntryJournal(IReadOnlyList<JournalLineCheck> lines)
    {
        var violations = new List<string>();
        if (lines.Count < 2) violations.Add("Double-entry journal must contain at least 2 lines.");

        decimal sumDebit = 0m, sumCredit = 0m;
        foreach (var l in lines)
        {
            if (string.IsNullOrWhiteSpace(l.AccountCode)) violations.Add("AccountCode is required.");
            if (l.Debit < 0 || l.Credit < 0) violations.Add($"Negative amount on account {l.AccountCode}.");
            if (l.Debit > 0 && l.Credit > 0) violations.Add($"Circular 200 violation: Account {l.AccountCode} has BOTH Debit ({l.Debit}) and Credit ({l.Credit}) > 0 on the same line.");
            if (l.Debit == 0 && l.Credit == 0) violations.Add($"Zero-value line on account {l.AccountCode}.");
            sumDebit += l.Debit;
            sumCredit += l.Credit;
        }
        if (sumDebit <= 0 || sumDebit != sumCredit)
            violations.Add($"Unbalanced journal: Sum(Debit)={sumDebit:N2} != Sum(Credit)={sumCredit:N2}.");

        return (violations.Count == 0, violations);
    }

    public static decimal ComputeExpectedMwac(decimal existingQty, decimal existingAvgCost, decimal inQty, decimal inUnitCost)
    {
        if (existingQty + inQty <= 0m) return 0m;
        return Math.Round(((existingQty * existingAvgCost) + (inQty * inUnitCost)) / (existingQty + inQty), 4, MidpointRounding.AwayFromZero);
    }

    public static (bool Matches, decimal Variance) VerifyExactCogs(decimal reportedCogs, IReadOnlyList<(decimal Qty, decimal TrueUnitMwac)> shippedLines, decimal tolerance = 0.01m)
    {
        var expected = shippedLines.Sum(x => Math.Round(x.Qty * x.TrueUnitMwac, 2, MidpointRounding.AwayFromZero));
        var variance = Math.Abs(reportedCogs - expected);
        return (variance <= tolerance, reportedCogs - expected);
    }
}

/// <summary>
/// Declarative Scenario DSL Validator (Section 10):
/// Enforces closed action whitelist — rejects arbitrary shell, SQL mutation, or code execution.
/// </summary>
public static class ScenarioDslValidator
{
    private static readonly HashSet<string> AllowedActions = new(StringComparer.OrdinalIgnoreCase)
    {
        "api.request", "assertion.api", "assertion.database", "assertion.financial",
        "business.payment", "business.shipment", "wait.until"
    };

    private static readonly Regex ForbiddenShellPattern = new(@"(cmd\.exe|powershell|bash|/bin/sh|;\s*rm\b|&&|\|\||`|\$\(|DROP\s+TABLE|DELETE\s+FROM|UPDATE\s+\w+\s+SET)", RegexOptions.IgnoreCase);

    public static (bool IsValid, List<string> Errors) Validate(string scenarioCode, IReadOnlyList<string> stepActions, string rawPayload)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(scenarioCode)) errors.Add("Scenario code is required.");
        if (stepActions.Count == 0) errors.Add("Scenario must contain at least 1 step.");
        foreach (var act in stepActions)
        {
            if (!AllowedActions.Contains(act))
                errors.Add($"Forbidden or unregistered DSL action '{act}'.");
        }
        if (ForbiddenShellPattern.IsMatch(rawPayload))
            errors.Add("Forbidden shell/SQL-mutation pattern detected in scenario DSL payload.");

        return (errors.Count == 0, errors);
    }
}
