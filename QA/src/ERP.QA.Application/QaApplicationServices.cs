using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ERP.QA.Contracts;
using ERP.QA.Domain.Entities;
using ERP.QA.Domain.Security;
using ERP.QA.Domain.Services;
using ERP.QA.RunnerAdapters;

namespace ERP.QA.Application;

public interface IQaRepository
{
    Task<List<CatalogComponent>> GetCatalogAsync();
    Task SaveDiscoveryAsync(DiscoverySnapshot snapshot, List<CatalogComponent> components);
    Task<List<DiscoverySnapshot>> GetDiscoverySnapshotsAsync();

    Task<List<QaEnvironment>> GetEnvironmentsAsync();
    Task<QaEnvironment?> GetEnvironmentByIdAsync(Guid id);
    Task<QaEnvironment> UpsertEnvironmentAsync(QaEnvironment env);

    Task<List<TestCaseItem>> GetTestCasesAsync();
    Task<TestCaseItem?> GetTestCaseByIdAsync(Guid id);
    Task<TestCaseItem> SaveTestCaseAsync(TestCaseItem tc, TestCaseVersionRecord version);

    Task<List<TestSuiteItem>> GetTestSuitesAsync();
    Task<TestSuiteItem?> GetTestSuiteByIdAsync(Guid id);
    Task<TestSuiteItem> SaveTestSuiteAsync(TestSuiteItem suite);

    Task<List<TestRunRecord>> GetTestRunsAsync();
    Task<TestRunRecord?> GetTestRunByIdAsync(Guid id);
    Task SaveTestRunAsync(TestRunRecord run);
    Task EnqueueJobAsync(ExecutionJobItem job);
    Task<ExecutionJobItem?> AcquireNextJobAsync(string workerId, int leaseSeconds = 60);
    Task CompleteJobAsync(Guid jobId, string status);

    Task AddTestResultsAsync(IEnumerable<NormalizedTestResult> results);
    Task<List<NormalizedTestResult>> GetResultsByRunAsync(Guid runId);
    Task<List<NormalizedTestResult>> GetAllResultsAsync();

    Task<List<DefectRecord>> GetDefectsAsync();
    Task<DefectRecord> CreateOrDeduplicateDefectAsync(DefectRecord defect);
    Task<DefectRecord?> UpdateDefectStatusAsync(Guid defectId, string status);

    Task AddEvidenceAsync(EvidenceRecord evidence);
    Task<List<EvidenceRecord>> GetEvidenceByRunAsync(Guid runId);
    Task<EvidenceRecord?> GetEvidenceByIdAsync(Guid evidenceId);

    Task SaveGateEvaluationAsync(QualityGateEvaluation eval);
    Task<List<QualityGateEvaluation>> GetGateEvaluationsAsync();

    Task WriteAuditAsync(QaAuditLogRecord log);
    Task<List<QaAuditLogRecord>> GetAuditLogsAsync(int top = 100);

    // Autonomous Execution Engine persistence
    Task UpsertWorkerAsync(WorkerRegistration worker);
    Task<List<WorkerRegistration>> GetWorkersAsync();
    Task<List<ExecutionJobItem>> GetJobsAsync();
    Task<int> RecoverInterruptedJobsAsync();
    Task SaveHealthSnapshotAsync(SystemHealthSnapshot snapshot);
    Task<SystemHealthSnapshot?> GetLatestHealthSnapshotAsync();
    Task SaveCoverageGapReportAsync(CoverageGapReport report);
    Task<CoverageGapReport?> GetLatestCoverageGapReportAsync();
    Task<OrchestratorControlState> GetControlStateAsync();
    Task SaveControlStateAsync(OrchestratorControlState state);
    Task AppendLiveLogAsync(LiveExecutionLogEntry entry);
    Task<List<LiveExecutionLogEntry>> GetLiveLogsAsync(int top = 200);
}

public interface IEvidenceStore
{
    Task<EvidenceRecord> StoreFileAsync(Guid testRunId, string evidenceType, string sourceFilePath, CancellationToken ct = default);
    Task<(EvidenceRecord Meta, byte[] Bytes)?> ReadVerifiedAsync(Guid evidenceId, CancellationToken ct = default);
}

/// <summary>
/// Module 01 — Real System Discovery & Snapshot Drift Scanner (Acceptance Scenario #15).
/// Scans live workspace API/, SQL/, WEB/ to catalog services, endpoints, SPs, routes, and diff vs prior snapshot.
/// </summary>
public sealed class SystemDiscoveryService
{
    private static readonly Regex HttpAttrRegex = new(@"\[Http(Get|Post|Put|Delete|Patch)(?:\(""([^""]*)""\))?\]", RegexOptions.Compiled);
    private static readonly Regex RouteAttrRegex = new(@"\[Route\(""([^""]+)""\)\]", RegexOptions.Compiled);
    private static readonly Regex ProcRegex = new(@"(?i)\bCREATE(?:\s+OR\s+ALTER)?\s+PROC(?:EDURE)?\s+([a-z0-9_.\[\]]+)", RegexOptions.Compiled);

    private readonly IQaRepository _repo;

    public SystemDiscoveryService(IQaRepository repo) => _repo = repo;

    public async Task<DiscoverySnapshot> ScanWorkspaceAsync(string workspaceRoot, string commitHash = "workspace-local")
    {
        var previousCodes = (await _repo.GetCatalogAsync()).Select(c => c.ComponentCode).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var discovered = new List<CatalogComponent>();

        var apiDir = Path.Combine(workspaceRoot, "API");
        int serviceCount = 0, endpointCount = 0, spCount = 0, routeCount = 0;

        if (Directory.Exists(apiDir))
        {
            foreach (var csproj in Directory.GetFiles(apiDir, "*.csproj", SearchOption.AllDirectories))
            {
                var name = Path.GetFileNameWithoutExtension(csproj);
                if (name.Contains("UnitTests", StringComparison.OrdinalIgnoreCase) || name.Contains("BuildingBlocks", StringComparison.OrdinalIgnoreCase))
                    continue;
                serviceCount++;
                discovered.Add(new CatalogComponent
                {
                    ComponentCode = $"SVC:{name}",
                    ComponentType = "SERVICE",
                    ServiceName = name,
                    SourcePath = Path.GetRelativePath(workspaceRoot, csproj).Replace('\\', '/'),
                    RiskLevel = name.Contains("Identity") || name.Contains("Order") || name.Contains("Accounting") ? "CRITICAL" : "HIGH"
                });
            }

            foreach (var ctrl in Directory.GetFiles(apiDir, "*Controller*.cs", SearchOption.AllDirectories)
                .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
                         && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")))
            {
                var content = await File.ReadAllTextAsync(ctrl);
                var rel = Path.GetRelativePath(workspaceRoot, ctrl).Replace('\\', '/');
                var svcName = rel.Split('/').ElementAtOrDefault(1) ?? "API";
                var baseRoute = RouteAttrRegex.Match(content).Groups[1].Value;
                foreach (Match m in HttpAttrRegex.Matches(content))
                {
                    endpointCount++;
                    var verb = m.Groups[1].Value.ToUpperInvariant();
                    var sub = m.Groups[2].Value;
                    var route = sub.StartsWith('/') ? sub : $"/{baseRoute.Trim('/')}/{sub.Trim('/')}".TrimEnd('/');
                    discovered.Add(new CatalogComponent
                    {
                        ComponentCode = $"API:{verb}:{route}:{endpointCount}",
                        ComponentType = "API",
                        ServiceName = svcName,
                        SourcePath = rel,
                        RiskLevel = verb is "POST" or "PUT" or "DELETE" or "PATCH" ? "HIGH" : "MEDIUM"
                    });
                }
            }
        }

        var sqlDir = Path.Combine(workspaceRoot, "SQL");
        var seenSps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenTables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var tableRegex = new Regex(@"(?i)\bCREATE\s+TABLE\s+([a-z0-9_.\[\]]+)", RegexOptions.Compiled);
        if (Directory.Exists(sqlDir))
        {
            foreach (var sqlFile in Directory.GetFiles(sqlDir, "*.sql", SearchOption.AllDirectories))
            {
                var rel = Path.GetRelativePath(workspaceRoot, sqlFile).Replace('\\', '/');
                var content = await File.ReadAllTextAsync(sqlFile);
                foreach (Match m in ProcRegex.Matches(content))
                {
                    var spName = m.Groups[1].Value.Replace("[", "").Replace("]", "");
                    if (seenSps.Add(spName))
                    {
                        spCount++;
                        discovered.Add(new CatalogComponent
                        {
                            ComponentCode = $"SP:{spName}",
                            ComponentType = "STORED_PROC",
                            ServiceName = spName.Contains('.') ? spName.Split('.')[0].ToUpperInvariant() : "SQL",
                            SourcePath = rel,
                            RiskLevel = "HIGH"
                        });
                    }
                }
                foreach (Match tm in tableRegex.Matches(content))
                {
                    var tblName = tm.Groups[1].Value.Replace("[", "").Replace("]", "");
                    if (seenTables.Add(tblName))
                    {
                        discovered.Add(new CatalogComponent
                        {
                            ComponentCode = $"TABLE:{tblName}",
                            ComponentType = "TABLE",
                            ServiceName = tblName.Contains('.') ? tblName.Split('.')[0].ToUpperInvariant() : "SQL",
                            SourcePath = rel,
                            RiskLevel = "HIGH"
                        });
                    }
                }
            }
        }

        // Discover existing tests (xUnit + Playwright/E2E), background workers, events, and IAM permissions
        if (Directory.Exists(apiDir))
        {
            foreach (var testProj in Directory.GetFiles(apiDir, "*Tests*.csproj", SearchOption.AllDirectories))
            {
                discovered.Add(new CatalogComponent
                {
                    ComponentCode = $"TEST:{Path.GetFileNameWithoutExtension(testProj)}",
                    ComponentType = "EXISTING_TEST",
                    ServiceName = "XUNIT",
                    SourcePath = Path.GetRelativePath(workspaceRoot, testProj).Replace('\\', '/'),
                    RiskLevel = "MEDIUM"
                });
            }
            foreach (var workerCs in Directory.GetFiles(apiDir, "*Worker*.cs", SearchOption.AllDirectories)
                .Concat(Directory.GetFiles(apiDir, "*Consumer*.cs", SearchOption.AllDirectories))
                .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")))
            {
                discovered.Add(new CatalogComponent
                {
                    ComponentCode = $"WORKER:{Path.GetFileNameWithoutExtension(workerCs)}",
                    ComponentType = "BG_WORKER",
                    ServiceName = Path.GetRelativePath(workspaceRoot, workerCs).Replace('\\', '/').Split('/').ElementAtOrDefault(1) ?? "API",
                    SourcePath = Path.GetRelativePath(workspaceRoot, workerCs).Replace('\\', '/'),
                    RiskLevel = "HIGH"
                });
            }
            foreach (var evtCs in Directory.GetFiles(apiDir, "*Event*.cs", SearchOption.AllDirectories)
                .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")))
            {
                discovered.Add(new CatalogComponent
                {
                    ComponentCode = $"EVENT:{Path.GetFileNameWithoutExtension(evtCs)}",
                    ComponentType = "EVENT_CONTRACT",
                    ServiceName = "MESSAGING",
                    SourcePath = Path.GetRelativePath(workspaceRoot, evtCs).Replace('\\', '/'),
                    RiskLevel = "HIGH"
                });
            }
        }
        var qaAutoDir = Path.Combine(workspaceRoot, "QA", "automation");
        if (Directory.Exists(qaAutoDir))
        {
            foreach (var script in Directory.GetFiles(qaAutoDir, "*.mjs", SearchOption.AllDirectories))
            {
                discovered.Add(new CatalogComponent
                {
                    ComponentCode = $"E2E:{Path.GetFileName(script)}",
                    ComponentType = "EXISTING_TEST",
                    ServiceName = "PLAYWRIGHT_E2E",
                    SourcePath = Path.GetRelativePath(workspaceRoot, script).Replace('\\', '/'),
                    RiskLevel = "MEDIUM"
                });
            }
        }

        var seenRoutes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var appJsx = Path.Combine(workspaceRoot, "WEB", "src", "App.jsx");
        if (File.Exists(appJsx))
        {
            var jsx = await File.ReadAllTextAsync(appJsx);
            foreach (Match m in Regex.Matches(jsx, @"path:\s*'([^']+)'|path=""([^""]+)"""))
            {
                var r = !string.IsNullOrEmpty(m.Groups[1].Value) ? m.Groups[1].Value : m.Groups[2].Value;
                if (r == "*" || r == "/*") continue;
                if (!seenRoutes.Add(r)) continue;
                routeCount++;
                discovered.Add(new CatalogComponent
                {
                    ComponentCode = $"ROUTE:{r}",
                    ComponentType = "ROUTE",
                    ServiceName = "WEB_SPA",
                    SourcePath = "WEB/src/App.jsx",
                    RiskLevel = r.Contains("admin") || r.Contains("checkout") ? "HIGH" : "MEDIUM"
                });
            }
        }

        // DEF-V7-006: Quét thêm Single Source of Truth route table trong WEB/src/config/adminNavigation.js
        var adminNavJs = Path.Combine(workspaceRoot, "WEB", "src", "config", "adminNavigation.js");
        if (File.Exists(adminNavJs))
        {
            var navContent = await File.ReadAllTextAsync(adminNavJs);
            foreach (Match m in Regex.Matches(navContent, @"routePath:\s*'([^']+)'"))
            {
                var sub = m.Groups[1].Value.TrimStart('/');
                if (string.IsNullOrWhiteSpace(sub)) continue;
                var fullRoute = $"/admin/{sub}";
                if (!seenRoutes.Add(fullRoute) || seenRoutes.Contains(sub)) continue;
                routeCount++;
                discovered.Add(new CatalogComponent
                {
                    ComponentCode = $"ROUTE:{fullRoute}",
                    ComponentType = "ROUTE",
                    ServiceName = "WEB_SPA",
                    SourcePath = "WEB/src/config/adminNavigation.js",
                    RiskLevel = "HIGH"
                });
            }
        }

        var currentCodes = discovered.Select(c => c.ComponentCode).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var added = previousCodes.Count == 0 ? new List<string>() : currentCodes.Except(previousCodes, StringComparer.OrdinalIgnoreCase).Take(100).ToList();
        var removed = previousCodes.Except(currentCodes, StringComparer.OrdinalIgnoreCase).Take(100).ToList();

        var snapshot = new DiscoverySnapshot
        {
            CommitHash = commitHash,
            ServiceCount = serviceCount,
            EndpointCount = endpointCount,
            DatabaseCount = 9,
            StoredProcCount = spCount,
            FrontendRouteCount = routeCount,
            AddedComponents = added,
            RemovedComponents = removed
        };

        await _repo.SaveDiscoveryAsync(snapshot, discovered);
        return snapshot;
    }
}

/// <summary>
/// Module 07 — Test Execution Orchestrator:
/// Enforces EnvironmentGuard, AllowlistedRunnerRegistry, State Machine transitions,
/// Evidence SHA-256 ingestion, Attempt preservation, and Defect proposal generation on FAIL.
/// </summary>
public sealed class TestExecutionOrchestrator
{
    private readonly IQaRepository _repo;
    private readonly AllowlistedRunnerRegistry _registry;
    private readonly IEvidenceStore _evidenceStore;
    private readonly string _workspaceRoot;
    private readonly string _artifactsRoot;
    private readonly ILiveExecutionHub? _liveHub;

    public TestExecutionOrchestrator(
        IQaRepository repo,
        AllowlistedRunnerRegistry registry,
        IEvidenceStore evidenceStore,
        string workspaceRoot,
        string artifactsRoot,
        ILiveExecutionHub? liveHub = null)
    {
        _repo = repo;
        _registry = registry;
        _evidenceStore = evidenceStore;
        _workspaceRoot = workspaceRoot;
        _artifactsRoot = artifactsRoot;
        _liveHub = liveHub;
    }

    public async Task<TestRunRecord> ExecuteRunAsync(
        Guid testRunId,
        QaPrincipal principal,
        int attemptNo = 1,
        CancellationToken ct = default,
        List<TestCaseItem>? customCases = null,
        string workerId = "qa-orchestrator")
    {
        var run = await _repo.GetTestRunByIdAsync(testRunId)
            ?? throw new InvalidOperationException($"TestRun '{testRunId}' not found.");
        var env = await _repo.GetEnvironmentByIdAsync(run.EnvironmentId)
            ?? throw new InvalidOperationException($"Environment '{run.EnvironmentId}' not found.");

        if (!TestRunStateMachine.CanTransition(run.State, TestRunState.PREPARING) && run.State != TestRunState.PREPARING)
        {
            if (run.State == TestRunState.CREATED)
                run.State = TestRunState.QUEUED;
        }

        run.State = TestRunState.PREPARING;
        run.CurrentPhase = "PREPARING";
        run.WorkerId = workerId;
        run.AttemptNo = attemptNo;
        run.StartedAtUtc ??= DateTime.UtcNow;
        await _repo.SaveTestRunAsync(run);

        List<TestCaseItem> casesToRun;
        if (customCases != null && customCases.Count > 0)
        {
            casesToRun = customCases;
        }
        else
        {
            var allCases = await _repo.GetTestCasesAsync();
            var targetCaseIds = new List<Guid>(run.TestCaseIds);
            if (run.SuiteId.HasValue)
            {
                var suite = await _repo.GetTestSuiteByIdAsync(run.SuiteId.Value);
                if (suite != null) targetCaseIds.AddRange(suite.TestCaseIds);
            }
            casesToRun = allCases.Where(c => targetCaseIds.Contains(c.TestCaseId)).ToList();
        }

        run.State = TestRunState.RUNNING;
        run.CurrentPhase = "EXECUTING";
        run.TotalCases = casesToRun.Count;
        run.ProgressPercent = casesToRun.Count == 0 ? 0 : 10;
        await _repo.SaveTestRunAsync(run);

        async Task EmitLogAsync(string level, string? caseCode, string step, string msg, string result)
        {
            var entry = new LiveExecutionLogEntry
            {
                Level = level,
                TestRunId = run.TestRunId,
                WorkerId = workerId,
                TestCaseId = caseCode,
                Step = step,
                Message = msg,
                Result = result
            };
            _liveHub?.PublishLog(entry);
            await _repo.AppendLiveLogAsync(entry);
        }

        _liveHub?.UpdateState(s =>
        {
            s.CurrentRunId = run.TestRunId;
            s.CurrentRunCode = run.RunCode;
            s.ExecutionMode = run.ExecutionMode;
            s.CurrentPhase = "EXECUTING";
            s.ActiveWorkerId = workerId;
            s.TotalPlannedCases = casesToRun.Count;
            s.CompletedCases = 0;
            s.ProgressPercent = casesToRun.Count == 0 ? 0 : 10;
            s.RunStartedAtUtc = run.StartedAtUtc;
            s.IdleReason = "ACTIVE_RUNNING";
            s.IdleDetail = $"Running {casesToRun.Count} test cases on {env.EnvCode}";
        });
        await EmitLogAsync("INFO", null, "RUN_START", $"Worker '{workerId}' started run {run.RunCode} ({casesToRun.Count} cases) on '{env.EnvCode}'", "RUNNING");

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var collectedResults = new List<NormalizedTestResult>();
        var runArtifactDir = Path.Combine(_artifactsRoot, "runs", run.TestRunId.ToString("N"));
        Directory.CreateDirectory(runArtifactDir);
        int completedCases = 0;
        int defectsCreated = 0;

        try
        {
            foreach (var tc in casesToRun)
            {
                ct.ThrowIfCancellationRequested();

                // Progress NEVER reaches 100% until finalization completes
                var pct = casesToRun.Count > 0 ? Math.Min(95.0, Math.Round(15.0 + (completedCases * 80.0 / casesToRun.Count), 1)) : 50.0;
                run.ProgressPercent = pct;
                run.CurrentStep = $"{tc.CaseCode} ({tc.AdapterKey})";
                await _repo.SaveTestRunAsync(run);

                _liveHub?.UpdateState(s =>
                {
                    s.ActiveRunner = tc.AdapterKey;
                    s.CurrentMicroservice = tc.ModuleName;
                    s.CurrentTestCase = tc.CaseCode;
                    s.CurrentStep = tc.Title;
                    s.CompletedCases = completedCases;
                    s.ProgressPercent = pct;
                });
                await EmitLogAsync("INFO", tc.CaseCode, "CASE_START", $"Executing [{tc.AdapterKey}] {tc.CaseCode} — {tc.Title}", "RUNNING");

                // 1. Fail-Closed Environment Guard check BEFORE every test case execution
                var guard = EnvironmentGuard.Evaluate(env, tc.TestType, principal, isMutating: tc.TestType.Equals("DESTRUCTIVE", StringComparison.OrdinalIgnoreCase));
                if (!guard.IsAllowed)
                {
                    collectedResults.Add(new NormalizedTestResult
                    {
                        TestCaseCode = tc.CaseCode,
                        TestCaseTitle = tc.Title,
                        TestRunId = run.TestRunId,
                        Attempt = attemptNo,
                        Status = TestResultStatus.BLOCKED,
                        FailureCategory = FailureCategory.SECURITY_FAILURE,
                        Expected = tc.ExpectedOutcome,
                        Actual = guard.Reason,
                        EnvironmentCode = env.EnvCode,
                        CommitHash = run.CommitHash,
                        CorrelationId = run.CorrelationId
                    });
                    await _repo.WriteAuditAsync(new QaAuditLogRecord
                    {
                        Actor = principal.Username,
                        ActorRole = principal.Role,
                        ActionType = "ENV_GUARD_BLOCK",
                        TargetType = "TEST_RUN",
                        TargetId = run.TestRunId.ToString(),
                        Outcome = "DENIED",
                        CorrelationId = run.CorrelationId,
                        DetailsJson = JsonSerializer.Serialize(new { tc.CaseCode, guard.Reason })
                    });
                    await EmitLogAsync("BLOCKED", tc.CaseCode, "ENV_GUARD", guard.Reason, "BLOCKED");
                    completedCases++;
                    continue;
                }

                // 2. Allowlisted Runner Adapter check
                var adapter = _registry.Resolve(tc.AdapterKey);
                if (adapter == null)
                {
                    collectedResults.Add(new NormalizedTestResult
                    {
                        TestCaseCode = tc.CaseCode,
                        TestCaseTitle = tc.Title,
                        TestRunId = run.TestRunId,
                        Attempt = attemptNo,
                        Status = TestResultStatus.ERROR,
                        FailureCategory = FailureCategory.TEST_CONFIGURATION_ERROR,
                        Expected = tc.ExpectedOutcome,
                        Actual = $"Adapter '{tc.AdapterKey}' is not allowlisted.",
                        EnvironmentCode = env.EnvCode,
                        CommitHash = run.CommitHash,
                        CorrelationId = run.CorrelationId
                    });
                    await EmitLogAsync("ERROR", tc.CaseCode, "ADAPTER_RESOLVE", $"Adapter '{tc.AdapterKey}' not allowlisted", "ERROR");
                    completedCases++;
                    continue;
                }

                var execReq = new RunnerExecutionRequest
                {
                    TestRunId = run.TestRunId,
                    AttemptNo = attemptNo,
                    CorrelationId = run.CorrelationId,
                    CommitHash = run.CommitHash,
                    WorkspaceRoot = _workspaceRoot,
                    ArtifactDirectory = runArtifactDir,
                    Environment = env,
                    TestCase = tc,
                    TimeoutSeconds = 180,
                    OnStepLog = (lvl, step, msg, res) =>
                    {
                        _liveHub?.UpdateState(s => s.CurrentStep = $"{step}: {msg}");
                        _liveHub?.PublishLog(new LiveExecutionLogEntry
                        {
                            Level = lvl,
                            TestRunId = run.TestRunId,
                            WorkerId = workerId,
                            TestCaseId = tc.CaseCode,
                            Step = step,
                            Message = msg,
                            Result = res
                        });
                    }
                };

                var (validCfg, cfgErr) = adapter.ValidateConfiguration(execReq);
                if (!validCfg)
                {
                    collectedResults.Add(new NormalizedTestResult
                    {
                        TestCaseCode = tc.CaseCode,
                        TestCaseTitle = tc.Title,
                        TestRunId = run.TestRunId,
                        Attempt = attemptNo,
                        Status = TestResultStatus.ERROR,
                        FailureCategory = FailureCategory.TEST_CONFIGURATION_ERROR,
                        Expected = tc.ExpectedOutcome,
                        Actual = cfgErr ?? "Invalid adapter configuration.",
                        EnvironmentCode = env.EnvCode,
                        CommitHash = run.CommitHash,
                        CorrelationId = run.CorrelationId
                    });
                    await EmitLogAsync("ERROR", tc.CaseCode, "VALIDATE_CONFIG", cfgErr ?? "Invalid configuration", "ERROR");
                    completedCases++;
                    continue;
                }

                await adapter.PrepareAsync(execReq, ct);
                try
                {
                    var execOut = await adapter.ExecuteAsync(execReq, ct);
                    var evidenceIds = new List<Guid>();
                    foreach (var art in execOut.Artifacts)
                    {
                        var stored = await _evidenceStore.StoreFileAsync(run.TestRunId, art.EvidenceType, art.FullPath, ct);
                        evidenceIds.Add(stored.EvidenceId);
                    }

                    foreach (var res in execOut.Results)
                    {
                        res.EvidenceIds.AddRange(evidenceIds);
                        collectedResults.Add(res);

                        // Acceptance Scenario #10: Failed test automatically proposes a deduplicated NEW defect with evidence!
                        if (res.Status == TestResultStatus.FAIL)
                        {
                            defectsCreated++;
                            var fp = ComputeFingerprint($"{tc.ModuleName}|{res.TestCaseCode}|{res.FailureCategory}");
                            await _repo.CreateOrDeduplicateDefectAsync(new DefectRecord
                            {
                                DefectCode = $"DEF-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}",
                                Fingerprint = fp,
                                Title = $"[Auto-Proposed] {res.TestCaseCode} failed in {env.EnvCode}",
                                ModuleName = tc.ModuleName,
                                Severity = tc.RiskLevel.Equals("CRITICAL", StringComparison.OrdinalIgnoreCase) ? "S1_CRITICAL" : "S2_MAJOR",
                                Priority = tc.Priority,
                                Status = "NEW",
                                Category = "PRODUCT_BUG",
                                TestRunId = run.TestRunId,
                                TestCaseCode = res.TestCaseCode,
                                ExpectedText = res.Expected,
                                ActualText = res.Actual,
                                EvidenceIds = new List<Guid>(evidenceIds),
                                CreatedBy = "qa-orchestrator"
                            });
                        }
                    }

                    var cPass = execOut.Results.Count(r => r.Status == TestResultStatus.PASS);
                    var cFail = execOut.Results.Count(r => r.Status == TestResultStatus.FAIL);
                    var cBlk = execOut.Results.Count(r => r.Status == TestResultStatus.BLOCKED);
                    var statusSummary = cFail > 0 ? "FAIL" : (cBlk > 0 ? "BLOCKED" : "PASS");
                    await EmitLogAsync(statusSummary, tc.CaseCode, "CASE_FINISH",
                        $"Finished {tc.CaseCode}: pass={cPass}, fail={cFail}, blocked={cBlk}, artifacts={evidenceIds.Count}",
                        statusSummary);
                }
                finally
                {
                    await adapter.CleanupAsync(execReq, ct);
                }

                completedCases++;
                _liveHub?.UpdateState(s =>
                {
                    s.CompletedCases = completedCases;
                    s.PassedTests = collectedResults.Count(r => r.Status == TestResultStatus.PASS);
                    s.FailedTests = collectedResults.Count(r => r.Status == TestResultStatus.FAIL);
                    s.BlockedTests = collectedResults.Count(r => r.Status == TestResultStatus.BLOCKED);
                    s.SkippedTests = collectedResults.Count(r => r.Status == TestResultStatus.SKIPPED);
                    s.DiscoveredDefects = defectsCreated;
                });
            }

            // Detect flakiness against prior attempts on the same run
            var existingResults = await _repo.GetResultsByRunAsync(run.TestRunId);
            foreach (var r in collectedResults)
            {
                if (r.Status == TestResultStatus.PASS && existingResults.Any(prev =>
                    prev.TestCaseCode.Equals(r.TestCaseCode, StringComparison.OrdinalIgnoreCase)
                    && prev.Attempt < r.Attempt
                    && prev.Status == TestResultStatus.FAIL))
                {
                    r.IsFlaky = true;
                }
            }

            await _repo.AddTestResultsAsync(collectedResults);

            run.State = TestRunState.FINALIZING;
            run.CurrentPhase = "FINALIZING";
            run.TotalCases = collectedResults.Count;
            run.PassedCount = collectedResults.Count(r => r.Status == TestResultStatus.PASS);
            run.FailedCount = collectedResults.Count(r => r.Status == TestResultStatus.FAIL);
            run.BlockedCount = collectedResults.Count(r => r.Status == TestResultStatus.BLOCKED);
            run.SkippedCount = collectedResults.Count(r => r.Status == TestResultStatus.SKIPPED);
            run.ErrorCount = collectedResults.Count(r => r.Status == TestResultStatus.ERROR);
            sw.Stop();
            run.DurationMs = sw.ElapsedMilliseconds;
            run.FinishedAtUtc = DateTime.UtcNow;
            run.ProgressPercent = 100.0;
            run.CurrentPhase = "COMPLETED";
            run.CurrentStep = "Completed";
            run.State = TestRunState.COMPLETED;
            await _repo.SaveTestRunAsync(run);

            _liveHub?.UpdateState(s =>
            {
                s.CurrentPhase = "COMPLETED";
                s.CurrentStep = "Run completed with verified evidence";
                s.ProgressPercent = 100.0;
                s.ElapsedMs = sw.ElapsedMilliseconds;
                s.PassedTests = run.PassedCount;
                s.FailedTests = run.FailedCount;
                s.BlockedTests = run.BlockedCount;
                s.SkippedTests = run.SkippedCount;
                s.IdleReason = "QUEUE_EMPTY";
                s.IdleDetail = $"Last run {run.RunCode} finished ({run.PassedCount} pass, {run.FailedCount} fail, {run.BlockedCount} blocked).";
            });
            await EmitLogAsync(run.FailedCount > 0 ? "FAIL" : "PASS", null, "RUN_COMPLETED",
                $"Run {run.RunCode} completed in {sw.ElapsedMilliseconds}ms — Pass={run.PassedCount}, Fail={run.FailedCount}, Blocked={run.BlockedCount}, Skipped={run.SkippedCount}",
                run.FailedCount > 0 ? "FAIL" : "PASS");
            _liveHub?.BroadcastEvent("run_finished", run);
            return run;
        }
        catch (OperationCanceledException)
        {
            sw.Stop();
            run.State = TestRunState.CANCELLED;
            run.CurrentPhase = "CANCELLED";
            run.DurationMs = sw.ElapsedMilliseconds;
            run.FinishedAtUtc = DateTime.UtcNow;
            await _repo.SaveTestRunAsync(run);
            _liveHub?.UpdateState(s =>
            {
                s.CurrentPhase = "CANCELLED";
                s.CurrentStep = "Cancelled by operator";
                s.IdleReason = "QUEUE_EMPTY";
                s.IdleDetail = $"Run {run.RunCode} cancelled.";
            });
            await EmitLogAsync("WARN", null, "RUN_CANCELLED", $"Run {run.RunCode} was cancelled after {sw.ElapsedMilliseconds}ms.", "CANCELLED");
            return run;
        }
        catch (Exception ex)
        {
            sw.Stop();
            run.State = TestRunState.INFRASTRUCTURE_ERROR;
            run.CurrentPhase = "INFRASTRUCTURE_ERROR";
            run.ErrorMessage = SecretRedactor.Redact(ex.Message);
            run.DurationMs = sw.ElapsedMilliseconds;
            run.FinishedAtUtc = DateTime.UtcNow;
            await _repo.SaveTestRunAsync(run);
            _liveHub?.UpdateState(s =>
            {
                s.CurrentPhase = "INFRASTRUCTURE_ERROR";
                s.CurrentStep = SecretRedactor.Redact(ex.Message);
                s.IdleReason = "ENVIRONMENT_UNAVAILABLE";
                s.IdleDetail = SecretRedactor.Redact(ex.Message);
            });
            await EmitLogAsync("ERROR", null, "RUN_ERROR", SecretRedactor.Redact(ex.Message), "ERROR");
            return run;
        }
    }

    private static string ComputeFingerprint(string raw) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw.ToLowerInvariant())))[..16];
}
