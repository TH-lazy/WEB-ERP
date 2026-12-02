namespace ERP.QA.Domain.Entities;

public enum ExecutionMode
{
    QUICK_SMOKE,
    FULL_SYSTEM_AUDIT,
    AUTONOMOUS_EXPLORATORY,
    MODULE_AUDIT,
    REGRESSION,
    CONTINUOUS_QA
}

public sealed class WorkerRegistration
{
    public string WorkerId { get; set; } = string.Empty;
    public string HostName { get; set; } = Environment.MachineName;
    public int ProcessId { get; set; }
    public string WorkerRole { get; set; } = "EMBEDDED_API_WORKER"; // EMBEDDED_API_WORKER | STANDALONE_WORKER
    public string Status { get; set; } = "ONLINE"; // ONLINE | BUSY | PAUSED | OFFLINE
    public List<string> Capabilities { get; set; } = new();
    public bool BrowserDetected { get; set; }
    public string? BrowserPath { get; set; }
    public bool K6Installed { get; set; }
    public bool InteractiveDesktopCapable { get; set; } = OperatingSystem.IsWindows();
    public Guid? CurrentRunId { get; set; }
    public string? CurrentStep { get; set; }
    public int CompletedJobs { get; set; }
    public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime LastHeartbeatUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ServiceHealthItem
{
    public string ComponentName { get; set; } = string.Empty;
    public string Category { get; set; } = "SERVICE"; // DATABASE | INFRA | SERVICE | FRONTEND | RUNNER
    public string Target { get; set; } = string.Empty;
    public string Status { get; set; } = "OFFLINE"; // ONLINE | DEGRADED | OFFLINE | NOT_INSTALLED
    public long LatencyMs { get; set; }
    public string Detail { get; set; } = string.Empty;
    public DateTime CheckedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class SystemHealthSnapshot
{
    public DateTime CheckedAtUtc { get; set; } = DateTime.UtcNow;
    public int OnlineCount { get; set; }
    public int OfflineCount { get; set; }
    public int TotalChecked { get; set; }
    public List<ServiceHealthItem> Items { get; set; } = new();
    public List<string> Blockers { get; set; } = new();
}

public sealed class LiveExecutionLogEntry
{
    public long SequenceId { get; set; }
    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
    public string Level { get; set; } = "INFO"; // INFO | WARN | ERROR | PASS | FAIL | BLOCKED
    public Guid? TestRunId { get; set; }
    public string WorkerId { get; set; } = "qa-control-plane";
    public string? TestCaseId { get; set; }
    public string Step { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Result { get; set; } = "INFO";
}

public sealed class LiveExecutionState
{
    public Guid? CurrentRunId { get; set; }
    public string? CurrentRunCode { get; set; }
    public string? ExecutionMode { get; set; }
    public string CurrentPhase { get; set; } = "IDLE";
    public string? ActiveWorkerId { get; set; }
    public string? ActiveRunner { get; set; }
    public string? CurrentMicroservice { get; set; }
    public string? CurrentTestCase { get; set; }
    public string? CurrentStep { get; set; }
    public int TotalPlannedCases { get; set; }
    public int CompletedCases { get; set; }
    public double ProgressPercent { get; set; }
    public long ElapsedMs { get; set; }
    public int QueuedJobs { get; set; }
    public int RunningJobs { get; set; }
    public int PassedTests { get; set; }
    public int FailedTests { get; set; }
    public int BlockedTests { get; set; }
    public int SkippedTests { get; set; }
    public int DiscoveredDefects { get; set; }
    public bool IsSchedulingPaused { get; set; }
    public bool IsEmergencyStopped { get; set; }
    public string IdleReason { get; set; } = "QUEUE_EMPTY";
    public string IdleDetail { get; set; } = "No execution jobs currently queued.";
    public DateTime? RunStartedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class OrchestratorControlState
{
    public bool IsSchedulingPaused { get; set; }
    public bool IsEmergencyStopped { get; set; }
    public bool ContinuousQaEnabled { get; set; }
    public int ContinuousIntervalMinutes { get; set; } = 30;
    public bool AutoStartSmokeExecuted { get; set; }
    public DateTime? LastContinuousRunUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class CoverageGapItem
{
    public string ComponentType { get; set; } = string.Empty;
    public string ComponentCode { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string RiskLevel { get; set; } = "MEDIUM";
    public string GapReason { get; set; } = string.Empty;
    public string SuggestedAdapter { get; set; } = string.Empty;
}

public sealed class CoverageGapReport
{
    public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;
    public int TotalServices { get; set; }
    public int TotalApis { get; set; }
    public int TotalStoredProcs { get; set; }
    public int TotalTables { get; set; }
    public int TotalRoutes { get; set; }
    public int TotalExistingTests { get; set; }
    public int TotalWorkersDiscovered { get; set; }
    public int TotalEventsDiscovered { get; set; }
    public int TotalPermissionsDiscovered { get; set; }
    public int CoveredTestCaseCount { get; set; }
    public List<CoverageGapItem> HighRiskGaps { get; set; } = new();
    public List<string> RecommendedRegressionCases { get; set; } = new();
}

public sealed class LiveEventEnvelope
{
    public string EventType { get; set; } = "log"; // log | state | worker | health | run_finished
    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
    public object? Payload { get; set; }
}
