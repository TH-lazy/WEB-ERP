namespace ERP.QA.Domain.Entities;

public enum TestRunState
{
    CREATED,
    QUEUED,
    PREPARING,
    RUNNING,
    FINALIZING,
    COMPLETED,
    CANCELLED,
    TIMED_OUT,
    INFRASTRUCTURE_ERROR,
    INTERRUPTED
}

public enum TestResultStatus
{
    PASS,
    FAIL,
    BLOCKED,
    SKIPPED,
    NOT_RUN,
    NOT_APPLICABLE,
    ERROR
}

public enum FailureCategory
{
    NONE,
    ASSERTION_FAILURE,
    BUSINESS_RULE_FAILURE,
    DATA_INTEGRITY_FAILURE,
    SECURITY_FAILURE,
    PERFORMANCE_FAILURE,
    CONTRACT_FAILURE,
    UI_FAILURE,
    INFRASTRUCTURE_ERROR,
    TEST_CONFIGURATION_ERROR,
    TEST_DATA_ERROR,
    TIMEOUT,
    UNKNOWN
}

public enum QualityGateVerdict
{
    GO,
    CONDITIONAL_GO,
    NO_GO,
    INSUFFICIENT_EVIDENCE
}

public sealed class CatalogComponent
{
    public Guid ComponentId { get; set; } = Guid.NewGuid();
    public string ComponentCode { get; set; } = string.Empty;
    public string ComponentType { get; set; } = "SERVICE"; // SERVICE | API | DATABASE | STORED_PROC | ROUTE | WORKER
    public string ServiceName { get; set; } = string.Empty;
    public string SourcePath { get; set; } = string.Empty;
    public string RiskLevel { get; set; } = "MEDIUM";
    public string? VersionTag { get; set; }
    public DateTime LastDiscoveredAtUtc { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;
}

public sealed class DiscoverySnapshot
{
    public Guid SnapshotId { get; set; } = Guid.NewGuid();
    public string CommitHash { get; set; } = "workspace-local";
    public int ServiceCount { get; set; }
    public int EndpointCount { get; set; }
    public int DatabaseCount { get; set; }
    public int StoredProcCount { get; set; }
    public int FrontendRouteCount { get; set; }
    public List<string> AddedComponents { get; set; } = new();
    public List<string> RemovedComponents { get; set; } = new();
    public DateTime DiscoveredAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class RequirementItem
{
    public Guid RequirementId { get; set; } = Guid.NewGuid();
    public string ReqCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public string Priority { get; set; } = "P1";
    public string RiskLevel { get; set; } = "HIGH";
    public string CoverageStatus { get; set; } = "NOT_COVERED";
    public string? AcceptanceCriteria { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class QaEnvironment
{
    public Guid EnvironmentId { get; set; } = Guid.NewGuid();
    public string EnvCode { get; set; } = string.Empty;
    public string EnvName { get; set; } = string.Empty;
    public string EnvTier { get; set; } = "QA"; // LOCAL | DEVELOPMENT | QA | TEST | STAGING | PRODUCTION_READONLY
    public string BaseUrl { get; set; } = string.Empty;
    public string? DatabaseHostRef { get; set; }
    public string? DatabaseNameRef { get; set; }
    public string TargetFingerprint { get; set; } = string.Empty;
    public List<string> AllowedTestTypes { get; set; } = new();
    public bool IsVerified { get; set; }
    public bool IsProductionLike { get; set; }
    public int MaxConcurrentRuns { get; set; } = 2;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class TestCaseItem
{
    public Guid TestCaseId { get; set; } = Guid.NewGuid();
    public string CaseCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public string? RequirementCode { get; set; }
    public string TestType { get; set; } = "UNIT"; // UNIT | API | DATABASE | FINANCIAL | SECURITY | E2E | BUSINESS | PERFORMANCE | CHAOS
    public string Priority { get; set; } = "P1";
    public string RiskLevel { get; set; } = "HIGH";
    public string AdapterKey { get; set; } = "xunit-dotnet";
    public Dictionary<string, string> AdapterConfig { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public string ExpectedOutcome { get; set; } = string.Empty;
    public string Status { get; set; } = "APPROVED"; // DRAFT | APPROVED | ARCHIVED
    public int CurrentVersion { get; set; } = 1;
    public string Author { get; set; } = "qa-architect";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class TestCaseVersionRecord
{
    public Guid VersionId { get; set; } = Guid.NewGuid();
    public Guid TestCaseId { get; set; }
    public int VersionNo { get; set; }
    public string SnapshotJson { get; set; } = "{}";
    public string CreatedBy { get; set; } = "qa-architect";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class TestSuiteItem
{
    public Guid SuiteId { get; set; } = Guid.NewGuid();
    public string SuiteCode { get; set; } = string.Empty;
    public string SuiteName { get; set; } = string.Empty;
    public string SuiteType { get; set; } = "REGRESSION";
    public string RequiredEnvTier { get; set; } = "QA";
    public bool IsParallel { get; set; }
    public List<Guid> TestCaseIds { get; set; } = new();
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class TestAssertionResult
{
    public string Name { get; set; } = string.Empty;
    public bool Passed { get; set; }
    public string Expected { get; set; } = string.Empty;
    public string Actual { get; set; } = string.Empty;
}

public sealed class NormalizedTestResult
{
    public Guid ResultId { get; set; } = Guid.NewGuid();
    public string TestCaseCode { get; set; } = string.Empty;
    public string TestCaseTitle { get; set; } = string.Empty;
    public Guid TestRunId { get; set; }
    public int Attempt { get; set; } = 1;
    public TestResultStatus Status { get; set; } = TestResultStatus.NOT_RUN;
    public long DurationMs { get; set; }
    public string Expected { get; set; } = string.Empty;
    public string Actual { get; set; } = string.Empty;
    public FailureCategory FailureCategory { get; set; } = FailureCategory.NONE;
    public string EnvironmentCode { get; set; } = string.Empty;
    public string CommitHash { get; set; } = string.Empty;
    public string CorrelationId { get; set; } = string.Empty;
    public bool IsFlaky { get; set; }
    public List<Guid> EvidenceIds { get; set; } = new();
    public List<TestAssertionResult> Assertions { get; set; } = new();
    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class TestRunRecord
{
    public Guid TestRunId { get; set; } = Guid.NewGuid();
    public string RunCode { get; set; } = string.Empty;
    public Guid? SuiteId { get; set; }
    public List<Guid> TestCaseIds { get; set; } = new();
    public Guid EnvironmentId { get; set; }
    public string EnvironmentCode { get; set; } = string.Empty;
    public TestRunState State { get; set; } = TestRunState.CREATED;
    public string CommitHash { get; set; } = "workspace-local";
    public string CorrelationId { get; set; } = string.Empty;
    public string TriggeredBy { get; set; } = string.Empty;
    public int AttemptNo { get; set; } = 1;
    public int TotalCases { get; set; }
    public int PassedCount { get; set; }
    public int FailedCount { get; set; }
    public int BlockedCount { get; set; }
    public int SkippedCount { get; set; }
    public int ErrorCount { get; set; }
    public long DurationMs { get; set; }
    public string? ErrorMessage { get; set; }
    public string ExecutionMode { get; set; } = "MANUAL";
    public string CurrentPhase { get; set; } = "CREATED";
    public string? ModuleFilter { get; set; }
    public string? WorkerId { get; set; }
    public double ProgressPercent { get; set; }
    public string? CurrentStep { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? FinishedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ExecutionJobItem
{
    public Guid JobId { get; set; } = Guid.NewGuid();
    public Guid TestRunId { get; set; }
    public int Priority { get; set; } = 10;
    public string Status { get; set; } = "QUEUED"; // QUEUED | LEASED | COMPLETED | FAILED | CANCELLED
    public int AttemptNo { get; set; } = 1;
    public int MaxRetries { get; set; } = 1;
    public string? WorkerId { get; set; }
    public DateTime? LeaseExpiresAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class DefectRecord
{
    public Guid DefectId { get; set; } = Guid.NewGuid();
    public string DefectCode { get; set; } = string.Empty;
    public string Fingerprint { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public string Severity { get; set; } = "S1_CRITICAL"; // S0_BLOCKER|S1_CRITICAL|S2_MAJOR|S3_MINOR|S4_TRIVIAL
    public string Priority { get; set; } = "P0";          // P0|P1|P2|P3
    public string Status { get; set; } = "NEW";
    public string Category { get; set; } = "PRODUCT_BUG"; // PRODUCT_BUG|TEST_BUG|INFRA_ERROR|REQUIREMENT_GAP
    public Guid? TestRunId { get; set; }
    public string? TestCaseCode { get; set; }
    public string ExpectedText { get; set; } = string.Empty;
    public string ActualText { get; set; } = string.Empty;
    public string? RecommendedFix { get; set; }
    public List<Guid> EvidenceIds { get; set; } = new();
    public string CreatedBy { get; set; } = "qa-platform";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class EvidenceRecord
{
    public Guid EvidenceId { get; set; } = Guid.NewGuid();
    public Guid TestRunId { get; set; }
    public string EvidenceType { get; set; } = "JSON";
    public string FileName { get; set; } = string.Empty;
    public string StorageRef { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string Sha256Hash { get; set; } = string.Empty;
    public bool IsRedacted { get; set; } = true;
    public DateTime RetentionUntilUtc { get; set; } = DateTime.UtcNow.AddDays(90);
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class QualityGateRuleOutcome
{
    public string RuleCode { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool Passed { get; set; }
    public bool IsNonWaivable { get; set; }
    public string Detail { get; set; } = string.Empty;
}

public sealed class QualityGateEvaluation
{
    public Guid GateResultId { get; set; } = Guid.NewGuid();
    public string PolicyCode { get; set; } = "QGP-v1.0";
    public string ReleaseTag { get; set; } = "V6.2-PREPROD";
    public QualityGateVerdict Verdict { get; set; } = QualityGateVerdict.NO_GO;
    public double? ExecutionPassRatePercent { get; set; }
    public int OpenBlockerCount { get; set; }
    public int OpenCriticalCount { get; set; }
    public int CriticalTestsNotRunOrBlocked { get; set; }
    public List<QualityGateRuleOutcome> Rules { get; set; } = new();
    public string EvaluatedBy { get; set; } = string.Empty;
    public DateTime EvaluatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class QaAuditLogRecord
{
    public long AuditId { get; set; }
    public string Actor { get; set; } = string.Empty;
    public string ActorRole { get; set; } = string.Empty;
    public string ActionType { get; set; } = string.Empty;
    public string TargetType { get; set; } = string.Empty;
    public string TargetId { get; set; } = string.Empty;
    public string Outcome { get; set; } = "SUCCESS";
    public string? CorrelationId { get; set; }
    public string? DetailsJson { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}
