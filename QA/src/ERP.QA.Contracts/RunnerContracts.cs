using ERP.QA.Domain.Entities;

namespace ERP.QA.Contracts;

public sealed class RunnerExecutionRequest
{
    public Guid TestRunId { get; set; }
    public int AttemptNo { get; set; } = 1;
    public string CorrelationId { get; set; } = string.Empty;
    public string CommitHash { get; set; } = "workspace-local";
    public string WorkspaceRoot { get; set; } = string.Empty;
    public string ArtifactDirectory { get; set; } = string.Empty;
    public QaEnvironment Environment { get; set; } = new();
    public TestCaseItem TestCase { get; set; } = new();
    public int TimeoutSeconds { get; set; } = 120;
    public Action<string, string, string, string>? OnStepLog { get; set; }
}

public sealed class RunnerArtifactOutput
{
    public string EvidenceType { get; set; } = "LOG";
    public string FileName { get; set; } = string.Empty;
    public string FullPath { get; set; } = string.Empty;
}

public sealed class RunnerExecutionOutput
{
    public bool Succeeded { get; set; }
    public List<NormalizedTestResult> Results { get; set; } = new();
    public List<RunnerArtifactOutput> Artifacts { get; set; } = new();
    public string? RawLog { get; set; }
    public int ExitCode { get; set; }
}

public sealed record RunnerAdapterInfo(string AdapterKey, string DisplayName, IReadOnlyList<string> SupportedTestTypes, bool IsAllowlisted = true);

/// <summary>
/// Module 08 — Runner Adapter Contract:
/// Discover, ValidateConfiguration, Prepare, Execute, Cancel, CollectEvidence, NormalizeResult, Cleanup.
/// </summary>
public interface IRunnerAdapter
{
    RunnerAdapterInfo Info { get; }
    Task<IReadOnlyList<string>> DiscoverAsync(string workspaceRoot, CancellationToken ct = default);
    (bool IsValid, string? Error) ValidateConfiguration(RunnerExecutionRequest request);
    Task PrepareAsync(RunnerExecutionRequest request, CancellationToken ct = default);
    Task<RunnerExecutionOutput> ExecuteAsync(RunnerExecutionRequest request, CancellationToken ct = default);
    Task CleanupAsync(RunnerExecutionRequest request, CancellationToken ct = default);
}

/* --- Control Plane API Request DTOs --- */
public sealed class CreateTestCaseRequest
{
    public string CaseCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public string? RequirementCode { get; set; }
    public string TestType { get; set; } = "UNIT";
    public string Priority { get; set; } = "P1";
    public string RiskLevel { get; set; } = "HIGH";
    public string AdapterKey { get; set; } = "xunit-dotnet";
    public Dictionary<string, string> AdapterConfig { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public string ExpectedOutcome { get; set; } = string.Empty;
    public string Status { get; set; } = "APPROVED";
}

public sealed class CreateSuiteRequest
{
    public string SuiteCode { get; set; } = string.Empty;
    public string SuiteName { get; set; } = string.Empty;
    public string SuiteType { get; set; } = "REGRESSION";
    public string RequiredEnvTier { get; set; } = "QA";
    public List<Guid> TestCaseIds { get; set; } = new();
}

public sealed class CreateEnvironmentRequest
{
    public string EnvCode { get; set; } = string.Empty;
    public string EnvName { get; set; } = string.Empty;
    public string EnvTier { get; set; } = "QA";
    public string BaseUrl { get; set; } = string.Empty;
    public string? DatabaseHostRef { get; set; }
    public string? DatabaseNameRef { get; set; }
    public string TargetFingerprint { get; set; } = string.Empty;
    public List<string> AllowedTestTypes { get; set; } = new();
    public bool IsVerified { get; set; }
    public bool IsProductionLike { get; set; }
}

public sealed class TriggerRunRequest
{
    public Guid? SuiteId { get; set; }
    public List<Guid>? TestCaseIds { get; set; }
    public Guid EnvironmentId { get; set; }
    public string? CommitHash { get; set; }
    public bool ExecuteSynchronously { get; set; } = false;
}

public sealed class CreateDefectRequest
{
    public string Title { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public string Severity { get; set; } = "S1_CRITICAL";
    public string Priority { get; set; } = "P0";
    public string Category { get; set; } = "PRODUCT_BUG";
    public Guid? TestRunId { get; set; }
    public string? TestCaseCode { get; set; }
    public string ExpectedText { get; set; } = string.Empty;
    public string ActualText { get; set; } = string.Empty;
    public string? RecommendedFix { get; set; }
}

public sealed class UpdateDefectStatusRequest
{
    public string Status { get; set; } = "TRIAGED";
    public string? Note { get; set; }
}

public sealed class EvaluateGateRequest
{
    public string ReleaseTag { get; set; } = "V6.2-PREPROD";
    public double MinPassRatePercent { get; set; } = 95.0;
    public List<string>? RequiredCriticalCaseCodes { get; set; }
}

public sealed class StartAutonomousAuditRequest
{
    public string Mode { get; set; } = "QUICK_SMOKE"; // QUICK_SMOKE | FULL_SYSTEM_AUDIT | AUTONOMOUS_EXPLORATORY | MODULE_AUDIT | REGRESSION | CONTINUOUS_QA
    public Guid? EnvironmentId { get; set; }
    public string? ModuleFilter { get; set; }
    public string? SuiteCode { get; set; }
    public string? CommitHash { get; set; }
    public bool ExecuteSynchronously { get; set; } = false;
    public bool HeadedBrowser { get; set; } = false;
    public int SlowMoMs { get; set; } = 0;
    public string? WebBaseUrlOverride { get; set; }
    public string? GatewayBaseUrlOverride { get; set; }
}

public sealed class ContinuousScheduleRequest
{
    public bool Enabled { get; set; }
    public int IntervalMinutes { get; set; } = 30;
}

public interface ILiveExecutionHub
{
    void PublishLog(LiveExecutionLogEntry entry);
    void UpdateState(Action<LiveExecutionState> mutate);
    LiveExecutionState GetSnapshot();
    IReadOnlyList<LiveExecutionLogEntry> GetRecentLogs(int take = 200);
    IAsyncEnumerable<LiveEventEnvelope> SubscribeAsync(CancellationToken ct);
    void BroadcastEvent(string eventType, object payload);
}
