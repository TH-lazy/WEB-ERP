using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading.Channels;
using ERP.QA.Contracts;
using ERP.QA.Domain.Entities;
using ERP.QA.Domain.Security;
using ERP.QA.Domain.Services;
using ERP.QA.RunnerAdapters;
using Microsoft.Data.SqlClient;

namespace ERP.QA.Application;

/// <summary>
/// Thread-safe Real-Time Execution Telemetry Hub with SSE fan-out & ring-buffer log store.
/// Zero simulated progress: reflects actual runtime state from workers and runners.
/// </summary>
public sealed class LiveExecutionHub : ILiveExecutionHub
{
    private readonly object _sync = new();
    private readonly Queue<LiveExecutionLogEntry> _logs = new();
    private readonly ConcurrentDictionary<Guid, Channel<LiveEventEnvelope>> _subscribers = new();
    private readonly LiveExecutionState _state = new();
    private long _seq = 1;
    private const int MaxBufferedLogs = 500;

    public void PublishLog(LiveExecutionLogEntry entry)
    {
        entry.TimestampUtc = DateTime.UtcNow;
        entry.Message = SecretRedactor.Redact(entry.Message);
        lock (_sync)
        {
            entry.SequenceId = _seq++;
            _logs.Enqueue(entry);
            while (_logs.Count > MaxBufferedLogs) _logs.Dequeue();
        }
        BroadcastEvent("log", entry);
    }

    public void UpdateState(Action<LiveExecutionState> mutate)
    {
        LiveExecutionState copy;
        lock (_sync)
        {
            mutate(_state);
            _state.UpdatedAtUtc = DateTime.UtcNow;
            if (_state.RunStartedAtUtc.HasValue && _state.CurrentPhase is not ("IDLE" or "COMPLETED" or "CANCELLED" or "INFRASTRUCTURE_ERROR"))
                _state.ElapsedMs = (long)Math.Max(0, (DateTime.UtcNow - _state.RunStartedAtUtc.Value).TotalMilliseconds);
            copy = CloneState(_state);
        }
        BroadcastEvent("state", copy);
    }

    public LiveExecutionState GetSnapshot()
    {
        lock (_sync)
        {
            if (_state.RunStartedAtUtc.HasValue && _state.CurrentPhase is not ("IDLE" or "COMPLETED" or "CANCELLED" or "INFRASTRUCTURE_ERROR"))
                _state.ElapsedMs = (long)Math.Max(0, (DateTime.UtcNow - _state.RunStartedAtUtc.Value).TotalMilliseconds);
            return CloneState(_state);
        }
    }

    public IReadOnlyList<LiveExecutionLogEntry> GetRecentLogs(int take = 200)
    {
        lock (_sync)
        {
            return _logs.TakeLast(Math.Clamp(take, 1, MaxBufferedLogs)).ToList();
        }
    }

    public void BroadcastEvent(string eventType, object payload)
    {
        var env = new LiveEventEnvelope { EventType = eventType, TimestampUtc = DateTime.UtcNow, Payload = payload };
        foreach (var (_, ch) in _subscribers)
        {
            ch.Writer.TryWrite(env);
        }
    }

    public async IAsyncEnumerable<LiveEventEnvelope> SubscribeAsync([EnumeratorCancellation] CancellationToken ct)
    {
        var subId = Guid.NewGuid();
        var channel = Channel.CreateBounded<LiveEventEnvelope>(new BoundedChannelOptions(200)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        });
        _subscribers[subId] = channel;
        try
        {
            yield return new LiveEventEnvelope { EventType = "state", TimestampUtc = DateTime.UtcNow, Payload = GetSnapshot() };
            await foreach (var item in channel.Reader.ReadAllAsync(ct))
            {
                yield return item;
            }
        }
        finally
        {
            _subscribers.TryRemove(subId, out _);
            channel.Writer.TryComplete();
        }
    }

    private static LiveExecutionState CloneState(LiveExecutionState s) => new()
    {
        CurrentRunId = s.CurrentRunId,
        CurrentRunCode = s.CurrentRunCode,
        ExecutionMode = s.ExecutionMode,
        CurrentPhase = s.CurrentPhase,
        ActiveWorkerId = s.ActiveWorkerId,
        ActiveRunner = s.ActiveRunner,
        CurrentMicroservice = s.CurrentMicroservice,
        CurrentTestCase = s.CurrentTestCase,
        CurrentStep = s.CurrentStep,
        TotalPlannedCases = s.TotalPlannedCases,
        CompletedCases = s.CompletedCases,
        ProgressPercent = s.ProgressPercent,
        ElapsedMs = s.ElapsedMs,
        QueuedJobs = s.QueuedJobs,
        RunningJobs = s.RunningJobs,
        PassedTests = s.PassedTests,
        FailedTests = s.FailedTests,
        BlockedTests = s.BlockedTests,
        SkippedTests = s.SkippedTests,
        DiscoveredDefects = s.DiscoveredDefects,
        IsSchedulingPaused = s.IsSchedulingPaused,
        IsEmergencyStopped = s.IsEmergencyStopped,
        IdleReason = s.IdleReason,
        IdleDetail = s.IdleDetail,
        RunStartedAtUtc = s.RunStartedAtUtc,
        UpdatedAtUtc = s.UpdatedAtUtc
    };
}

/// <summary>
/// Real System Health & Preflight Probe Service (TCP / HTTP / SQL / Local Runners).
/// Uses DynamicServiceDiscoveryService (ZERO hardcoded microservice lists!).
/// Probes ALL 10 real ERP microservices, ALL 8 Storefronts, ALL 8 Admin Portals, SQL, Infra & Runners.
/// </summary>
public sealed class SystemHealthProbeService
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly DynamicServiceDiscoveryService _serviceDiscovery;
    private readonly string _workspaceRoot;

    public SystemHealthProbeService(
        IHttpClientFactory httpFactory,
        DynamicServiceDiscoveryService serviceDiscovery,
        string workspaceRoot)
    {
        _httpFactory = httpFactory;
        _serviceDiscovery = serviceDiscovery;
        _workspaceRoot = workspaceRoot;
    }

    public RuntimeServiceCatalog GetDiscoveredCatalog() => _serviceDiscovery.Discover(_workspaceRoot);

    public async Task<SystemHealthSnapshot> CheckAllAsync(string? sqlHostOverride = null, CancellationToken ct = default)
    {
        var catalog = _serviceDiscovery.Discover(_workspaceRoot);
        var sqlHost = string.IsNullOrWhiteSpace(sqlHostOverride) ? catalog.SqlServerHost : sqlHostOverride;

        var tasks = new List<Task<ServiceHealthItem>>();

        // 1. Infrastructure (SQL Server + Redis + RabbitMQ + Meilisearch)
        foreach (var infra in catalog.Infrastructure)
        {
            if (infra.Category == "DATABASE")
                tasks.Add(CheckSqlAsync(infra.Name, sqlHost, ct));
            else
                tasks.Add(CheckTcpAsync(infra.Name, infra.Category, "127.0.0.1", infra.HostPort, infra.ContainerPort, ct));
        }

        // 2. All Backend ERP Microservices & Gateway (from deploy.manifest.json + ApiGateway appsettings + docker-compose)
        foreach (var svc in catalog.Services.Where(s => s.Category is "GATEWAY" or "SERVICE"))
        {
            if (!string.IsNullOrWhiteSpace(svc.HealthUrl))
                tasks.Add(CheckHttpAsync($"{svc.Name} (:{svc.HostPort})", svc.Category, svc.HealthUrl, svc.ContainerPort, ct));
            else
                tasks.Add(CheckTcpAsync($"{svc.Name} (:{svc.HostPort})", svc.Category, "127.0.0.1", svc.HostPort, svc.ContainerPort, ct));
        }

        // 3. All 8 Storefronts (:5001..:5008) & All 8 Admin Portals (:6001..:6008)
        foreach (var sf in catalog.Storefronts)
            tasks.Add(CheckTcpAsync(sf.Name, "FRONTEND_STOREFRONT", "127.0.0.1", sf.HostPort, null, ct));
        foreach (var ap in catalog.AdminPortals)
            tasks.Add(CheckTcpAsync(ap.Name, "FRONTEND_ADMIN", "127.0.0.1", ap.HostPort, null, ct));

        var items = (await Task.WhenAll(tasks)).ToList();

        // 4. Local runner binaries check
        var browser = HostCapabilityProbe.DetectBrowserPath();
        items.Add(new ServiceHealthItem
        {
            ComponentName = "Playwright Browser (Chrome/Edge)",
            Category = "RUNNER",
            Target = browser ?? "NOT_FOUND",
            Status = browser != null ? "ONLINE" : "NOT_INSTALLED",
            Detail = browser != null ? $"Installed: {Path.GetFileName(browser)}" : "No Chromium/Chrome/Edge found"
        });
        var hasK6 = HostCapabilityProbe.IsExecutableInPath("k6");
        items.Add(new ServiceHealthItem
        {
            ComponentName = "k6 Performance CLI",
            Category = "RUNNER",
            Target = "k6",
            Status = hasK6 ? "ONLINE" : "NOT_INSTALLED",
            Detail = hasK6 ? "Available in PATH" : "k6 CLI not installed in PATH"
        });

        var blockers = items
            .Where(i => i.Status != "ONLINE")
            .Select(i => $"{i.ComponentName} ({i.Target}): {i.Status} - {i.Detail}")
            .ToList();

        return new SystemHealthSnapshot
        {
            CheckedAtUtc = DateTime.UtcNow,
            TotalChecked = items.Count,
            OnlineCount = items.Count(i => i.Status == "ONLINE"),
            OfflineCount = items.Count(i => i.Status != "ONLINE"),
            Items = items,
            Blockers = blockers
        };
    }

    private static async Task<ServiceHealthItem> CheckSqlAsync(string name, string host, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            var connStr = $"Server={host};Integrated Security=True;TrustServerCertificate=True;ApplicationIntent=ReadOnly;Connect Timeout=3;";
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand("SELECT COUNT(*) FROM sys.databases WHERE name LIKE 'Shop_%'", conn) { CommandTimeout = 3 };
            var dbCount = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct));
            sw.Stop();
            return new ServiceHealthItem
            {
                ComponentName = name,
                Category = "DATABASE",
                Target = host,
                Status = "ONLINE",
                LatencyMs = sw.ElapsedMilliseconds,
                Detail = $"Connected read-only ({dbCount} Shop_* databases)"
            };
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new ServiceHealthItem
            {
                ComponentName = name,
                Category = "DATABASE",
                Target = host,
                Status = "OFFLINE",
                LatencyMs = sw.ElapsedMilliseconds,
                Detail = SecretRedactor.Redact(ex.Message)
            };
        }
    }

    private async Task<ServiceHealthItem> CheckHttpAsync(string name, string category, string url, int? containerPort, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        var portNote = containerPort.HasValue ? $" (container:{containerPort})" : "";
        try
        {
            var client = _httpFactory.CreateClient("QaProbe");
            client.Timeout = TimeSpan.FromMilliseconds(1500);
            using var res = await client.GetAsync(url, ct);
            sw.Stop();
            return new ServiceHealthItem
            {
                ComponentName = name,
                Category = category,
                Target = url,
                Status = res.IsSuccessStatusCode ? "ONLINE" : "DEGRADED",
                LatencyMs = sw.ElapsedMilliseconds,
                Detail = $"HTTP {(int)res.StatusCode}{portNote}"
            };
        }
        catch
        {
            sw.Stop();
            return new ServiceHealthItem
            {
                ComponentName = name,
                Category = category,
                Target = url,
                Status = "OFFLINE",
                LatencyMs = sw.ElapsedMilliseconds,
                Detail = $"Connection refused / unreachable{portNote}"
            };
        }
    }

    private static async Task<ServiceHealthItem> CheckTcpAsync(string name, string category, string host, int port, int? containerPort, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        var portNote = containerPort.HasValue ? $" (container:{containerPort})" : "";
        try
        {
            using var tcp = new TcpClient();
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(800);
            await tcp.ConnectAsync(host, port, cts.Token);
            sw.Stop();
            return new ServiceHealthItem
            {
                ComponentName = name,
                Category = category,
                Target = $"{host}:{port}",
                Status = "ONLINE",
                LatencyMs = sw.ElapsedMilliseconds,
                Detail = $"TCP listening{portNote}"
            };
        }
        catch
        {
            sw.Stop();
            return new ServiceHealthItem
            {
                ComponentName = name,
                Category = category,
                Target = $"{host}:{port}",
                Status = "OFFLINE",
                LatencyMs = sw.ElapsedMilliseconds,
                Detail = $"Port not listening{portNote}"
            };
        }
    }
}

/// <summary>
/// Section 4, 5, 6, 7 — Autonomous QA Orchestrator (20-step execution lifecycle, 6 modes, pause/resume/emergency-stop).
/// </summary>
public sealed class AutonomousQaOrchestrator
{
    private readonly IQaRepository _repo;
    private readonly SystemDiscoveryService _discovery;
    private readonly SystemHealthProbeService _healthProbe;
    private readonly TestExecutionOrchestrator _runnerOrchestrator;
    private readonly ILiveExecutionHub _liveHub;
    private readonly string _workspaceRoot;

    public AutonomousQaOrchestrator(
        IQaRepository repo,
        SystemDiscoveryService discovery,
        SystemHealthProbeService healthProbe,
        TestExecutionOrchestrator runnerOrchestrator,
        ILiveExecutionHub liveHub,
        string workspaceRoot)
    {
        _repo = repo;
        _discovery = discovery;
        _healthProbe = healthProbe;
        _runnerOrchestrator = runnerOrchestrator;
        _liveHub = liveHub;
        _workspaceRoot = workspaceRoot;
    }

    public async Task<CoverageGapReport> AnalyzeCoverageGapsAsync()
    {
        var catalog = await _repo.GetCatalogAsync();
        var cases = await _repo.GetTestCasesAsync();

        var coveredModules = cases.Select(c => c.ModuleName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var highRiskGaps = new List<CoverageGapItem>();

        foreach (var item in catalog.Where(c => c.RiskLevel is "CRITICAL" or "HIGH").Take(60))
        {
            var isCovered = coveredModules.Contains(item.ServiceName)
                || cases.Any(tc => tc.Title.Contains(item.ServiceName, StringComparison.OrdinalIgnoreCase));
            if (!isCovered)
            {
                highRiskGaps.Add(new CoverageGapItem
                {
                    ComponentType = item.ComponentType,
                    ComponentCode = item.ComponentCode,
                    ServiceName = item.ServiceName,
                    RiskLevel = item.RiskLevel,
                    GapReason = "No dedicated automated TestCase linked to this high-risk component",
                    SuggestedAdapter = item.ComponentType switch
                    {
                        "API" => "http-api-probe",
                        "STORED_PROC" or "TABLE" => "sql-readonly-assertion",
                        "ROUTE" => "playwright-e2e",
                        _ => "xunit-dotnet"
                    }
                });
            }
        }

        var report = new CoverageGapReport
        {
            GeneratedAtUtc = DateTime.UtcNow,
            TotalServices = catalog.Count(c => c.ComponentType == "SERVICE"),
            TotalApis = catalog.Count(c => c.ComponentType == "API"),
            TotalStoredProcs = catalog.Count(c => c.ComponentType == "STORED_PROC"),
            TotalTables = catalog.Count(c => c.ComponentType == "TABLE"),
            TotalRoutes = catalog.Count(c => c.ComponentType == "ROUTE"),
            TotalExistingTests = catalog.Count(c => c.ComponentType == "EXISTING_TEST"),
            TotalWorkersDiscovered = catalog.Count(c => c.ComponentType == "BG_WORKER"),
            TotalEventsDiscovered = catalog.Count(c => c.ComponentType == "EVENT_CONTRACT"),
            TotalPermissionsDiscovered = catalog.Count(c => c.ComponentType == "PERMISSION"),
            CoveredTestCaseCount = cases.Count,
            HighRiskGaps = highRiskGaps.Take(30).ToList(),
            RecommendedRegressionCases = highRiskGaps.Take(10)
                .Select(g => $"Add {g.SuggestedAdapter} test for {g.ComponentCode} ({g.ServiceName})")
                .ToList()
        };

        await _repo.SaveCoverageGapReportAsync(report);
        return report;
    }

    public async Task<(TestRunRecord Run, SystemHealthSnapshot Health, CoverageGapReport Gaps, List<NormalizedTestResult> Results)> StartAutonomousRunAsync(
        StartAutonomousAuditRequest req,
        QaPrincipal principal,
        CancellationToken ct = default)
    {
        var control = await _repo.GetControlStateAsync();
        if (control.IsEmergencyStopped)
            throw new InvalidOperationException("QA Orchestrator is in EMERGENCY_STOP state. Clear Emergency Stop / Resume before starting new runs.");

        var mode = (req.Mode ?? "QUICK_SMOKE").Trim().ToUpperInvariant();
        var envs = await _repo.GetEnvironmentsAsync();
        var targetEnv = req.EnvironmentId.HasValue
            ? envs.FirstOrDefault(e => e.EnvironmentId == req.EnvironmentId.Value)
            : envs.FirstOrDefault(e => e.EnvCode == "LOCAL-QA-ISOLATED") ?? envs.FirstOrDefault();

        if (targetEnv == null)
            throw new InvalidOperationException("No verified QA Environment registered.");

        // Create TestRun immediately so Dashboard/SSE gets a real RunId from Phase 1
        var run = new TestRunRecord
        {
            RunCode = $"AUTO-{mode[..Math.Min(mode.Length, 6)]}-{DateTime.UtcNow:yyyyMMddHHmmss}",
            EnvironmentId = targetEnv.EnvironmentId,
            EnvironmentCode = targetEnv.EnvCode,
            ExecutionMode = mode,
            ModuleFilter = req.ModuleFilter,
            State = TestRunState.PREPARING,
            CurrentPhase = "PREFLIGHT_HEALTH",
            CommitHash = req.CommitHash ?? "workspace-local",
            CorrelationId = $"QA-AUTO-{Guid.NewGuid():N}",
            TriggeredBy = principal.Username,
            StartedAtUtc = DateTime.UtcNow
        };
        await _repo.SaveTestRunAsync(run);

        _liveHub.UpdateState(s =>
        {
            s.CurrentRunId = run.TestRunId;
            s.CurrentRunCode = run.RunCode;
            s.ExecutionMode = mode;
            s.CurrentPhase = "PREFLIGHT_HEALTH";
            s.CurrentStep = "Checking ERP Services, SQL Server, Infra & Local Runners";
            s.ProgressPercent = 5;
            s.RunStartedAtUtc = run.StartedAtUtc;
            s.IdleReason = "ACTIVE_RUNNING";
            s.IdleDetail = $"Executing autonomous mode {mode}";
        });
        _liveHub.PublishLog(new LiveExecutionLogEntry
        {
            Level = "INFO",
            TestRunId = run.TestRunId,
            WorkerId = "qa-orchestrator",
            Step = "PREFLIGHT_START",
            Message = $"Started Autonomous Audit ({mode}) on env '{targetEnv.EnvCode}' by {principal.Username}",
            Result = "RUNNING"
        });

        // Step 1-2: System Health Check
        var health = await _healthProbe.CheckAllAsync(targetEnv.DatabaseHostRef ?? "ADMIN", ct);
        await _repo.SaveHealthSnapshotAsync(health);
        _liveHub.BroadcastEvent("health", health);
        _liveHub.PublishLog(new LiveExecutionLogEntry
        {
            Level = health.OfflineCount > 0 ? "WARN" : "PASS",
            TestRunId = run.TestRunId,
            WorkerId = "qa-orchestrator",
            Step = "SYSTEM_HEALTH",
            Message = $"Health preflight finished: {health.OnlineCount}/{health.TotalChecked} components ONLINE ({health.OfflineCount} offline/not installed).",
            Result = health.OnlineCount > 0 ? "PASS" : "WARN"
        });

        // Step 3-9: System Discovery & Coverage Gap Analysis
        _liveHub.UpdateState(s => { s.CurrentPhase = "DISCOVERY_AND_PLANNING"; s.CurrentStep = "Scanning Services, APIs, SPs, Tables, Routes, Tests & Coverage Gaps"; s.ProgressPercent = 15; });
        var snap = await _discovery.ScanWorkspaceAsync(_workspaceRoot, run.CommitHash);
        var gaps = await AnalyzeCoverageGapsAsync();
        _liveHub.PublishLog(new LiveExecutionLogEntry
        {
            Level = "INFO",
            TestRunId = run.TestRunId,
            WorkerId = "qa-orchestrator",
            Step = "DISCOVERY_COMPLETE",
            Message = $"Discovered {snap.ServiceCount} services, {snap.EndpointCount} APIs, {snap.StoredProcCount} SPs, {gaps.TotalTables} tables, {snap.FrontendRouteCount} routes, {gaps.TotalExistingTests} existing test projects; identified {gaps.HighRiskGaps.Count} high-risk coverage gaps.",
            Result = "PASS"
        });

        // Step 10-11: Build Execution Plan & Scoped Fixture
        var allCases = await _repo.GetTestCasesAsync();
        var allSuites = await _repo.GetTestSuitesAsync();
        var selectedCases = SelectCasesForMode(mode, req, allCases, allSuites, health);

        // Apply optional runtime overrides (headed browser / slowMo / live web or gateway URL)
        if (!string.IsNullOrWhiteSpace(req.WebBaseUrlOverride) || !string.IsNullOrWhiteSpace(req.GatewayBaseUrlOverride) || req.HeadedBrowser || req.SlowMoMs > 0)
        {
            foreach (var tc in selectedCases)
            {
                if (tc.AdapterKey == "playwright-e2e")
                {
                    if (!string.IsNullOrWhiteSpace(req.WebBaseUrlOverride)) tc.AdapterConfig["url"] = req.WebBaseUrlOverride;
                    if (req.HeadedBrowser) tc.AdapterConfig["headless"] = "false";
                    if (req.SlowMoMs > 0) tc.AdapterConfig["slowMo"] = req.SlowMoMs.ToString();
                }
                else if (tc.AdapterKey is "http-api-probe" or "security-probe" && !string.IsNullOrWhiteSpace(req.GatewayBaseUrlOverride))
                {
                    tc.AdapterConfig["baseUrl"] = req.GatewayBaseUrlOverride;
                }
                else if (tc.AdapterKey == "ai-tester-agent")
                {
                    if (!string.IsNullOrWhiteSpace(req.WebBaseUrlOverride)) tc.AdapterConfig["webUrl"] = req.WebBaseUrlOverride;
                    if (!string.IsNullOrWhiteSpace(req.GatewayBaseUrlOverride)) tc.AdapterConfig["gatewayUrl"] = req.GatewayBaseUrlOverride;
                    if (req.HeadedBrowser) tc.AdapterConfig["headless"] = "false";
                }
            }
        }

        run.TestCaseIds = selectedCases.Select(c => c.TestCaseId).ToList();
        run.TotalCases = selectedCases.Count;

        if (selectedCases.Count == 0)
        {
            run.State = TestRunState.COMPLETED;
            run.CurrentPhase = "NO_EXECUTABLE_TESTS";
            run.CurrentStep = "NO_EXECUTABLE_TESTS matched requested mode/module/suite";
            run.FinishedAtUtc = DateTime.UtcNow;
            await _repo.SaveTestRunAsync(run);
            _liveHub.UpdateState(s =>
            {
                s.CurrentPhase = "IDLE";
                s.IdleReason = "NO_EXECUTABLE_TESTS";
                s.IdleDetail = $"Mode '{mode}' (Module='{req.ModuleFilter ?? "*"}', Suite='{req.SuiteCode ?? "*"}') matched 0 executable test cases.";
                s.ProgressPercent = 0;
            });
            _liveHub.PublishLog(new LiveExecutionLogEntry
            {
                Level = "WARN",
                TestRunId = run.TestRunId,
                WorkerId = "qa-orchestrator",
                Step = "NO_EXECUTABLE_TESTS",
                Message = $"No executable test cases matched mode={mode}, module={req.ModuleFilter}, suite={req.SuiteCode}.",
                Result = "NO_EXECUTABLE_TESTS"
            });
            return (run, health, gaps, new List<NormalizedTestResult>());
        }

        run.CurrentPhase = "QUEUED_DISPATCH";
        await _repo.SaveTestRunAsync(run);

        _liveHub.PublishLog(new LiveExecutionLogEntry
        {
            Level = "INFO",
            TestRunId = run.TestRunId,
            WorkerId = "qa-orchestrator",
            Step = "EXECUTION_PLAN_READY",
            Message = $"Prepared TestRunId-scoped fixture & selected {selectedCases.Count} real test cases for {mode}: {string.Join(", ", selectedCases.Select(c => c.CaseCode))}",
            Result = "INFO"
        });

        await _repo.WriteAuditAsync(new QaAuditLogRecord
        {
            Actor = principal.Username,
            ActorRole = principal.Role,
            ActionType = $"AUTONOMOUS_RUN_{mode}",
            TargetType = "TEST_RUN",
            TargetId = run.TestRunId.ToString(),
            Outcome = "SUCCESS",
            CorrelationId = run.CorrelationId,
            DetailsJson = JsonSerializer.Serialize(new { run.RunCode, mode, env = targetEnv.EnvCode, plannedCount = selectedCases.Count, req.ExecuteSynchronously })
        });

        if (req.ExecuteSynchronously)
        {
            var finished = await _runnerOrchestrator.ExecuteRunAsync(run.TestRunId, principal, 1, ct, customCases: selectedCases);
            var results = await _repo.GetResultsByRunAsync(run.TestRunId);

            // Step 19: Auto-evaluate Quality Gate after full/smoke/regression run
            var defects = await _repo.GetDefectsAsync();
            var allRes = await _repo.GetAllResultsAsync();
            var gate = QualityGateEvaluator.Evaluate(new QualityGateInput
            {
                ReleaseTag = $"AUTO-{mode}-{DateTime.UtcNow:yyyyMMdd-HHmm}",
                EvaluatedBy = principal.Username,
                MinPassRatePercent = 95.0,
                Defects = defects,
                LatestResults = allRes,
                RequiredCriticalCaseCodes = new List<string> { "ERP-FIN-GL-001", "ERP-DB-GL-BAL-001" }
            });
            await _repo.SaveGateEvaluationAsync(gate);
            _liveHub.PublishLog(new LiveExecutionLogEntry
            {
                Level = gate.Verdict == QualityGateVerdict.GO ? "PASS" : "WARN",
                TestRunId = run.TestRunId,
                WorkerId = "qa-orchestrator",
                Step = "QUALITY_GATE",
                Message = $"Auto Quality Gate Verdict: {gate.Verdict} (Open S0={gate.OpenBlockerCount}, S1={gate.OpenCriticalCount}, PassRate={gate.ExecutionPassRatePercent?.ToString("F1") ?? "N/A"}%)",
                Result = gate.Verdict.ToString()
            });

            return (finished, health, gaps, results);
        }

        // Enqueue asynchronous job for Background Worker
        run.State = TestRunState.QUEUED;
        await _repo.SaveTestRunAsync(run);
        await _repo.EnqueueJobAsync(new ExecutionJobItem
        {
            TestRunId = run.TestRunId,
            Priority = mode == "QUICK_SMOKE" ? 5 : 10,
            Status = "QUEUED"
        });
        return (run, health, gaps, new List<NormalizedTestResult>());
    }

    private static List<TestCaseItem> SelectCasesForMode(
        string mode,
        StartAutonomousAuditRequest req,
        List<TestCaseItem> allCases,
        List<TestSuiteItem> allSuites,
        SystemHealthSnapshot health)
    {
        // Clone items so runtime overrides do not corrupt persisted definitions
        static TestCaseItem Clone(TestCaseItem c) => new()
        {
            TestCaseId = c.TestCaseId,
            CaseCode = c.CaseCode,
            Title = c.Title,
            ModuleName = c.ModuleName,
            RequirementCode = c.RequirementCode,
            TestType = c.TestType,
            Priority = c.Priority,
            RiskLevel = c.RiskLevel,
            AdapterKey = c.AdapterKey,
            AdapterConfig = new Dictionary<string, string>(c.AdapterConfig, StringComparer.OrdinalIgnoreCase),
            ExpectedOutcome = c.ExpectedOutcome,
            Status = c.Status,
            Author = c.Author
        };

        if (!string.IsNullOrWhiteSpace(req.SuiteCode))
        {
            var s = allSuites.FirstOrDefault(x => x.SuiteCode.Equals(req.SuiteCode, StringComparison.OrdinalIgnoreCase)
                || x.SuiteName.Contains(req.SuiteCode, StringComparison.OrdinalIgnoreCase));
            if (s != null)
                return allCases.Where(c => s.TestCaseIds.Contains(c.TestCaseId)).Select(Clone).ToList();
        }

        return mode switch
        {
            "QUICK_SMOKE" => allCases.Where(c => c.CaseCode is "ERP-UNIT-EXISTING" or "ERP-FIN-GL-001" or "ERP-DB-GL-BAL-001" or "ERP-API-GW-HEALTH" or "ERP-PW-STOREFRONT-01")
                .Select(Clone).ToList(),
            "AUTONOMOUS_EXPLORATORY" => allCases.Where(c => c.AdapterKey == "ai-tester-agent").Select(Clone).ToList(),
            "MODULE_AUDIT" => allCases.Where(c =>
                string.IsNullOrWhiteSpace(req.ModuleFilter)
                || c.ModuleName.Contains(req.ModuleFilter, StringComparison.OrdinalIgnoreCase)
                || c.Title.Contains(req.ModuleFilter, StringComparison.OrdinalIgnoreCase)
                || c.CaseCode.Contains(req.ModuleFilter, StringComparison.OrdinalIgnoreCase))
                .Select(Clone).ToList(),
            "REGRESSION" => allCases.Where(c => c.Priority == "P0" || c.RiskLevel == "CRITICAL").Select(Clone).ToList(),
            "CONTINUOUS_QA" => allCases.Where(c => c.TestType is "UNIT" or "FINANCIAL" or "SQL_READONLY" or "API").Select(Clone).ToList(),
            _ => allCases.Where(c => c.Status == "APPROVED" && c.TestType != "DESTRUCTIVE").Select(Clone).ToList() // FULL_SYSTEM_AUDIT
        };
    }
}
