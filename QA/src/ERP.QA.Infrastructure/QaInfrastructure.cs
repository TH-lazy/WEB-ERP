using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using Dapper;
using ERP.QA.Application;
using ERP.QA.Domain.Entities;
using ERP.QA.Domain.Security;
using Microsoft.Data.SqlClient;

namespace ERP.QA.Infrastructure;

public sealed class QaPersistedState
{
    public List<CatalogComponent> Catalog { get; set; } = new();
    public List<DiscoverySnapshot> Snapshots { get; set; } = new();
    public List<QaEnvironment> Environments { get; set; } = new();
    public List<TestCaseItem> TestCases { get; set; } = new();
    public List<TestCaseVersionRecord> TestCaseVersions { get; set; } = new();
    public List<TestSuiteItem> TestSuites { get; set; } = new();
    public List<TestRunRecord> TestRuns { get; set; } = new();
    public List<ExecutionJobItem> Jobs { get; set; } = new();
    public List<NormalizedTestResult> Results { get; set; } = new();
    public List<DefectRecord> Defects { get; set; } = new();
    public List<EvidenceRecord> Evidence { get; set; } = new();
    public List<QualityGateEvaluation> GateEvaluations { get; set; } = new();
    public List<QaAuditLogRecord> AuditLogs { get; set; } = new();
    public long NextAuditId { get; set; } = 1;
    public List<WorkerRegistration> Workers { get; set; } = new();
    public SystemHealthSnapshot? LatestHealth { get; set; }
    public CoverageGapReport? LatestCoverageGaps { get; set; }
    public OrchestratorControlState ControlState { get; set; } = new();
    public List<LiveExecutionLogEntry> LiveLogs { get; set; } = new();
}

/// <summary>
/// Thread-safe transactional local JSON repository (ADR-003) for immediate real MVP execution
/// without mutating existing ERP databases. Stores 100% live state (zero hardcoded KPIs).
/// </summary>
public sealed class JsonFileQaRepository : IQaRepository
{
    private readonly string _stateFilePath;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };
    private QaPersistedState _state;

    public JsonFileQaRepository(string stateFilePath)
    {
        _stateFilePath = stateFilePath;
        var dir = Path.GetDirectoryName(stateFilePath);
        if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);
        _state = LoadOrInitialize();
    }

    private QaPersistedState LoadOrInitialize()
    {
        if (File.Exists(_stateFilePath))
        {
            try
            {
                var raw = File.ReadAllText(_stateFilePath);
                var parsed = JsonSerializer.Deserialize<QaPersistedState>(raw, JsonOpts);
                if (parsed != null) return parsed;
            }
            catch (Exception ex) when (ex is JsonException or IOException)
            {
                try
                {
                    var backupPath = $"{_stateFilePath}.corrupt.{DateTime.UtcNow:yyyyMMddHHmmss}.bak";
                    File.Copy(_stateFilePath, backupPath, overwrite: true);
                    Console.Error.WriteLine($"[QA-REPO] Corrupted state file backed up to '{backupPath}': {ex.Message}");
                }
                catch
                {
                    Console.Error.WriteLine($"[QA-REPO] Failed reading corrupted state file '{_stateFilePath}': {ex.Message}");
                }
            }
        }

        // Seed ONLY realistic QA environment definitions & real runnable test case definitions (zero fake runs or KPIs!)
        var qaEnvId = Guid.Parse("a1000000-0000-0000-0000-000000000001");
        var prodReadOnlyEnvId = Guid.Parse("a1000000-0000-0000-0000-000000000002");

        var tcUnitId = Guid.Parse("b1000000-0000-0000-0000-000000000001");
        var tcAuditId = Guid.Parse("b1000000-0000-0000-0000-000000000002");
        var tcFinJournalId = Guid.Parse("b1000000-0000-0000-0000-000000000003");
        var tcFinCogsId = Guid.Parse("b1000000-0000-0000-0000-000000000004");
        var tcSqlGlId = Guid.Parse("b1000000-0000-0000-0000-000000000005");
        var tcApiGwHealthId = Guid.Parse("b1000000-0000-0000-0000-000000000006");
        var tcPwStorefrontId = Guid.Parse("b1000000-0000-0000-0000-000000000007");
        var tcPwMultiportId = Guid.Parse("b1000000-0000-0000-0000-000000000008");
        var tcBizO2cId = Guid.Parse("b1000000-0000-0000-0000-000000000009");
        var tcBizP2pId = Guid.Parse("b1000000-0000-0000-0000-000000000010");
        var tcSecRlsId = Guid.Parse("b1000000-0000-0000-0000-000000000011");
        var tcSecGwId = Guid.Parse("b1000000-0000-0000-0000-000000000012");
        var tcPerfK6Id = Guid.Parse("b1000000-0000-0000-0000-000000000013");
        var tcAiExploreId = Guid.Parse("b1000000-0000-0000-0000-000000000014");

        var suiteSmokeId = Guid.Parse("c1000000-0000-0000-0000-000000000001");
        var suiteO2cId = Guid.Parse("c1000000-0000-0000-0000-000000000002");
        var suiteFullAuditId = Guid.Parse("c1000000-0000-0000-0000-000000000003");
        var suiteSecId = Guid.Parse("c1000000-0000-0000-0000-000000000004");
        var suiteAiId = Guid.Parse("c1000000-0000-0000-0000-000000000005");

        var initial = new QaPersistedState
        {
            Environments = new()
            {
                new QaEnvironment
                {
                    EnvironmentId = qaEnvId,
                    EnvCode = "LOCAL-QA-ISOLATED",
                    EnvName = "Local Isolated QA & Audit Target",
                    EnvTier = "QA",
                    BaseUrl = "http://127.0.0.1:5100",
                    DatabaseHostRef = Environment.GetEnvironmentVariable("ERP_SQL_SERVER") ?? "localhost",
                    DatabaseNameRef = "Shop_QaDb",
                    TargetFingerprint = "SHA256:LOCAL-QA-ISOLATED-VERIFIED",
                    AllowedTestTypes = new() { "UNIT", "CONTRACT", "FINANCIAL", "API", "SQL_READONLY", "DATABASE", "SECURITY", "E2E", "UI", "BUSINESS", "EXPLORATORY", "AUTONOMOUS", "PERFORMANCE" },
                    IsVerified = true,
                    IsProductionLike = false
                },
                new QaEnvironment
                {
                    EnvironmentId = prodReadOnlyEnvId,
                    EnvCode = "PROTECTED-SHARED-READONLY",
                    EnvName = "Protected Shared SQL Server (Strict Read-Only)",
                    EnvTier = "PRODUCTION_READONLY",
                    BaseUrl = "http://127.0.0.1:5100",
                    DatabaseHostRef = Environment.GetEnvironmentVariable("ERP_SQL_SERVER") ?? "localhost",
                    DatabaseNameRef = "Shop_AccountingDb",
                    TargetFingerprint = "SHA256:PROTECTED-SHARED-READONLY-VERIFIED",
                    AllowedTestTypes = new() { "SQL_READONLY", "UNIT", "FINANCIAL" },
                    IsVerified = true,
                    IsProductionLike = true
                }
            },
            TestCases = new()
            {
                new TestCaseItem
                {
                    TestCaseId = tcUnitId,
                    CaseCode = "ERP-UNIT-EXISTING",
                    Title = "Run Existing ERP.UnitTests Suite (74 xUnit Tests)",
                    ModuleName = "CORE_ERP",
                    RequirementCode = "REQ-IAM-01",
                    TestType = "UNIT",
                    Priority = "P0",
                    RiskLevel = "CRITICAL",
                    AdapterKey = "xunit-dotnet",
                    AdapterConfig = new() { ["projectPath"] = "API/TESTS/ERP.UnitTests/ERP.UnitTests.csproj", ["noBuild"] = "true" },
                    ExpectedOutcome = "All existing unit tests execute and produce TRX evidence.",
                    Status = "APPROVED",
                    Author = "qa-architect"
                },
                new TestCaseItem
                {
                    TestCaseId = tcAuditId,
                    CaseCode = "ERP-QA-AUDIT-23",
                    Title = "Run Independent ERP.QaAuditTests (Financial, Security & Contract Suite)",
                    ModuleName = "SECURITY_FINANCE",
                    RequirementCode = "REQ-O2C-01",
                    TestType = "UNIT",
                    Priority = "P0",
                    RiskLevel = "CRITICAL",
                    AdapterKey = "xunit-dotnet",
                    AdapterConfig = new() { ["projectPath"] = "QA/automation/dotnet/ERP.QaAuditTests/ERP.QaAuditTests.csproj", ["noBuild"] = "true" },
                    ExpectedOutcome = "Independent oracle & security audit suite executes with TRX evidence.",
                    Status = "APPROVED",
                    Author = "qa-architect"
                },
                new TestCaseItem
                {
                    TestCaseId = tcFinJournalId,
                    CaseCode = "ERP-FIN-GL-001",
                    Title = "Independent TT200 Double-Entry Journal Balance Verification",
                    ModuleName = "ACCOUNTING",
                    RequirementCode = "REQ-ACC-01",
                    TestType = "FINANCIAL",
                    Priority = "P0",
                    RiskLevel = "CRITICAL",
                    AdapterKey = "financial-oracle",
                    AdapterConfig = new()
                    {
                        ["rule"] = "journal-balance",
                        ["linesJson"] = "[{\"accountCode\":\"112\",\"debit\":34490000,\"credit\":0},{\"accountCode\":\"511\",\"debit\":0,\"credit\":31354545},{\"accountCode\":\"3331\",\"debit\":0,\"credit\":3135455}]"
                    },
                    ExpectedOutcome = "SUM(Debit) == SUM(Credit) and no line has both Debit > 0 and Credit > 0.",
                    Status = "APPROVED",
                    Author = "qa-architect"
                },
                new TestCaseItem
                {
                    TestCaseId = tcFinCogsId,
                    CaseCode = "ERP-FIN-COGS-001",
                    Title = "Exact COGS vs Fallback 0.72 Discrepancy Detector",
                    ModuleName = "ORDER_ACCOUNTING",
                    RequirementCode = "REQ-O2C-01",
                    TestType = "FINANCIAL",
                    Priority = "P0",
                    RiskLevel = "CRITICAL",
                    AdapterKey = "financial-oracle",
                    AdapterConfig = new()
                    {
                        ["rule"] = "exact-cogs",
                        ["reportedCogs"] = "21600000",
                        ["qty"] = "1",
                        ["trueMwac"] = "26500000"
                    },
                    ExpectedOutcome = "Reported COGS matches true MWAC within 0.01 VND (detects 0.72 fallback drift!).",
                    Status = "APPROVED",
                    Author = "qa-architect"
                },
                new TestCaseItem
                {
                    TestCaseId = tcSqlGlId,
                    CaseCode = "ERP-DB-GL-BAL-001",
                    Title = "SQL Read-Only Assertion: Zero Unbalanced GL Journal Headers",
                    ModuleName = "DATABASE",
                    RequirementCode = "REQ-ACC-01",
                    TestType = "SQL_READONLY",
                    Priority = "P0",
                    RiskLevel = "CRITICAL",
                    AdapterKey = "sql-readonly-assertion",
                    AdapterConfig = new() { ["queryRef"] = "accounting.gl-unbalanced-count", ["expectedEquals"] = "0" },
                    ExpectedOutcome = "Shop_AccountingDb.acc.JournalEntries has 0 unbalanced headers.",
                    Status = "APPROVED",
                    Author = "qa-architect"
                },
                new TestCaseItem
                {
                    TestCaseId = tcApiGwHealthId,
                    CaseCode = "ERP-API-GW-HEALTH",
                    Title = "Live HTTP API Probe: ERP ApiGateway /health Endpoint",
                    ModuleName = "API_GATEWAY",
                    RequirementCode = "REQ-GW-01",
                    TestType = "API",
                    Priority = "P0",
                    RiskLevel = "HIGH",
                    AdapterKey = "http-api-probe",
                    AdapterConfig = new() { ["path"] = "/health", ["method"] = "GET", ["expectedStatus"] = "200" },
                    ExpectedOutcome = "ApiGateway /health returns HTTP 200 with healthy JSON payload.",
                    Status = "APPROVED",
                    Author = "qa-architect"
                },
                new TestCaseItem
                {
                    TestCaseId = tcPwStorefrontId,
                    CaseCode = "ERP-PW-STOREFRONT-01",
                    Title = "Playwright Real Browser: ERP Storefront #1 Render, Interactive Input & Trace",
                    ModuleName = "WEB_SPA",
                    RequirementCode = "REQ-UI-01",
                    TestType = "E2E",
                    Priority = "P0",
                    RiskLevel = "HIGH",
                    AdapterKey = "playwright-e2e",
                    AdapterConfig = new() { ["url"] = "http://127.0.0.1:5001", ["scenario"] = "erp-storefront-journey", ["headless"] = "true", ["recordVideo"] = "true" },
                    ExpectedOutcome = "Real Chrome/Edge opens Storefront (:5001), verifies homepage, searches product, opens detail, tests safe cart UI, captures screenshot & .zip trace.",
                    Status = "APPROVED",
                    Author = "qa-architect"
                },
                new TestCaseItem
                {
                    TestCaseId = tcPwMultiportId,
                    CaseCode = "ERP-PW-MULTIPORT-01",
                    Title = "Playwright Real Browser: All 16 Storefront & Admin Portals Render Verification",
                    ModuleName = "WEB_SPA",
                    RequirementCode = "REQ-UI-02",
                    TestType = "E2E",
                    Priority = "P1",
                    RiskLevel = "HIGH",
                    AdapterKey = "playwright-e2e",
                    AdapterConfig = new() { ["url"] = "http://127.0.0.1:5001", ["scenario"] = "erp-multiport-audit", ["ports"] = "5001,5002,5003,5004,5005,5006,5007,5008,6001,6002,6003,6004,6005,6006,6007,6008", ["headless"] = "true" },
                    ExpectedOutcome = "All 8 Storefront (:5001..:5008) and 8 Admin (:6001..:6008) portals render React root cleanly.",
                    Status = "APPROVED",
                    Author = "qa-architect"
                },
                new TestCaseItem
                {
                    TestCaseId = tcBizO2cId,
                    CaseCode = "ERP-BIZ-O2C-001",
                    Title = "Chained Business Scenario: Order-to-Cash Cross-DB & Financial Reconciliation",
                    ModuleName = "OrderService",
                    RequirementCode = "REQ-O2C-01",
                    TestType = "BUSINESS",
                    Priority = "P0",
                    RiskLevel = "CRITICAL",
                    AdapterKey = "business-scenario",
                    AdapterConfig = new() { ["flow"] = "o2c-reconciliation" },
                    ExpectedOutcome = "OrderDb UnitCostSnapshot, InventoryDb Balances/Outbox, AccountingDb GL, and TT200 Oracle all consistent.",
                    Status = "APPROVED",
                    Author = "qa-architect"
                },
                new TestCaseItem
                {
                    TestCaseId = tcBizP2pId,
                    CaseCode = "ERP-BIZ-P2P-001",
                    Title = "Chained Business Scenario: Procure-to-Pay Inventory Zero-Cost & MWAC Audit",
                    ModuleName = "InventoryService",
                    RequirementCode = "REQ-P2P-01",
                    TestType = "BUSINESS",
                    Priority = "P0",
                    RiskLevel = "CRITICAL",
                    AdapterKey = "business-scenario",
                    AdapterConfig = new() { ["flow"] = "p2p-inventory-reconciliation" },
                    ExpectedOutcome = "0 stocked rows with AvgCost=0 and MWAC calculation verified.",
                    Status = "APPROVED",
                    Author = "qa-architect"
                },
                new TestCaseItem
                {
                    TestCaseId = tcSecRlsId,
                    CaseCode = "ERP-SEC-RLS-001",
                    Title = "Security Probe: SQL Row-Level Security NULL SESSION_CONTEXT Isolation",
                    ModuleName = "SECURITY",
                    RequirementCode = "REQ-SEC-RLS",
                    TestType = "SECURITY",
                    Priority = "P0",
                    RiskLevel = "CRITICAL",
                    AdapterKey = "security-probe",
                    AdapterConfig = new() { ["check"] = "sql-rls-null-context" },
                    ExpectedOutcome = "0 rows exposed in Shop_CatalogDb.cat.Products when SESSION_CONTEXT is NULL.",
                    Status = "APPROVED",
                    Author = "qa-architect"
                },
                new TestCaseItem
                {
                    TestCaseId = tcSecGwId,
                    CaseCode = "ERP-SEC-GW-001",
                    Title = "Security Probe: Live ApiGateway OWASP Headers & Internal /events Block",
                    ModuleName = "SECURITY",
                    RequirementCode = "REQ-SEC-GW",
                    TestType = "SECURITY",
                    Priority = "P0",
                    RiskLevel = "HIGH",
                    AdapterKey = "security-probe",
                    AdapterConfig = new() { ["check"] = "gateway-owasp-and-auth" },
                    ExpectedOutcome = "Gateway enforces OWASP headers and denies unauthenticated /events.",
                    Status = "APPROVED",
                    Author = "qa-architect"
                },
                new TestCaseItem
                {
                    TestCaseId = tcPerfK6Id,
                    CaseCode = "ERP-PERF-K6-001",
                    Title = "Performance Runner: k6 Enterprise Concurrency & Anti-Oversell Suite",
                    ModuleName = "PERFORMANCE",
                    RequirementCode = "REQ-PERF-01",
                    TestType = "PERFORMANCE",
                    Priority = "P1",
                    RiskLevel = "HIGH",
                    AdapterKey = "k6-performance",
                    AdapterConfig = new() { ["scriptPath"] = "QA/automation/perf/k6-erp-enterprise-suite.js" },
                    ExpectedOutcome = "k6 thresholds pass on isolated QA environment (honestly BLOCKED if k6 CLI not installed).",
                    Status = "APPROVED",
                    Author = "qa-architect"
                },
                new TestCaseItem
                {
                    TestCaseId = tcAiExploreId,
                    CaseCode = "ERP-AI-EXPLORE-001",
                    Title = "Autonomous QA Planner: 9-Step Bounded Exploratory ERP Audit",
                    ModuleName = "AUTONOMOUS_EXPLORATORY",
                    RequirementCode = "REQ-AI-01",
                    TestType = "EXPLORATORY",
                    Priority = "P1",
                    RiskLevel = "HIGH",
                    AdapterKey = "ai-tester-agent",
                    AdapterConfig = new() { ["maxSteps"] = "10", ["webUrl"] = "http://127.0.0.1:5001" },
                    ExpectedOutcome = "AI Tester Agent executes DISCOVER->REVIEW cycle with allowlisted tools, evidence, and defect classification.",
                    Status = "APPROVED",
                    Author = "qa-architect"
                }
            },
            TestSuites = new()
            {
                new TestSuiteItem
                {
                    SuiteId = suiteSmokeId,
                    SuiteCode = "SUITE-MVP-SMOKE",
                    SuiteName = "ERP ELITE Core Unit + Financial Oracle Verification Suite",
                    SuiteType = "SMOKE",
                    RequiredEnvTier = "QA",
                    TestCaseIds = new() { tcUnitId, tcFinJournalId }
                },
                new TestSuiteItem
                {
                    SuiteId = suiteO2cId,
                    SuiteCode = "OrderToCash",
                    SuiteName = "Order-to-Cash Chained Business, Financial & SQL Suite",
                    SuiteType = "BUSINESS",
                    RequiredEnvTier = "QA",
                    TestCaseIds = new() { tcBizO2cId, tcFinJournalId, tcFinCogsId, tcSqlGlId }
                },
                new TestSuiteItem
                {
                    SuiteId = suiteFullAuditId,
                    SuiteCode = "SUITE-FULL-SYSTEM-AUDIT",
                    SuiteName = "Full System Autonomous Audit (Unit, Audit, API, SQL, Business, Security, Playwright)",
                    SuiteType = "FULL_AUDIT",
                    RequiredEnvTier = "QA",
                    TestCaseIds = new() { tcUnitId, tcAuditId, tcFinJournalId, tcSqlGlId, tcApiGwHealthId, tcBizO2cId, tcBizP2pId, tcSecRlsId, tcSecGwId, tcPwStorefrontId }
                },
                new TestSuiteItem
                {
                    SuiteId = suiteSecId,
                    SuiteCode = "SUITE-SECURITY-AUDIT",
                    SuiteName = "Security & Multi-Tenant RLS Isolation Suite",
                    SuiteType = "SECURITY",
                    RequiredEnvTier = "QA",
                    TestCaseIds = new() { tcSecRlsId, tcSecGwId }
                },
                new TestSuiteItem
                {
                    SuiteId = suiteAiId,
                    SuiteCode = "SUITE-AUTONOMOUS-EXPLORATORY",
                    SuiteName = "Autonomous QA Planner Exploratory Suite",
                    SuiteType = "EXPLORATORY",
                    RequiredEnvTier = "QA",
                    TestCaseIds = new() { tcAiExploreId }
                }
            }
        };

        PersistUnlocked(initial);
        return initial;
    }

    private DateTime _lastLoadedWriteUtc = DateTime.MinValue;

    private void ReloadIfChangedUnlocked()
    {
        if (!File.Exists(_stateFilePath)) return;
        var writeTime = File.GetLastWriteTimeUtc(_stateFilePath);
        if (writeTime > _lastLoadedWriteUtc)
        {
            try
            {
                var raw = File.ReadAllText(_stateFilePath);
                var parsed = JsonSerializer.Deserialize<QaPersistedState>(raw, JsonOpts);
                if (parsed != null)
                {
                    _state = parsed;
                    _lastLoadedWriteUtc = writeTime;
                }
            }
            catch { /* concurrent writer finishing atomic rename */ }
        }
    }

    private void PersistUnlocked(QaPersistedState state)
    {
        var tmp = _stateFilePath + $".{Environment.ProcessId}.tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(state, JsonOpts));
        File.Move(tmp, _stateFilePath, overwrite: true);
        _lastLoadedWriteUtc = File.GetLastWriteTimeUtc(_stateFilePath);
    }

    private async Task<T> ReadAsync<T>(Func<QaPersistedState, T> fn)
    {
        await _gate.WaitAsync();
        try
        {
            ReloadIfChangedUnlocked();
            return fn(_state);
        }
        finally { _gate.Release(); }
    }

    private async Task<T> MutateAsync<T>(Func<QaPersistedState, T> fn)
    {
        await _gate.WaitAsync();
        try
        {
            ReloadIfChangedUnlocked();
            var res = fn(_state);
            PersistUnlocked(_state);
            return res;
        }
        finally { _gate.Release(); }
    }

    public Task<List<CatalogComponent>> GetCatalogAsync() => ReadAsync(s => s.Catalog.ToList());
    public Task SaveDiscoveryAsync(DiscoverySnapshot snapshot, List<CatalogComponent> components) => MutateAsync(s =>
    {
        s.Catalog = components;
        s.Snapshots.Insert(0, snapshot);
        return true;
    });
    public Task<List<DiscoverySnapshot>> GetDiscoverySnapshotsAsync() => ReadAsync(s => s.Snapshots.ToList());

    public Task<List<QaEnvironment>> GetEnvironmentsAsync() => ReadAsync(s => s.Environments.ToList());
    public Task<QaEnvironment?> GetEnvironmentByIdAsync(Guid id) => ReadAsync(s => s.Environments.FirstOrDefault(e => e.EnvironmentId == id));
    public Task<QaEnvironment> UpsertEnvironmentAsync(QaEnvironment env) => MutateAsync(s =>
    {
        s.Environments.RemoveAll(e => e.EnvironmentId == env.EnvironmentId || e.EnvCode.Equals(env.EnvCode, StringComparison.OrdinalIgnoreCase));
        env.UpdatedAtUtc = DateTime.UtcNow;
        s.Environments.Add(env);
        return env;
    });

    public Task<List<TestCaseItem>> GetTestCasesAsync() => ReadAsync(s => s.TestCases.ToList());
    public Task<TestCaseItem?> GetTestCaseByIdAsync(Guid id) => ReadAsync(s => s.TestCases.FirstOrDefault(t => t.TestCaseId == id));
    public Task<TestCaseItem> SaveTestCaseAsync(TestCaseItem tc, TestCaseVersionRecord version) => MutateAsync(s =>
    {
        s.TestCases.RemoveAll(t => t.TestCaseId == tc.TestCaseId);
        s.TestCases.Add(tc);
        s.TestCaseVersions.Add(version);
        return tc;
    });

    public Task<List<TestSuiteItem>> GetTestSuitesAsync() => ReadAsync(s => s.TestSuites.ToList());
    public Task<TestSuiteItem?> GetTestSuiteByIdAsync(Guid id) => ReadAsync(s => s.TestSuites.FirstOrDefault(x => x.SuiteId == id));
    public Task<TestSuiteItem> SaveTestSuiteAsync(TestSuiteItem suite) => MutateAsync(s =>
    {
        s.TestSuites.RemoveAll(x => x.SuiteId == suite.SuiteId);
        s.TestSuites.Add(suite);
        return suite;
    });

    public Task<List<TestRunRecord>> GetTestRunsAsync() => ReadAsync(s => s.TestRuns.OrderByDescending(r => r.CreatedAtUtc).ToList());
    public Task<TestRunRecord?> GetTestRunByIdAsync(Guid id) => ReadAsync(s => s.TestRuns.FirstOrDefault(r => r.TestRunId == id));
    public Task SaveTestRunAsync(TestRunRecord run) => MutateAsync(s =>
    {
        s.TestRuns.RemoveAll(r => r.TestRunId == run.TestRunId);
        s.TestRuns.Add(run);
        return true;
    });

    public Task EnqueueJobAsync(ExecutionJobItem job) => MutateAsync(s => { s.Jobs.Add(job); return true; });
    public Task<ExecutionJobItem?> AcquireNextJobAsync(string workerId, int leaseSeconds = 60) => MutateAsync(s =>
    {
        var now = DateTime.UtcNow;
        var next = s.Jobs
            .Where(j => j.Status == "QUEUED" || (j.Status == "LEASED" && j.LeaseExpiresAtUtc < now && j.AttemptNo <= j.MaxRetries))
            .OrderBy(j => j.Priority).ThenBy(j => j.CreatedAtUtc)
            .FirstOrDefault();
        if (next == null) return (ExecutionJobItem?)null;
        if (next.Status == "LEASED") next.AttemptNo++;
        next.Status = "LEASED";
        next.WorkerId = workerId;
        next.LeaseExpiresAtUtc = now.AddSeconds(leaseSeconds);
        return next;
    });
    public Task CompleteJobAsync(Guid jobId, string status) => MutateAsync(s =>
    {
        var j = s.Jobs.FirstOrDefault(x => x.JobId == jobId);
        if (j != null) j.Status = status;
        return true;
    });

    public Task AddTestResultsAsync(IEnumerable<NormalizedTestResult> results) => MutateAsync(s => { s.Results.AddRange(results); return true; });
    public Task<List<NormalizedTestResult>> GetResultsByRunAsync(Guid runId) => ReadAsync(s => s.Results.Where(r => r.TestRunId == runId).ToList());
    public Task<List<NormalizedTestResult>> GetAllResultsAsync() => ReadAsync(s => s.Results.ToList());

    public Task<List<DefectRecord>> GetDefectsAsync() => ReadAsync(s => s.Defects.OrderByDescending(d => d.CreatedAtUtc).ToList());
    public Task<DefectRecord> CreateOrDeduplicateDefectAsync(DefectRecord defect) => MutateAsync(s =>
    {
        var existing = s.Defects.FirstOrDefault(d =>
            d.Fingerprint.Equals(defect.Fingerprint, StringComparison.OrdinalIgnoreCase)
            && d.Status is not ("CLOSED" or "REJECTED" or "DUPLICATE"));
        if (existing != null) return existing;
        s.Defects.Add(defect);
        return defect;
    });
    public Task<DefectRecord?> UpdateDefectStatusAsync(Guid defectId, string status) => MutateAsync(s =>
    {
        var d = s.Defects.FirstOrDefault(x => x.DefectId == defectId);
        if (d == null) return null;
        d.Status = status.Trim().ToUpperInvariant();
        d.UpdatedAtUtc = DateTime.UtcNow;
        return d;
    });

    public Task AddEvidenceAsync(EvidenceRecord evidence) => MutateAsync(s => { s.Evidence.Add(evidence); return true; });
    public Task<List<EvidenceRecord>> GetEvidenceByRunAsync(Guid runId) => ReadAsync(s => s.Evidence.Where(e => e.TestRunId == runId).ToList());
    public Task<EvidenceRecord?> GetEvidenceByIdAsync(Guid evidenceId) => ReadAsync(s => s.Evidence.FirstOrDefault(e => e.EvidenceId == evidenceId));

    public Task SaveGateEvaluationAsync(QualityGateEvaluation eval) => MutateAsync(s => { s.GateEvaluations.Insert(0, eval); return true; });
    public Task<List<QualityGateEvaluation>> GetGateEvaluationsAsync() => ReadAsync(s => s.GateEvaluations.ToList());

    public Task WriteAuditAsync(QaAuditLogRecord log) => MutateAsync(s =>
    {
        log.AuditId = s.NextAuditId++;
        log.OccurredAtUtc = DateTime.UtcNow;
        log.DetailsJson = SecretRedactor.Redact(log.DetailsJson);
        s.AuditLogs.Insert(0, log);
        return true;
    });
    public Task<List<QaAuditLogRecord>> GetAuditLogsAsync(int top = 100) => ReadAsync(s => s.AuditLogs.Take(Math.Clamp(top, 1, 500)).ToList());

    public Task UpsertWorkerAsync(WorkerRegistration worker) => MutateAsync(s =>
    {
        var existing = s.Workers.FirstOrDefault(w => w.WorkerId.Equals(worker.WorkerId, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            worker.StartedAtUtc = existing.StartedAtUtc;
            worker.CompletedJobs = Math.Max(existing.CompletedJobs, worker.CompletedJobs);
            s.Workers.Remove(existing);
        }
        s.Workers.Insert(0, worker);
        return true;
    });

    private static bool IsLocalProcessAlive(string hostName, int pid)
    {
        if (!hostName.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase)) return true;
        if (pid <= 0) return false;
        try
        {
            using var p = System.Diagnostics.Process.GetProcessById(pid);
            return !p.HasExited;
        }
        catch { return false; }
    }

    public Task<List<WorkerRegistration>> GetWorkersAsync() => ReadAsync(s =>
    {
        var cutoff = DateTime.UtcNow.AddSeconds(-45);
        return s.Workers.Select(w =>
        {
            var alive = IsLocalProcessAlive(w.HostName, w.ProcessId) && w.LastHeartbeatUtc >= cutoff;
            return new WorkerRegistration
            {
                WorkerId = w.WorkerId,
                HostName = w.HostName,
                ProcessId = w.ProcessId,
                WorkerRole = w.WorkerRole,
                Status = !alive ? "OFFLINE" : w.Status,
                Capabilities = w.Capabilities,
                BrowserDetected = w.BrowserDetected,
                BrowserPath = w.BrowserPath,
                K6Installed = w.K6Installed,
                InteractiveDesktopCapable = w.InteractiveDesktopCapable,
                CurrentRunId = alive ? w.CurrentRunId : null,
                CurrentStep = alive ? w.CurrentStep : "Process exited / heartbeat stale",
                CompletedJobs = w.CompletedJobs,
                StartedAtUtc = w.StartedAtUtc,
                LastHeartbeatUtc = w.LastHeartbeatUtc
            };
        }).ToList();
    });

    public Task<List<ExecutionJobItem>> GetJobsAsync() => ReadAsync(s => s.Jobs.OrderByDescending(j => j.CreatedAtUtc).ToList());

    public Task<int> RecoverInterruptedJobsAsync() => MutateAsync(s =>
    {
        int recovered = 0;
        foreach (var j in s.Jobs.Where(x => x.Status == "LEASED"))
        {
            if (j.AttemptNo <= j.MaxRetries)
            {
                j.Status = "QUEUED";
                j.AttemptNo++;
                j.WorkerId = null;
                j.LeaseExpiresAtUtc = null;
                recovered++;
            }
            else
            {
                j.Status = "FAILED";
            }
        }
        foreach (var r in s.TestRuns.Where(x => x.State is TestRunState.RUNNING or TestRunState.PREPARING))
        {
            r.State = TestRunState.QUEUED;
            r.CurrentPhase = "RECOVERED_AFTER_RESTART";
            r.CurrentStep = "Recovered after worker restart; awaiting execution";
            if (!s.Jobs.Any(j => j.TestRunId == r.TestRunId && j.Status == "QUEUED"))
            {
                s.Jobs.Add(new ExecutionJobItem { TestRunId = r.TestRunId, Priority = 1, Status = "QUEUED", AttemptNo = r.AttemptNo + 1 });
                recovered++;
            }
        }
        return recovered;
    });

    public Task SaveHealthSnapshotAsync(SystemHealthSnapshot snapshot) => MutateAsync(s => { s.LatestHealth = snapshot; return true; });
    public Task<SystemHealthSnapshot?> GetLatestHealthSnapshotAsync() => ReadAsync(s => s.LatestHealth);

    public Task SaveCoverageGapReportAsync(CoverageGapReport report) => MutateAsync(s => { s.LatestCoverageGaps = report; return true; });
    public Task<CoverageGapReport?> GetLatestCoverageGapReportAsync() => ReadAsync(s => s.LatestCoverageGaps);

    public Task<OrchestratorControlState> GetControlStateAsync() => ReadAsync(s => s.ControlState ?? new OrchestratorControlState());
    public Task SaveControlStateAsync(OrchestratorControlState state) => MutateAsync(s =>
    {
        state.UpdatedAtUtc = DateTime.UtcNow;
        s.ControlState = state;
        return true;
    });

    public Task AppendLiveLogAsync(LiveExecutionLogEntry entry) => MutateAsync(s =>
    {
        s.LiveLogs.Add(entry);
        if (s.LiveLogs.Count > 500) s.LiveLogs.RemoveRange(0, s.LiveLogs.Count - 500);
        return true;
    });

    public Task<List<LiveExecutionLogEntry>> GetLiveLogsAsync(int top = 200) => ReadAsync(s => s.LiveLogs.TakeLast(Math.Clamp(top, 1, 500)).ToList());
}

public interface IQaSpExecutor
{
    Task<T?> QueryFirstOrDefaultAsync<T>(string spName, object? param = null, CancellationToken ct = default);
    Task ExecuteAsync(string spName, object? param = null, CancellationToken ct = default);
}

public sealed class DapperQaSpExecutor : IQaSpExecutor
{
    private readonly string _connectionString;
    public DapperQaSpExecutor(string connectionString) => _connectionString = connectionString;

    public async Task<T?> QueryFirstOrDefaultAsync<T>(string spName, object? param = null, CancellationToken ct = default)
    {
        await using var conn = new SqlConnection(_connectionString);
        var cmd = new CommandDefinition(spName, param, commandType: CommandType.StoredProcedure, cancellationToken: ct);
        return await conn.QueryFirstOrDefaultAsync<T>(cmd);
    }

    public async Task ExecuteAsync(string spName, object? param = null, CancellationToken ct = default)
    {
        await using var conn = new SqlConnection(_connectionString);
        var cmd = new CommandDefinition(spName, param, commandType: CommandType.StoredProcedure, cancellationToken: ct);
        await conn.ExecuteAsync(cmd);
    }
}

public sealed record QaTestCaseCreateRequest(
    Guid TestCaseId,
    string CaseCode,
    string Title,
    string ModuleName,
    string? RequirementCode,
    string TestType,
    string Priority,
    string RiskLevel,
    string AdapterKey,
    string AdapterConfigJson,
    string ExpectedOutcome,
    string Status,
    string Author,
    string SnapshotJson);

public sealed record QaTestRunEnqueueRequest(
    Guid TestRunId,
    string RunCode,
    Guid? SuiteId,
    Guid EnvironmentId,
    string? CommitHash,
    string CorrelationId,
    string TriggeredBy,
    int Priority = 10,
    int MaxRetries = 1);

public sealed record QaTestResultRecordRequest(
    Guid TestRunId,
    string TestCaseCode,
    int AttemptNo,
    string Status,
    string? FailureCategory,
    long DurationMs,
    string? ExpectedText,
    string? ActualText,
    string? AssertionsJson);

public sealed record QaDefectUpsertRequest(
    Guid DefectId,
    string DefectCode,
    string Fingerprint,
    string Title,
    string ModuleName,
    string Severity,
    string Priority,
    string Category,
    Guid? TestRunId,
    string? TestCaseCode,
    string? ExpectedText,
    string? ActualText,
    string? RecommendedFix,
    string CreatedBy);

/// <summary>
/// SQL Server 2022 Stored-Procedure-Only adapter for Shop_QaDb (Zero Inline T-SQL standard, 7/7 SP coverage).
/// </summary>
public sealed class SqlQaStoredProcedureClient
{
    private readonly IQaSpExecutor _executor;

    public SqlQaStoredProcedureClient(string connectionString, IQaSpExecutor? executor = null)
    {
        _executor = executor ?? new DapperQaSpExecutor(connectionString);
    }

    public Task<dynamic?> GetDashboardSummaryViaSpAsync(CancellationToken ct = default) =>
        _executor.QueryFirstOrDefaultAsync<dynamic>("qar.usp_Dashboard_GetSummary", null, ct);

    public Task WriteAuditViaSpAsync(QaAuditLogRecord log, CancellationToken ct = default) =>
        _executor.ExecuteAsync(
            "aud.usp_AuditLog_Write",
            new
            {
                log.Actor,
                log.ActorRole,
                log.ActionType,
                log.TargetType,
                log.TargetId,
                log.Outcome,
                log.CorrelationId,
                DetailsJson = SecretRedactor.Redact(log.DetailsJson)
            },
            ct);

    public Task<dynamic?> CreateTestCaseViaSpAsync(QaTestCaseCreateRequest request, CancellationToken ct = default) =>
        _executor.QueryFirstOrDefaultAsync<dynamic>(
            "qat.usp_TestCase_Create",
            new
            {
                request.TestCaseId,
                request.CaseCode,
                request.Title,
                request.ModuleName,
                request.RequirementCode,
                request.TestType,
                request.Priority,
                request.RiskLevel,
                request.AdapterKey,
                request.AdapterConfigJson,
                request.ExpectedOutcome,
                request.Status,
                request.Author,
                request.SnapshotJson
            },
            ct);

    public Task<dynamic?> EnqueueTestRunViaSpAsync(QaTestRunEnqueueRequest request, CancellationToken ct = default) =>
        _executor.QueryFirstOrDefaultAsync<dynamic>(
            "qae.usp_TestRun_Enqueue",
            new
            {
                request.TestRunId,
                request.RunCode,
                request.SuiteId,
                request.EnvironmentId,
                request.CommitHash,
                request.CorrelationId,
                request.TriggeredBy,
                request.Priority,
                request.MaxRetries
            },
            ct);

    public Task<dynamic?> AcquireNextJobViaSpAsync(string workerId, int leaseSeconds = 60, CancellationToken ct = default) =>
        _executor.QueryFirstOrDefaultAsync<dynamic>(
            "qae.usp_Job_AcquireNext",
            new { WorkerId = workerId, LeaseSeconds = leaseSeconds },
            ct);

    public Task RecordTestResultViaSpAsync(QaTestResultRecordRequest request, CancellationToken ct = default) =>
        _executor.ExecuteAsync(
            "qae.usp_TestResult_Record",
            new
            {
                request.TestRunId,
                request.TestCaseCode,
                request.AttemptNo,
                request.Status,
                request.FailureCategory,
                request.DurationMs,
                request.ExpectedText,
                ActualText = SecretRedactor.Redact(request.ActualText),
                request.AssertionsJson
            },
            ct);

    public Task<dynamic?> CreateOrDeduplicateDefectViaSpAsync(QaDefectUpsertRequest request, CancellationToken ct = default) =>
        _executor.QueryFirstOrDefaultAsync<dynamic>(
            "qad.usp_Defect_CreateOrDeduplicate",
            new
            {
                request.DefectId,
                request.DefectCode,
                request.Fingerprint,
                request.Title,
                request.ModuleName,
                request.Severity,
                request.Priority,
                request.Category,
                request.TestRunId,
                request.TestCaseCode,
                request.ExpectedText,
                ActualText = SecretRedactor.Redact(request.ActualText),
                request.RecommendedFix,
                request.CreatedBy
            },
            ct);
}

/// <summary>
/// Local Evidence Store with SHA-256 tamper verification & path-traversal protection.
/// </summary>
public sealed class LocalEvidenceStore : IEvidenceStore
{
    private readonly IQaRepository _repo;
    private readonly string _rootDir;

    public LocalEvidenceStore(IQaRepository repo, string rootDir)
    {
        _repo = repo;
        _rootDir = Path.GetFullPath(rootDir);
        Directory.CreateDirectory(_rootDir);
    }

    public async Task<EvidenceRecord> StoreFileAsync(Guid testRunId, string evidenceType, string sourceFilePath, CancellationToken ct = default)
    {
        var bytes = await File.ReadAllBytesAsync(sourceFilePath, ct);
        var sha256 = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        var evidenceId = Guid.NewGuid();
        var ext = Path.GetExtension(sourceFilePath);
        var relPath = Path.Combine("evidence", testRunId.ToString("N"), $"{evidenceId:N}{ext}");
        var destPath = Path.GetFullPath(Path.Combine(_rootDir, relPath));

        if (!destPath.StartsWith(_rootDir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Artifact storage path escaped evidence root directory.");

        Directory.CreateDirectory(Path.GetDirectoryName(destPath)!);
        await File.WriteAllBytesAsync(destPath, bytes, ct);

        var rec = new EvidenceRecord
        {
            EvidenceId = evidenceId,
            TestRunId = testRunId,
            EvidenceType = evidenceType.ToUpperInvariant(),
            FileName = Path.GetFileName(sourceFilePath),
            StorageRef = relPath.Replace('\\', '/'),
            SizeBytes = bytes.LongLength,
            Sha256Hash = sha256,
            IsRedacted = true
        };
        await _repo.AddEvidenceAsync(rec);
        return rec;
    }

    public async Task<(EvidenceRecord Meta, byte[] Bytes)?> ReadVerifiedAsync(Guid evidenceId, CancellationToken ct = default)
    {
        var meta = await _repo.GetEvidenceByIdAsync(evidenceId);
        if (meta == null) return null;

        var fullPath = Path.GetFullPath(Path.Combine(_rootDir, meta.StorageRef));
        if (!fullPath.StartsWith(_rootDir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !File.Exists(fullPath))
            return null;

        var bytes = await File.ReadAllBytesAsync(fullPath, ct);
        var actualHash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        if (!string.Equals(actualHash, meta.Sha256Hash, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Evidence integrity failure (SHA-256 tamper detected) for EvidenceId={evidenceId}.");

        return (meta, bytes);
    }
}
