namespace ERP.QA.Domain.Entities;

public enum ValidationCategory
{
    V01_HTTP,
    V02_SCHEMA,
    V03_INPUT,
    V04_BUSINESS_RULE,
    V05_DATABASE,
    V06_TRANSACTION,
    V07_STATE_TRANSITION,
    V08_FINANCIAL,
    V09_INVENTORY,
    V10_SECURITY,
    V11_TENANT_ISOLATION,
    V12_EVENT,
    V13_CACHE,
    V14_UI,
    V15_AUDIT,
    V16_PERFORMANCE
}

public enum AssertionOperator
{
    Equals,
    NotEquals,
    GreaterThan,
    GreaterThanOrEqual,
    LessThan,
    LessThanOrEqual,
    Between,
    Contains,
    NotContains,
    IsNull,
    NotNull,
    IsEmpty,
    NotEmpty,
    MatchesRegex,
    JsonPathEquals,
    SchemaValid,
    RowCount,
    Exists,
    NotExists,
    NoDuplicate,
    NoOrphan,
    SumEquals,
    SetEquals,
    BeforeAfterDelta,
    WithinTolerance,
    EventuallyEquals,
    StateTransitionValid,
    EventOccurred,
    EventEffectOnce,
    FinancialBalance,
    InventoryConservation,
    TenantIsolation,
    NoUnexpectedSideEffects
}

public enum BusinessRuleOrigin
{
    DOCUMENTED_RULE,
    CODE_DERIVED_RULE,
    DATABASE_CONSTRAINT,
    INFERRED_RULE,
    APPROVED_BUSINESS_RULE
}

public enum DefectClassificationType
{
    PRODUCT_BUG,
    TEST_BUG,
    INFRASTRUCTURE_ERROR,
    REQUIREMENT_CONFLICT,
    REQUIREMENT_GAP,
    TEST_DATA_ERROR,
    FLAKY_TEST,
    INSUFFICIENT_EVIDENCE
}

public sealed class AssertionSpec
{
    public ValidationCategory ValidationCategory { get; set; } = ValidationCategory.V01_HTTP;
    public string Target { get; set; } = string.Empty;
    public AssertionOperator Operator { get; set; } = AssertionOperator.Equals;
    public string? ExpectedValue { get; set; }
    public string? SecondaryExpectedValue { get; set; } // e.g., upper bound for Between or tolerance for WithinTolerance
    public bool IsMandatory { get; set; } = true;
}

public sealed class DetailedAssertionResult
{
    public Guid AssertionId { get; set; } = Guid.NewGuid();
    public Guid TestRunId { get; set; }
    public string TestCaseId { get; set; } = string.Empty;
    public ValidationCategory ValidationCategory { get; set; }
    public string Target { get; set; } = string.Empty;
    public AssertionOperator Operator { get; set; }
    public string ExpectedValue { get; set; } = string.Empty;
    public string ActualValue { get; set; } = string.Empty;
    public TestResultStatus Status { get; set; } = TestResultStatus.NOT_RUN;
    public bool IsMandatory { get; set; } = true;
    public long DurationMs { get; set; }
    public string? EvidenceReference { get; set; }
    public string? FailureMessage { get; set; }
    public DateTime EvaluatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class ValidationPayloadItem
{
    public string PayloadCode { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string TargetLayer { get; set; } = "API"; // UI | API | DOMAIN | DATABASE
    public string Description { get; set; } = string.Empty;
    public string SampleValue { get; set; } = string.Empty;
    public string ExpectedRejectionBehavior { get; set; } = "HTTP 400 / Validation Failure";
}

public sealed class BoundaryValueSet
{
    public string FieldName { get; set; } = string.Empty;
    public string DataType { get; set; } = "decimal";
    public string MinMinusOne { get; set; } = string.Empty;
    public string Min { get; set; } = string.Empty;
    public string MinPlusOne { get; set; } = string.Empty;
    public string MaxMinusOne { get; set; } = string.Empty;
    public string Max { get; set; } = string.Empty;
    public string MaxPlusOne { get; set; } = string.Empty;
    public string StepUsed { get; set; } = "1";
}

public sealed class BusinessRuleRecord
{
    public string RuleCode { get; set; } = string.Empty;
    public string Module { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Formula { get; set; } = string.Empty;
    public string Preconditions { get; set; } = string.Empty;
    public string Conditions { get; set; } = string.Empty;
    public string ExpectedBehavior { get; set; } = string.Empty;
    public string Exceptions { get; set; } = string.Empty;
    public string RequirementReference { get; set; } = string.Empty;
    public string Severity { get; set; } = "S1_CRITICAL";
    public string Version { get; set; } = "1.0";
    public string EffectiveDate { get; set; } = "2026-11-29";
    public BusinessRuleOrigin Origin { get; set; } = BusinessRuleOrigin.APPROVED_BUSINESS_RULE;
    public string ApprovalStatus { get; set; } = "APPROVED"; // APPROVED | NEEDS_REVIEW | CONFLICT
    public bool HasRequirementConflict { get; set; }
    public string? ConflictDetail { get; set; }
    public List<string> RelatedTestCases { get; set; } = new();
}

public sealed class StateTransitionRule
{
    public string FromState { get; set; } = string.Empty;
    public string TriggerAction { get; set; } = string.Empty;
    public string ToState { get; set; } = string.Empty;
    public bool IsAllowed { get; set; }
    public string TestType { get; set; } = "VALID_TRANSITION"; // VALID_TRANSITION | INVALID_TRANSITION | REPEATED | CONCURRENT | STALE_ROWVERSION | COMPENSATION
    public string ExpectedOutcome { get; set; } = string.Empty;
}

public sealed class StateMachineModel
{
    public string EntityName { get; set; } = string.Empty;
    public string Module { get; set; } = string.Empty;
    public string SourceOfTruth { get; set; } = string.Empty;
    public List<string> States { get; set; } = new();
    public List<StateTransitionRule> Transitions { get; set; } = new();
    public List<string> KnownStateDefects { get; set; } = new();
}

public sealed class GeneratedTestCaseCandidate
{
    public Guid CandidateId { get; set; } = Guid.NewGuid();
    public string CaseCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string ModuleName { get; set; } = string.Empty;
    public string EndpointOrTarget { get; set; } = string.Empty;
    public string HttpMethod { get; set; } = "GET";
    public string DesignTechnique { get; set; } = "POSITIVE"; // POSITIVE | NEGATIVE | BOUNDARY | EQUIVALENCE | DECISION_TABLE | STATE_TRANSITION | CRUD | INVALID_REF | DUPLICATE | AUTHORIZATION | TENANT_ISOLATION | CONCURRENCY | IDEMPOTENCY | FINANCIAL | INTEGRATION | ERROR_RECOVERY
    public List<ValidationCategory> ValidationCategories { get; set; } = new();
    public string Priority { get; set; } = "P1";
    public string RiskLevel { get; set; } = "HIGH";
    public string Preconditions { get; set; } = string.Empty;
    public string InputPayloadJson { get; set; } = "{}";
    public List<string> TestSteps { get; set; } = new();
    public string ExpectedOutcome { get; set; } = string.Empty;
    public List<AssertionSpec> Assertions { get; set; } = new();
    public string ApprovalStatus { get; set; } = "APPROVED"; // APPROVED | NEEDS_REVIEW
    public string RequirementReference { get; set; } = string.Empty;
    public List<string> BusinessRuleCodes { get; set; } = new();
    public string AdapterKey { get; set; } = "http-api-probe";
    public Dictionary<string, string> AdapterConfig { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class ReconciliationCheckItem
{
    public string CheckCode { get; set; } = string.Empty;
    public string Domain { get; set; } = string.Empty; // SQL_DELTA | CROSS_DB | FINANCIAL | INVENTORY | EVENT | AUDIT
    public string Target { get; set; } = string.Empty;
    public string BeforeValue { get; set; } = string.Empty;
    public string AfterValue { get; set; } = string.Empty;
    public string ExpectedDeltaOrInvariant { get; set; } = string.Empty;
    public string ActualDeltaOrValue { get; set; } = string.Empty;
    public bool Passed { get; set; }
    public string Detail { get; set; } = string.Empty;
}

public sealed class ReconciliationReport
{
    public Guid ReconciliationId { get; set; } = Guid.NewGuid();
    public Guid? TestRunId { get; set; }
    public string Scope { get; set; } = "CROSS_DB_READONLY_AUDIT";
    public DateTime ExecutedAtUtc { get; set; } = DateTime.UtcNow;
    public long DurationMs { get; set; }
    public bool EventualConsistencyPolled { get; set; }
    public int PollAttempts { get; set; }
    public bool Passed { get; set; }
    public List<ReconciliationCheckItem> Items { get; set; } = new();
    public List<string> Discrepancies { get; set; } = new();
}

public sealed class CoverageDimensionMetric
{
    public string Dimension { get; set; } = string.Empty;
    public int Denominator { get; set; }
    public int Planned { get; set; }
    public int Implemented { get; set; }
    public int Executed { get; set; }
    public int Passed { get; set; }
    public int Failed { get; set; }
    public int Blocked { get; set; }
    public int NotRun { get; set; }
    public double? ImplementedCoveragePercent { get; set; }
    public double? ExecutedCoveragePercent { get; set; }
    public string Notes { get; set; } = string.Empty;
}

public sealed class IntelligentCoverageReport
{
    public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;
    public List<CoverageDimensionMetric> Dimensions { get; set; } = new();
    public List<string> ApisMissingNegativeTests { get; set; } = new();
    public List<string> ApisHappyPathOnly { get; set; } = new();
    public List<string> UncoveredBusinessRules { get; set; } = new();
    public int TotalGeneratedCandidates { get; set; }
}

public sealed class RegressionTestCandidate
{
    public string CandidateCode { get; set; } = string.Empty;
    public string LinkedBugId { get; set; } = string.Empty;
    public string LinkedRuleCode { get; set; } = string.Empty;
    public string Module { get; set; } = string.Empty;
    public string Severity { get; set; } = "S1_CRITICAL";
    public string Title { get; set; } = string.Empty;
    public string ExpectedBehavior { get; set; } = string.Empty;
    public string VerificationCommandOrAdapter { get; set; } = string.Empty;
    public DefectClassificationType Classification { get; set; } = DefectClassificationType.PRODUCT_BUG;
    public bool IsExecutableNow { get; set; }
    public string? BlockerReason { get; set; }
}
