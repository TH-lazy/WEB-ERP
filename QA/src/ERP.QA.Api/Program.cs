using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ERP.QA.Application;
using ERP.QA.Contracts;
using ERP.QA.Domain.Entities;
using ERP.QA.Domain.Security;
using ERP.QA.Domain.Services;
using ERP.QA.Infrastructure;
using ERP.QA.RunnerAdapters;

var builder = WebApplication.CreateBuilder(args);

static string ResolveWorkspaceRoot(IConfiguration config)
{
    var configured = config["QaPlatform:WorkspaceRoot"];
    if (!string.IsNullOrWhiteSpace(configured) && Directory.Exists(configured))
        return Path.GetFullPath(configured);

    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir != null)
    {
        if (File.Exists(Path.Combine(dir.FullName, "deploy.manifest.json")))
            return dir.FullName;
        dir = dir.Parent;
    }
    return Directory.GetCurrentDirectory();
}

var workspaceRoot = ResolveWorkspaceRoot(builder.Configuration);
var artifactsRoot = Path.Combine(workspaceRoot, "QA", "artifacts");
Directory.CreateDirectory(artifactsRoot);

var jsonOpts = new JsonSerializerOptions(JsonSerializerDefaults.Web);
jsonOpts.Converters.Add(new JsonStringEnumConverter());

builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddCors(o => o.AddPolicy("QaDashboard", p =>
    p.SetIsOriginAllowed(origin =>
        Uri.TryCreate(origin, UriKind.Absolute, out var uri)
        && (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)))
     .AllowAnyHeader()
     .AllowAnyMethod()));

builder.Services.AddHttpClient("QaProbe");

builder.Services.AddSingleton<ILiveExecutionHub, LiveExecutionHub>();
builder.Services.AddSingleton<IQaRepository>(_ =>
    new JsonFileQaRepository(Path.Combine(artifactsRoot, "qa-state.json")));
builder.Services.AddSingleton<IEvidenceStore>(sp =>
    new LocalEvidenceStore(sp.GetRequiredService<IQaRepository>(), artifactsRoot));

// Register ALL 9 Allowlisted Real Runner Adapters
builder.Services.AddSingleton<XunitDotnetRunnerAdapter>();
builder.Services.AddSingleton<HttpApiProbeRunnerAdapter>();
builder.Services.AddSingleton<FinancialOracleRunnerAdapter>();
builder.Services.AddSingleton<SqlReadOnlyAssertionRunnerAdapter>();
builder.Services.AddSingleton<PlaywrightE2eRunnerAdapter>();
builder.Services.AddSingleton<BusinessScenarioRunnerAdapter>();
builder.Services.AddSingleton<SecurityProbeRunnerAdapter>();
builder.Services.AddSingleton<K6PerformanceRunnerAdapter>();
builder.Services.AddSingleton<AiTesterAgentRunnerAdapter>();

builder.Services.AddSingleton<IRunnerAdapter>(sp => sp.GetRequiredService<XunitDotnetRunnerAdapter>());
builder.Services.AddSingleton<IRunnerAdapter>(sp => sp.GetRequiredService<HttpApiProbeRunnerAdapter>());
builder.Services.AddSingleton<IRunnerAdapter>(sp => sp.GetRequiredService<FinancialOracleRunnerAdapter>());
builder.Services.AddSingleton<IRunnerAdapter>(sp => sp.GetRequiredService<SqlReadOnlyAssertionRunnerAdapter>());
builder.Services.AddSingleton<IRunnerAdapter>(sp => sp.GetRequiredService<PlaywrightE2eRunnerAdapter>());
builder.Services.AddSingleton<IRunnerAdapter>(sp => sp.GetRequiredService<BusinessScenarioRunnerAdapter>());
builder.Services.AddSingleton<IRunnerAdapter>(sp => sp.GetRequiredService<SecurityProbeRunnerAdapter>());
builder.Services.AddSingleton<IRunnerAdapter>(sp => sp.GetRequiredService<K6PerformanceRunnerAdapter>());
builder.Services.AddSingleton<IRunnerAdapter>(sp => sp.GetRequiredService<AiTesterAgentRunnerAdapter>());

builder.Services.AddSingleton<AllowlistedRunnerRegistry>();
builder.Services.AddSingleton<SystemDiscoveryService>();
builder.Services.AddSingleton<DynamicServiceDiscoveryService>();
builder.Services.AddSingleton(sp => new SystemHealthProbeService(
    sp.GetRequiredService<IHttpClientFactory>(),
    sp.GetRequiredService<DynamicServiceDiscoveryService>(),
    workspaceRoot));
builder.Services.AddSingleton(sp => new TestExecutionOrchestrator(
    sp.GetRequiredService<IQaRepository>(),
    sp.GetRequiredService<AllowlistedRunnerRegistry>(),
    sp.GetRequiredService<IEvidenceStore>(),
    workspaceRoot,
    artifactsRoot,
    sp.GetRequiredService<ILiveExecutionHub>()));
builder.Services.AddSingleton(sp => new AutonomousQaOrchestrator(
    sp.GetRequiredService<IQaRepository>(),
    sp.GetRequiredService<SystemDiscoveryService>(),
    sp.GetRequiredService<SystemHealthProbeService>(),
    sp.GetRequiredService<TestExecutionOrchestrator>(),
    sp.GetRequiredService<ILiveExecutionHub>(),
    workspaceRoot));

// v3.0 Advanced Test Case & Multi-Layer Validation Engine Services
builder.Services.AddSingleton<BusinessRuleRegistryService>();
builder.Services.AddSingleton<StateMachineTestingEngine>();
builder.Services.AddSingleton<ApiContractTestCaseGenerator>();
builder.Services.AddSingleton<DataReconciliationEngine>();
builder.Services.AddSingleton<IntelligentCoverageAnalyzer>();
builder.Services.AddSingleton<IntelligentDefectAndRegressionService>();
builder.Services.AddSingleton(_ => new AdvancedQaStateStore(Path.Combine(artifactsRoot, "qa-advanced-state.json")));

var activeRunCancellations = new ConcurrentDictionary<Guid, CancellationTokenSource>();
builder.Services.AddSingleton(activeRunCancellations);
builder.Services.AddHostedService<QaBackgroundExecutionWorker>();

var app = builder.Build();
app.UseCors("QaDashboard");

// Global Exception Handling Middleware + OWASP headers for QA Control Plane
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["X-Frame-Options"] = "DENY";
    ctx.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    try
    {
        await next();
    }
    catch (OperationCanceledException) when (ctx.RequestAborted.IsCancellationRequested)
    {
        if (!ctx.Response.HasStarted)
            ctx.Response.StatusCode = 499;
    }
    catch (BadHttpRequestException badEx)
    {
        if (!ctx.Response.HasStarted)
        {
            ctx.Response.Clear();
            ctx.Response.StatusCode = badEx.StatusCode is >= 400 and < 500 ? badEx.StatusCode : 400;
            ctx.Response.ContentType = "application/json";
            await ctx.Response.WriteAsJsonAsync(new
            {
                success = false,
                errorCode = "ERR_QA_BAD_REQUEST",
                message = "Yêu cầu HTTP tới QA Control Plane không hợp lệ."
            });
        }
    }
    catch (Exception ex)
    {
        var reqLogger = ctx.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("ERP.QA.Api");
        reqLogger.LogError(ex, "Unhandled QA Control Plane exception on {Method} {Path}", ctx.Request.Method, ctx.Request.Path);
        if (!ctx.Response.HasStarted)
        {
            ctx.Response.Clear();
            ctx.Response.StatusCode = StatusCodes.Status500InternalServerError;
            ctx.Response.ContentType = "application/json";
            await ctx.Response.WriteAsJsonAsync(new
            {
                success = false,
                errorCode = "ERR_QA_INTERNAL",
                message = "Đã xảy ra lỗi nội bộ trên QA Control Plane."
            });
        }
    }
});

static QaPrincipal ExtractPrincipal(HttpContext ctx)
{
    var user = ctx.Request.Headers["X-QA-User"].FirstOrDefault() ?? "qa-architect";
    var role = ctx.Request.Headers["X-QA-Role"].FirstOrDefault() ?? "QA_ARCHITECT";
    var accType = ctx.Request.Headers["X-QA-Account-Type"].FirstOrDefault() ?? "QA_STAFF";
    return new QaPrincipal(user.Trim(), role.Trim(), accType.Trim());
}

static IResult? EnforcePermission(HttpContext ctx, string requiredPermission, out QaPrincipal principal)
{
    principal = ExtractPrincipal(ctx);
    if (principal.IsCustomer)
        return Results.Json(new { success = false, errorCode = "ERR_QA_CUSTOMER_FORBIDDEN", message = "Customer accounts cannot access ERP QA Platform." }, statusCode: 403);
    if (!QaAuthEvaluator.HasPermission(principal, requiredPermission))
        return Results.Json(new { success = false, errorCode = "ERR_QA_FORBIDDEN", message = $"Role '{principal.Role}' lacks required QA permission '{requiredPermission}'." }, statusCode: 403);
    return null;
}

app.MapGet("/health", async (AllowlistedRunnerRegistry reg, IQaRepository repo) =>
{
    var workers = await repo.GetWorkersAsync();
    return Results.Ok(new
    {
        status = "healthy",
        service = "ERP ELITE Enterprise QA Control Plane & Autonomous Engine",
        storageMode = builder.Configuration["QaStorage:Provider"] ?? "JsonFile",
        workspaceRoot,
        adapters = reg.ListAdapters().Select(a => a.AdapterKey),
        onlineWorkers = workers.Count(w => w.Status is "ONLINE" or "BUSY"),
        browserDetected = HostCapabilityProbe.DetectBrowserPath() != null,
        k6Installed = HostCapabilityProbe.IsExecutableInPath("k6"),
        timestampUtc = DateTime.UtcNow
    });
});

// Live Execution Center — Real-time Snapshot (Zero Fake Telemetry!)
app.MapGet("/api/qa/execution/live", async (HttpContext ctx, ILiveExecutionHub hub, IQaRepository repo) =>
{
    if (EnforcePermission(ctx, QaPermissions.DashboardView, out _) is { } denied) return denied;

    var snap = hub.GetSnapshot();
    var workers = await repo.GetWorkersAsync();
    var jobs = await repo.GetJobsAsync();
    var ctrl = await repo.GetControlStateAsync();
    var health = await repo.GetLatestHealthSnapshotAsync();
    var gaps = await repo.GetLatestCoverageGapReportAsync();
    var runs = await repo.GetTestRunsAsync();
    var cases = await repo.GetTestCasesAsync();

    var onlineWorkers = workers.Count(w => w.Status is "ONLINE" or "BUSY");
    var queued = jobs.Count(j => j.Status == "QUEUED");
    var running = jobs.Count(j => j.Status == "LEASED") + runs.Count(r => r.State is TestRunState.RUNNING or TestRunState.PREPARING);

    snap.QueuedJobs = queued;
    snap.RunningJobs = running;
    snap.IsSchedulingPaused = ctrl.IsSchedulingPaused;
    snap.IsEmergencyStopped = ctrl.IsEmergencyStopped;

    // Honest Idle Reason diagnostics when not actively running
    if (snap.CurrentPhase is "IDLE" or "COMPLETED" or "CANCELLED")
    {
        if (ctrl.IsEmergencyStopped) { snap.IdleReason = "EMERGENCY_STOPPED"; snap.IdleDetail = "Operator triggered Emergency Stop. Click Resume to re-enable execution."; }
        else if (ctrl.IsSchedulingPaused) { snap.IdleReason = "EXECUTION_PAUSED"; snap.IdleDetail = "Scheduling is paused by operator."; }
        else if (onlineWorkers == 0) { snap.IdleReason = "NO_ACTIVE_WORKERS"; snap.IdleDetail = "No QA Execution Workers are currently registered Online."; }
        else if (cases.Count == 0) { snap.IdleReason = "NO_TEST_CASES"; snap.IdleDetail = "No test cases registered."; }
        else if (queued == 0 && running == 0) { snap.IdleReason = "QUEUE_EMPTY"; snap.IdleDetail = snap.IdleDetail ?? "Workers online and ready; queue is empty. Click Start Smoke Test or Start Full System Audit."; }
    }

    var recentLogs = hub.GetRecentLogs(200);
    if (recentLogs.Count == 0)
        recentLogs = await repo.GetLiveLogsAsync(200);

    var latestRunId = snap.CurrentRunId ?? runs.FirstOrDefault()?.TestRunId;
    var recentEvidence = latestRunId.HasValue ? await repo.GetEvidenceByRunAsync(latestRunId.Value) : new List<EvidenceRecord>();

    var backendOnline = health?.Items.Count(i => i.Category is "GATEWAY" or "SERVICE" && i.Status == "ONLINE") ?? 0;
    var backendTotal = health?.Items.Count(i => i.Category is "GATEWAY" or "SERVICE") ?? 10;
    var frontendOnline = health?.Items.Count(i => i.Category is "FRONTEND_STOREFRONT" or "FRONTEND_ADMIN" && i.Status == "ONLINE") ?? 0;
    var frontendTotal = health?.Items.Count(i => i.Category is "FRONTEND_STOREFRONT" or "FRONTEND_ADMIN") ?? 16;
    var sqlOnline = health?.Items.Any(i => i.Category == "DATABASE" && i.Status == "ONLINE") ?? false;
    var readinessStatus = (sqlOnline && backendOnline == backendTotal && frontendOnline == frontendTotal)
        ? "READY_FULL_STACK"
        : (sqlOnline && (backendOnline > 0 || frontendOnline > 0) ? "PARTIAL_READY" : "ERP_OFFLINE_DETERMINISTIC_ONLY");

    return Results.Ok(new
    {
        success = true,
        data = new
        {
            state = snap,
            control = ctrl,
            workers,
            health,
            environmentReadiness = new
            {
                status = readinessStatus,
                sqlOnline,
                backendOnline,
                backendTotal,
                frontendOnline,
                frontendTotal,
                missingDependencies = health?.Blockers.Take(12).ToList() ?? new List<string>()
            },
            coverageGaps = gaps,
            queuedJobs = queued,
            runningJobs = running,
            pendingCases = Math.Max(0, snap.TotalPlannedCases - snap.CompletedCases),
            recentEvidence = recentEvidence.Take(15).ToList(),
            logs = recentLogs,
            recentRuns = runs.Take(15).ToList()
        }
    });
});

// Unified Dynamic Service Catalog (Single Source of Truth from deploy.manifest.json + ApiGateway + compose + multi-port web)
app.MapGet("/api/qa/service-catalog", (HttpContext ctx, DynamicServiceDiscoveryService dyn) =>
{
    if (EnforcePermission(ctx, QaPermissions.DashboardView, out _) is { } denied) return denied;
    return Results.Ok(new { success = true, data = dyn.Discover(workspaceRoot) });
});

// Real-Time Server-Sent Events (SSE) Stream
app.MapGet("/api/qa/stream/events", async (HttpContext ctx, ILiveExecutionHub hub, CancellationToken ct) =>
{
    ctx.Response.Headers["Content-Type"] = "text/event-stream";
    ctx.Response.Headers["Cache-Control"] = "no-cache";
    ctx.Response.Headers["Connection"] = "keep-alive";
    await ctx.Response.Body.FlushAsync(ct);

    try
    {
        await foreach (var ev in hub.SubscribeAsync(ct))
        {
            var data = JsonSerializer.Serialize(ev, jsonOpts);
            await ctx.Response.WriteAsync($"event: {ev.EventType}\ndata: {data}\n\n", ct);
            await ctx.Response.Body.FlushAsync(ct);
        }
    }
    catch (OperationCanceledException) { /* client disconnected */ }
});

// Workers Registry
app.MapGet("/api/qa/workers", async (HttpContext ctx, IQaRepository repo) =>
{
    if (EnforcePermission(ctx, QaPermissions.DashboardView, out _) is { } denied) return denied;
    return Results.Ok(new { success = true, data = await repo.GetWorkersAsync() });
});

// Live System Health Probe
app.MapGet("/api/qa/health", async (HttpContext ctx, IQaRepository repo, SystemHealthProbeService probe) =>
{
    if (EnforcePermission(ctx, QaPermissions.DashboardView, out _) is { } denied) return denied;
    var latest = await repo.GetLatestHealthSnapshotAsync();
    if (latest == null)
    {
        latest = await probe.CheckAllAsync();
        await repo.SaveHealthSnapshotAsync(latest);
    }
    return Results.Ok(new { success = true, data = latest });
});

app.MapPost("/api/qa/health/check", async (HttpContext ctx, IQaRepository repo, SystemHealthProbeService probe, ILiveExecutionHub hub) =>
{
    if (EnforcePermission(ctx, QaPermissions.DashboardView, out _) is { } denied) return denied;
    var snap = await probe.CheckAllAsync();
    await repo.SaveHealthSnapshotAsync(snap);
    hub.BroadcastEvent("health", snap);
    return Results.Ok(new { success = true, data = snap });
});

// Autonomous Coverage Gap Analysis
app.MapGet("/api/qa/coverage-gaps", async (HttpContext ctx, AutonomousQaOrchestrator orch, IQaRepository repo) =>
{
    if (EnforcePermission(ctx, QaPermissions.DashboardView, out _) is { } denied) return denied;
    var existing = await repo.GetLatestCoverageGapReportAsync();
    if (existing == null) existing = await orch.AnalyzeCoverageGapsAsync();
    return Results.Ok(new { success = true, data = existing });
});

// One-Click Autonomous Execution (6 Modes: QUICK_SMOKE | FULL_SYSTEM_AUDIT | AUTONOMOUS_EXPLORATORY | MODULE_AUDIT | REGRESSION | CONTINUOUS_QA)
app.MapPost("/api/qa/autonomous/start", async (HttpContext ctx, StartAutonomousAuditRequest req, AutonomousQaOrchestrator orch, ConcurrentDictionary<Guid, CancellationTokenSource> cancels) =>
{
    if (EnforcePermission(ctx, QaPermissions.ExecutionRun, out var principal) is { } denied) return denied;
    try
    {
        using var cts = new CancellationTokenSource();
        var (run, health, gaps, results) = await orch.StartAutonomousRunAsync(req, principal, cts.Token);
        return Results.Ok(new { success = true, data = new { run, health, gaps, results } });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { success = false, message = ex.Message });
    }
});

// Execution Controls: Pause, Resume, Emergency Stop, Continuous QA, Retry Failed
app.MapPost("/api/qa/control/pause", async (HttpContext ctx, IQaRepository repo, ILiveExecutionHub hub) =>
{
    if (EnforcePermission(ctx, QaPermissions.ExecutionCancel, out var principal) is { } denied) return denied;
    var ctrl = await repo.GetControlStateAsync();
    ctrl.IsSchedulingPaused = true;
    await repo.SaveControlStateAsync(ctrl);
    hub.UpdateState(s => { s.IsSchedulingPaused = true; s.IdleReason = "EXECUTION_PAUSED"; s.IdleDetail = $"Paused by {principal.Username}"; });
    hub.PublishLog(new LiveExecutionLogEntry { Level = "WARN", Step = "CONTROL_PAUSE", Message = $"Scheduling paused by {principal.Username}", Result = "PAUSED" });
    return Results.Ok(new { success = true, data = ctrl });
});

app.MapPost("/api/qa/control/resume", async (HttpContext ctx, IQaRepository repo, ILiveExecutionHub hub) =>
{
    if (EnforcePermission(ctx, QaPermissions.ExecutionRun, out var principal) is { } denied) return denied;
    var ctrl = await repo.GetControlStateAsync();
    ctrl.IsSchedulingPaused = false;
    ctrl.IsEmergencyStopped = false;
    await repo.SaveControlStateAsync(ctrl);
    hub.UpdateState(s => { s.IsSchedulingPaused = false; s.IsEmergencyStopped = false; s.IdleReason = "QUEUE_EMPTY"; s.IdleDetail = $"Resumed by {principal.Username}"; });
    hub.PublishLog(new LiveExecutionLogEntry { Level = "INFO", Step = "CONTROL_RESUME", Message = $"Execution resumed by {principal.Username}", Result = "RESUMED" });
    return Results.Ok(new { success = true, data = ctrl });
});

app.MapPost("/api/qa/control/emergency-stop", async (HttpContext ctx, IQaRepository repo, ILiveExecutionHub hub, ConcurrentDictionary<Guid, CancellationTokenSource> cancels) =>
{
    if (EnforcePermission(ctx, QaPermissions.ExecutionCancel, out var principal) is { } denied) return denied;
    var ctrl = await repo.GetControlStateAsync();
    ctrl.IsEmergencyStopped = true;
    ctrl.IsSchedulingPaused = true;
    await repo.SaveControlStateAsync(ctrl);
    foreach (var (_, cts) in cancels) { try { cts.Cancel(); } catch { } }
    hub.UpdateState(s => { s.IsEmergencyStopped = true; s.IsSchedulingPaused = true; s.CurrentPhase = "CANCELLED"; s.IdleReason = "EMERGENCY_STOPPED"; s.IdleDetail = $"Emergency stopped by {principal.Username}"; });
    hub.PublishLog(new LiveExecutionLogEntry { Level = "ERROR", Step = "EMERGENCY_STOP", Message = $"EMERGENCY STOP triggered by {principal.Username}; all active runs cancelled.", Result = "STOPPED" });
    await repo.WriteAuditAsync(new QaAuditLogRecord { Actor = principal.Username, ActorRole = principal.Role, ActionType = "EMERGENCY_STOP", TargetType = "ORCHESTRATOR", TargetId = "GLOBAL", Outcome = "SUCCESS" });
    return Results.Ok(new { success = true, data = ctrl });
});

app.MapPost("/api/qa/control/continuous", async (HttpContext ctx, ContinuousScheduleRequest req, IQaRepository repo, ILiveExecutionHub hub) =>
{
    if (EnforcePermission(ctx, QaPermissions.ExecutionRun, out var principal) is { } denied) return denied;
    var ctrl = await repo.GetControlStateAsync();
    ctrl.ContinuousQaEnabled = req.Enabled;
    ctrl.ContinuousIntervalMinutes = Math.Clamp(req.IntervalMinutes, 1, 1440);
    await repo.SaveControlStateAsync(ctrl);
    hub.PublishLog(new LiveExecutionLogEntry { Level = "INFO", Step = "CONTINUOUS_QA_CONFIG", Message = $"Continuous QA {(req.Enabled ? "ENABLED" : "DISABLED")} (every {ctrl.ContinuousIntervalMinutes}m) by {principal.Username}", Result = "INFO" });
    return Results.Ok(new { success = true, data = ctrl });
});

app.MapPost("/api/qa/runs/{runId:guid}/retry-failed", async (HttpContext ctx, Guid runId, IQaRepository repo) =>
{
    if (EnforcePermission(ctx, QaPermissions.ExecutionRun, out var principal) is { } denied) return denied;
    var origRun = await repo.GetTestRunByIdAsync(runId);
    if (origRun == null) return Results.NotFound(new { success = false, message = "Run not found." });

    var origResults = await repo.GetResultsByRunAsync(runId);
    var failedCodes = origResults.Where(r => r.Status is TestResultStatus.FAIL or TestResultStatus.ERROR or TestResultStatus.BLOCKED)
        .Select(r => r.TestCaseCode).ToHashSet(StringComparer.OrdinalIgnoreCase);

    var allCases = await repo.GetTestCasesAsync();
    var retryCases = allCases.Where(c => failedCodes.Contains(c.CaseCode)).Select(c => c.TestCaseId).ToList();
    if (retryCases.Count == 0)
        return Results.BadRequest(new { success = false, message = "No failed/blocked registered test cases found to retry in this run." });

    var retryRun = new TestRunRecord
    {
        RunCode = $"RETRY-{DateTime.UtcNow:yyyyMMddHHmmss}",
        EnvironmentId = origRun.EnvironmentId,
        EnvironmentCode = origRun.EnvironmentCode,
        ExecutionMode = "RETRY_FAILED",
        TestCaseIds = retryCases,
        State = TestRunState.QUEUED,
        AttemptNo = origRun.AttemptNo + 1,
        CommitHash = origRun.CommitHash,
        CorrelationId = $"QA-RETRY-{Guid.NewGuid():N}",
        TriggeredBy = principal.Username
    };
    await repo.SaveTestRunAsync(retryRun);
    await repo.EnqueueJobAsync(new ExecutionJobItem { TestRunId = retryRun.TestRunId, Priority = 2, AttemptNo = retryRun.AttemptNo });
    return Results.Accepted($"/api/qa/runs/{retryRun.TestRunId}", new { success = true, data = retryRun });
});

// Comprehensive Report Endpoint (for `qa report` CLI & Executive export)
app.MapGet("/api/qa/report/summary", async (HttpContext ctx, IQaRepository repo, AllowlistedRunnerRegistry reg) =>
{
    if (EnforcePermission(ctx, QaPermissions.ReportView, out _) is { } denied) return denied;
    var runs = await repo.GetTestRunsAsync();
    var results = await repo.GetAllResultsAsync();
    var defects = await repo.GetDefectsAsync();
    var gates = await repo.GetGateEvaluationsAsync();
    var health = await repo.GetLatestHealthSnapshotAsync();
    var gaps = await repo.GetLatestCoverageGapReportAsync();
    var workers = await repo.GetWorkersAsync();

    var passed = results.Count(r => r.Status == TestResultStatus.PASS);
    var failed = results.Count(r => r.Status == TestResultStatus.FAIL);

    return Results.Ok(new
    {
        success = true,
        data = new
        {
            generatedAtUtc = DateTime.UtcNow,
            latestGate = gates.FirstOrDefault(),
            totals = new
            {
                runs = runs.Count,
                passed,
                failed,
                blocked = results.Count(r => r.Status == TestResultStatus.BLOCKED),
                skipped = results.Count(r => r.Status == TestResultStatus.SKIPPED),
                passRatePercent = QaMetricsCalculator.ComputeExecutionPassRatePercent(passed, failed),
                defectsTotal = defects.Count,
                defectsOpen = defects.Count(d => d.Status is not ("CLOSED" or "VERIFIED" or "REJECTED" or "DUPLICATE"))
            },
            workers,
            runners = reg.ListAdapters(),
            health,
            coverageGaps = gaps,
            recentRuns = runs.Take(10).ToList(),
            openDefects = defects.Where(d => d.Status is not ("CLOSED" or "VERIFIED" or "REJECTED" or "DUPLICATE")).ToList()
        }
    });
});

// Module 20 — Live Dashboard Analytics (Zero Hardcoded KPIs!)
app.MapGet("/api/qa/dashboard/summary", async (HttpContext ctx, IQaRepository repo, AllowlistedRunnerRegistry reg) =>
{
    if (EnforcePermission(ctx, QaPermissions.DashboardView, out _) is { } denied) return denied;

    var catalog = await repo.GetCatalogAsync();
    var snapshots = await repo.GetDiscoverySnapshotsAsync();
    var cases = await repo.GetTestCasesAsync();
    var suites = await repo.GetTestSuitesAsync();
    var runs = await repo.GetTestRunsAsync();
    var results = await repo.GetAllResultsAsync();
    var defects = await repo.GetDefectsAsync();
    var gates = await repo.GetGateEvaluationsAsync();
    var envs = await repo.GetEnvironmentsAsync();
    var workers = await repo.GetWorkersAsync();
    var health = await repo.GetLatestHealthSnapshotAsync();

    var passed = results.Count(r => r.Status == TestResultStatus.PASS);
    var failed = results.Count(r => r.Status == TestResultStatus.FAIL);
    var blocked = results.Count(r => r.Status == TestResultStatus.BLOCKED);
    var skipped = results.Count(r => r.Status == TestResultStatus.SKIPPED);
    var openDefects = defects.Where(d => d.Status is not ("CLOSED" or "VERIFIED" or "REJECTED" or "DUPLICATE")).ToList();

    return Results.Ok(new
    {
        success = true,
        data = new
        {
            catalog = new
            {
                services = catalog.Count(c => c.ComponentType == "SERVICE"),
                apis = catalog.Count(c => c.ComponentType == "API"),
                storedProcedures = catalog.Count(c => c.ComponentType == "STORED_PROC"),
                tables = catalog.Count(c => c.ComponentType == "TABLE"),
                frontendRoutes = catalog.Count(c => c.ComponentType == "ROUTE"),
                existingTests = catalog.Count(c => c.ComponentType == "EXISTING_TEST"),
                lastDiscoveredAtUtc = snapshots.FirstOrDefault()?.DiscoveredAtUtc
            },
            testing = new
            {
                totalCases = cases.Count,
                totalSuites = suites.Count,
                totalEnvironments = envs.Count,
                totalRuns = runs.Count,
                passedResults = passed,
                failedResults = failed,
                blockedResults = blocked,
                skippedResults = skipped,
                executionPassRatePercent = QaMetricsCalculator.ComputeExecutionPassRatePercent(passed, failed),
                flakyCount = results.Count(r => r.IsFlaky)
            },
            defects = new
            {
                total = defects.Count,
                open = openDefects.Count,
                openBlocker = openDefects.Count(d => d.Severity == "S0_BLOCKER"),
                openCritical = openDefects.Count(d => d.Severity == "S1_CRITICAL"),
                openMajor = openDefects.Count(d => d.Severity == "S2_MAJOR")
            },
            workers = new
            {
                total = workers.Count,
                online = workers.Count(w => w.Status is "ONLINE" or "BUSY")
            },
            healthSummary = health == null ? null : new { health.OnlineCount, health.OfflineCount, health.TotalChecked, health.CheckedAtUtc },
            latestGate = gates.FirstOrDefault(),
            allowlistedAdapters = reg.ListAdapters()
        }
    });
});

// Module 01 — System Discovery & Catalog
app.MapPost("/api/qa/discovery/scan", async (HttpContext ctx, SystemDiscoveryService discovery, AutonomousQaOrchestrator orch, IQaRepository repo) =>
{
    if (EnforcePermission(ctx, QaPermissions.ProjectManage, out var principal) is { } denied) return denied;
    var snap = await discovery.ScanWorkspaceAsync(workspaceRoot);
    await orch.AnalyzeCoverageGapsAsync();
    await repo.WriteAuditAsync(new QaAuditLogRecord
    {
        Actor = principal.Username,
        ActorRole = principal.Role,
        ActionType = "DISCOVERY_SCAN",
        TargetType = "WORKSPACE",
        TargetId = snap.SnapshotId.ToString(),
        Outcome = "SUCCESS",
        DetailsJson = JsonSerializer.Serialize(new { snap.ServiceCount, snap.EndpointCount, snap.StoredProcCount, snap.FrontendRouteCount })
    });
    return Results.Ok(new { success = true, data = snap });
});

app.MapGet("/api/qa/catalog", async (HttpContext ctx, IQaRepository repo, string? type) =>
{
    if (EnforcePermission(ctx, QaPermissions.DashboardView, out _) is { } denied) return denied;
    var all = await repo.GetCatalogAsync();
    if (!string.IsNullOrWhiteSpace(type))
        all = all.Where(c => c.ComponentType.Equals(type, StringComparison.OrdinalIgnoreCase)).ToList();
    return Results.Ok(new { success = true, data = all, snapshots = await repo.GetDiscoverySnapshotsAsync() });
});

// Module 05 — Environments
app.MapGet("/api/qa/environments", async (HttpContext ctx, IQaRepository repo) =>
{
    if (EnforcePermission(ctx, QaPermissions.DashboardView, out _) is { } denied) return denied;
    return Results.Ok(new { success = true, data = await repo.GetEnvironmentsAsync() });
});

app.MapPost("/api/qa/environments", async (HttpContext ctx, CreateEnvironmentRequest req, IQaRepository repo) =>
{
    if (EnforcePermission(ctx, QaPermissions.EnvironmentManage, out var principal) is { } denied) return denied;
    var env = new QaEnvironment
    {
        EnvCode = req.EnvCode.Trim().ToUpperInvariant(),
        EnvName = req.EnvName.Trim(),
        EnvTier = req.EnvTier.Trim().ToUpperInvariant(),
        BaseUrl = req.BaseUrl.Trim(),
        DatabaseHostRef = req.DatabaseHostRef,
        DatabaseNameRef = req.DatabaseNameRef,
        TargetFingerprint = req.TargetFingerprint.Trim(),
        AllowedTestTypes = req.AllowedTestTypes,
        IsVerified = req.IsVerified,
        IsProductionLike = req.IsProductionLike
    };
    await repo.UpsertEnvironmentAsync(env);
    await repo.WriteAuditAsync(new QaAuditLogRecord { Actor = principal.Username, ActorRole = principal.Role, ActionType = "ENVIRONMENT_UPSERT", TargetType = "ENVIRONMENT", TargetId = env.EnvCode, Outcome = "SUCCESS" });
    return Results.Ok(new { success = true, data = env });
});

// Module 03 & 04 — Test Cases & Suites (with Immutable Versions)
app.MapGet("/api/qa/cases", async (HttpContext ctx, IQaRepository repo) =>
{
    if (EnforcePermission(ctx, QaPermissions.TestCaseView, out _) is { } denied) return denied;
    return Results.Ok(new { success = true, data = await repo.GetTestCasesAsync() });
});

app.MapPost("/api/qa/cases", async (HttpContext ctx, CreateTestCaseRequest req, IQaRepository repo, AllowlistedRunnerRegistry reg) =>
{
    if (EnforcePermission(ctx, QaPermissions.TestCaseCreate, out var principal) is { } denied) return denied;
    if (reg.Resolve(req.AdapterKey) == null)
        return Results.BadRequest(new { success = false, errorCode = "ERR_ADAPTER_NOT_ALLOWLISTED", message = $"Adapter '{req.AdapterKey}' is not allowlisted." });

    var tc = new TestCaseItem
    {
        CaseCode = req.CaseCode.Trim().ToUpperInvariant(),
        Title = req.Title.Trim(),
        ModuleName = req.ModuleName.Trim().ToUpperInvariant(),
        RequirementCode = req.RequirementCode,
        TestType = req.TestType.Trim().ToUpperInvariant(),
        Priority = req.Priority.Trim().ToUpperInvariant(),
        RiskLevel = req.RiskLevel.Trim().ToUpperInvariant(),
        AdapterKey = req.AdapterKey.Trim(),
        AdapterConfig = req.AdapterConfig,
        ExpectedOutcome = req.ExpectedOutcome.Trim(),
        Status = string.IsNullOrWhiteSpace(req.Status) ? "APPROVED" : req.Status.Trim().ToUpperInvariant(),
        Author = principal.Username
    };
    var ver = new TestCaseVersionRecord
    {
        TestCaseId = tc.TestCaseId,
        VersionNo = 1,
        SnapshotJson = JsonSerializer.Serialize(tc),
        CreatedBy = principal.Username
    };
    await repo.SaveTestCaseAsync(tc, ver);
    return Results.Ok(new { success = true, data = tc });
});

app.MapGet("/api/qa/suites", async (HttpContext ctx, IQaRepository repo) =>
{
    if (EnforcePermission(ctx, QaPermissions.TestCaseView, out _) is { } denied) return denied;
    return Results.Ok(new { success = true, data = await repo.GetTestSuitesAsync() });
});

app.MapPost("/api/qa/suites", async (HttpContext ctx, CreateSuiteRequest req, IQaRepository repo) =>
{
    if (EnforcePermission(ctx, QaPermissions.TestPlanManage, out _) is { } denied) return denied;
    var suite = new TestSuiteItem
    {
        SuiteCode = req.SuiteCode.Trim().ToUpperInvariant(),
        SuiteName = req.SuiteName.Trim(),
        SuiteType = req.SuiteType.Trim().ToUpperInvariant(),
        RequiredEnvTier = req.RequiredEnvTier.Trim().ToUpperInvariant(),
        TestCaseIds = req.TestCaseIds
    };
    await repo.SaveTestSuiteAsync(suite);
    return Results.Ok(new { success = true, data = suite });
});

// Module 07 — Test Runs (Enqueue or Synchronous Execute with EnvironmentGuard)
app.MapGet("/api/qa/runs", async (HttpContext ctx, IQaRepository repo) =>
{
    if (EnforcePermission(ctx, QaPermissions.DashboardView, out _) is { } denied) return denied;
    return Results.Ok(new { success = true, data = await repo.GetTestRunsAsync() });
});

app.MapGet("/api/qa/runs/{runId:guid}", async (HttpContext ctx, Guid runId, IQaRepository repo) =>
{
    if (EnforcePermission(ctx, QaPermissions.DashboardView, out _) is { } denied) return denied;
    var run = await repo.GetTestRunByIdAsync(runId);
    if (run == null) return Results.NotFound(new { success = false, message = "TestRun not found." });
    var results = await repo.GetResultsByRunAsync(runId);
    var evidence = await repo.GetEvidenceByRunAsync(runId);
    return Results.Ok(new { success = true, data = new { run, results, evidence } });
});

app.MapPost("/api/qa/runs", async (HttpContext ctx, TriggerRunRequest req, IQaRepository repo, TestExecutionOrchestrator orchestrator, ConcurrentDictionary<Guid, CancellationTokenSource> cancels) =>
{
    if (EnforcePermission(ctx, QaPermissions.ExecutionRun, out var principal) is { } denied) return denied;

    var env = await repo.GetEnvironmentByIdAsync(req.EnvironmentId);
    if (env == null)
        return Results.BadRequest(new { success = false, message = "Target EnvironmentId does not exist." });

    // Pre-flight Fail-Closed EnvironmentGuard check BEFORE creating or running ANY job
    var allCases = await repo.GetTestCasesAsync();
    var selectedIds = new HashSet<Guid>(req.TestCaseIds ?? new());
    if (req.SuiteId.HasValue)
    {
        var suite = (await repo.GetTestSuitesAsync()).FirstOrDefault(s => s.SuiteId == req.SuiteId.Value);
        if (suite != null) foreach (var cid in suite.TestCaseIds) selectedIds.Add(cid);
    }
    foreach (var tc in allCases.Where(c => selectedIds.Contains(c.TestCaseId)))
    {
        var isMut = tc.TestType is "DESTRUCTIVE" or "LOAD" or "CHAOS" or "CONCURRENCY_WRITE" or "MUTATING";
        var guard = EnvironmentGuard.Evaluate(env, tc.TestType, principal, isMut);
        if (!guard.IsAllowed)
        {
            await repo.WriteAuditAsync(new QaAuditLogRecord
            {
                Actor = principal.Username, ActorRole = principal.Role,
                ActionType = "ENV_GUARD_BLOCKED", TargetType = "ENVIRONMENT", TargetId = env.EnvCode,
                Outcome = "BLOCKED", DetailsJson = JsonSerializer.Serialize(new { tc.CaseCode, tc.TestType, guard.Reason })
            });
            return Results.Json(new { success = false, errorCode = "ERR_ENV_GUARD_BLOCKED", message = guard.Reason }, statusCode: 403);
        }
    }

    var run = new TestRunRecord
    {
        RunCode = $"RUN-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(100, 999)}",
        SuiteId = req.SuiteId,
        TestCaseIds = req.TestCaseIds ?? new(),
        EnvironmentId = env.EnvironmentId,
        EnvironmentCode = env.EnvCode,
        ExecutionMode = "MANUAL",
        State = TestRunState.QUEUED,
        CommitHash = req.CommitHash ?? "workspace-local",
        CorrelationId = ctx.Request.Headers["X-Correlation-Id"].FirstOrDefault() ?? $"QA-{Guid.NewGuid():N}",
        TriggeredBy = principal.Username
    };
    await repo.SaveTestRunAsync(run);
    await repo.WriteAuditAsync(new QaAuditLogRecord
    {
        Actor = principal.Username,
        ActorRole = principal.Role,
        ActionType = "TEST_RUN_TRIGGERED",
        TargetType = "TEST_RUN",
        TargetId = run.TestRunId.ToString(),
        Outcome = "SUCCESS",
        CorrelationId = run.CorrelationId,
        DetailsJson = JsonSerializer.Serialize(new { run.RunCode, env.EnvCode, req.SuiteId, req.ExecuteSynchronously })
    });

    if (req.ExecuteSynchronously)
    {
        using var cts = new CancellationTokenSource();
        cancels[run.TestRunId] = cts;
        try
        {
            var finished = await orchestrator.ExecuteRunAsync(run.TestRunId, principal, 1, cts.Token);
            var results = await repo.GetResultsByRunAsync(run.TestRunId);
            var evidence = await repo.GetEvidenceByRunAsync(run.TestRunId);
            return Results.Ok(new { success = true, data = new { run = finished, results, evidence } });
        }
        finally
        {
            cancels.TryRemove(run.TestRunId, out _);
        }
    }

    await repo.EnqueueJobAsync(new ExecutionJobItem { TestRunId = run.TestRunId, Priority = 10 });
    return Results.Accepted($"/api/qa/runs/{run.TestRunId}", new { success = true, data = run });
});

app.MapPost("/api/qa/runs/{runId:guid}/cancel", async (HttpContext ctx, Guid runId, IQaRepository repo, ConcurrentDictionary<Guid, CancellationTokenSource> cancels) =>
{
    if (EnforcePermission(ctx, QaPermissions.ExecutionCancel, out var principal) is { } denied) return denied;
    if (cancels.TryGetValue(runId, out var cts)) cts.Cancel();
    var run = await repo.GetTestRunByIdAsync(runId);
    if (run != null && TestRunStateMachine.CanTransition(run.State, TestRunState.CANCELLED))
    {
        run.State = TestRunState.CANCELLED;
        run.CurrentPhase = "CANCELLED";
        run.FinishedAtUtc = DateTime.UtcNow;
        await repo.SaveTestRunAsync(run);
    }
    await repo.WriteAuditAsync(new QaAuditLogRecord { Actor = principal.Username, ActorRole = principal.Role, ActionType = "TEST_RUN_CANCELLED", TargetType = "TEST_RUN", TargetId = runId.ToString(), Outcome = "SUCCESS" });
    return Results.Ok(new { success = true, data = new { runId, state = "CANCELLED" } });
});

// Module 18 — Defect Management
app.MapGet("/api/qa/defects", async (HttpContext ctx, IQaRepository repo) =>
{
    if (EnforcePermission(ctx, QaPermissions.DashboardView, out _) is { } denied) return denied;
    return Results.Ok(new { success = true, data = await repo.GetDefectsAsync() });
});

app.MapPost("/api/qa/defects", async (HttpContext ctx, CreateDefectRequest req, IQaRepository repo) =>
{
    if (EnforcePermission(ctx, QaPermissions.DefectManage, out var principal) is { } denied) return denied;
    var fp = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{req.ModuleName}|{req.Title}".ToLowerInvariant())))[..16];
    var defect = await repo.CreateOrDeduplicateDefectAsync(new DefectRecord
    {
        DefectCode = $"DEF-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}",
        Fingerprint = fp,
        Title = req.Title.Trim(),
        ModuleName = req.ModuleName.Trim().ToUpperInvariant(),
        Severity = req.Severity.Trim().ToUpperInvariant(),
        Priority = req.Priority.Trim().ToUpperInvariant(),
        Category = req.Category.Trim().ToUpperInvariant(),
        TestRunId = req.TestRunId,
        TestCaseCode = req.TestCaseCode,
        ExpectedText = req.ExpectedText,
        ActualText = req.ActualText,
        RecommendedFix = req.RecommendedFix,
        CreatedBy = principal.Username
    });
    return Results.Ok(new { success = true, data = defect });
});

app.MapPatch("/api/qa/defects/{defectId:guid}/status", async (HttpContext ctx, Guid defectId, UpdateDefectStatusRequest req, IQaRepository repo) =>
{
    var perm = req.Status.Equals("VERIFIED", StringComparison.OrdinalIgnoreCase) ? QaPermissions.DefectVerify : QaPermissions.DefectManage;
    if (EnforcePermission(ctx, perm, out var principal) is { } denied) return denied;
    var updated = await repo.UpdateDefectStatusAsync(defectId, req.Status);
    if (updated == null) return Results.NotFound(new { success = false, message = "Defect not found." });
    await repo.WriteAuditAsync(new QaAuditLogRecord { Actor = principal.Username, ActorRole = principal.Role, ActionType = "DEFECT_STATUS_CHANGE", TargetType = "DEFECT", TargetId = defectId.ToString(), Outcome = "SUCCESS", DetailsJson = JsonSerializer.Serialize(new { req.Status, req.Note }) });
    return Results.Ok(new { success = true, data = updated });
});

// Module 24 — Verified Evidence Download (SHA-256 Integrity Check)
app.MapGet("/api/qa/evidence/{evidenceId:guid}", async (HttpContext ctx, Guid evidenceId, IEvidenceStore store) =>
{
    if (EnforcePermission(ctx, QaPermissions.EvidenceView, out _) is { } denied) return denied;
    var loaded = await store.ReadVerifiedAsync(evidenceId);
    if (loaded == null) return Results.NotFound(new { success = false, message = "Evidence not found." });
    var ctType = Path.GetExtension(loaded.Value.Meta.FileName).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".json" => "application/json",
        ".zip" => "application/zip",
        ".xml" or ".trx" => "application/xml",
        _ => "application/octet-stream"
    };
    return Results.File(loaded.Value.Bytes, ctType, loaded.Value.Meta.FileName);
});

// Module 21 — Release Quality Gate Evaluation
app.MapPost("/api/qa/gates/evaluate", async (HttpContext ctx, EvaluateGateRequest req, IQaRepository repo) =>
{
    if (EnforcePermission(ctx, QaPermissions.QualityGateManage, out var principal) is { } denied) return denied;
    var defects = await repo.GetDefectsAsync();
    var results = await repo.GetAllResultsAsync();
    var eval = QualityGateEvaluator.Evaluate(new QualityGateInput
    {
        ReleaseTag = req.ReleaseTag,
        EvaluatedBy = principal.Username,
        MinPassRatePercent = req.MinPassRatePercent,
        Defects = defects,
        LatestResults = results,
        RequiredCriticalCaseCodes = req.RequiredCriticalCaseCodes ?? new List<string>()
    });
    await repo.SaveGateEvaluationAsync(eval);
    await repo.WriteAuditAsync(new QaAuditLogRecord { Actor = principal.Username, ActorRole = principal.Role, ActionType = "QUALITY_GATE_EVALUATED", TargetType = "RELEASE", TargetId = eval.ReleaseTag, Outcome = "SUCCESS", DetailsJson = JsonSerializer.Serialize(new { eval.Verdict, eval.OpenBlockerCount, eval.OpenCriticalCount }) });
    return Results.Ok(new { success = true, data = eval });
});

app.MapGet("/api/qa/gates", async (HttpContext ctx, IQaRepository repo) =>
{
    if (EnforcePermission(ctx, QaPermissions.ReportView, out _) is { } denied) return denied;
    return Results.Ok(new { success = true, data = await repo.GetGateEvaluationsAsync() });
});

// Audit Logs
app.MapGet("/api/qa/audit-logs", async (HttpContext ctx, IQaRepository repo, int top = 100) =>
{
    if (EnforcePermission(ctx, QaPermissions.AuditView, out _) is { } denied) return denied;
    return Results.Ok(new { success = true, data = await repo.GetAuditLogsAsync(top) });
});

// ============================================================================
// v3.0 ADVANCED TEST CASE & MULTI-LAYER VALIDATION ENGINE ENDPOINTS
// ============================================================================

app.MapPost("/api/qa/advanced/generate-cases", async (
    HttpContext ctx,
    ApiContractTestCaseGenerator gen,
    AdvancedQaStateStore store,
    IQaRepository repo,
    ILiveExecutionHub hub,
    int maxPerModule = 6) =>
{
    if (EnforcePermission(ctx, QaPermissions.TestCaseCreate, out var principal) is { } denied) return denied;
    var summary = gen.GenerateFromWorkspace(workspaceRoot, Math.Clamp(maxPerModule, 1, 20));
    await store.SaveGeneratedCasesAsync(summary.Candidates, summary.DataAnnotationsFound, summary.SqlConstraintsFound);
    hub.PublishLog(new LiveExecutionLogEntry
    {
        Level = "INFO",
        Step = "ADVANCED_TEST_GEN",
        Message = $"Generated {summary.Candidates.Count} multi-layer test cases from {summary.ControllersScanned} controllers ({summary.EndpointsParsed} endpoints), {summary.DtoFilesScanned} DTO files ({summary.DataAnnotationsFound} DataAnnotations!), {summary.SqlConstraintsFound} SQL constraints.",
        Result = "SUCCESS"
    });
    await repo.WriteAuditAsync(new QaAuditLogRecord
    {
        Actor = principal.Username, ActorRole = principal.Role,
        ActionType = "ADVANCED_GENERATE_CASES", TargetType = "ERP_WORKSPACE", TargetId = workspaceRoot, Outcome = "SUCCESS",
        DetailsJson = JsonSerializer.Serialize(new { generated = summary.Candidates.Count, summary.ControllersScanned, summary.EndpointsParsed, summary.DataAnnotationsFound, summary.SqlConstraintsFound })
    });
    return Results.Ok(new { success = true, data = summary });
});

app.MapGet("/api/qa/advanced/generated-cases", async (
    HttpContext ctx,
    ApiContractTestCaseGenerator gen,
    AdvancedQaStateStore store,
    string? module,
    string? technique) =>
{
    if (EnforcePermission(ctx, QaPermissions.TestCaseView, out _) is { } denied) return denied;
    var snap = store.GetSnapshot();
    if (snap.GeneratedCases.Count == 0)
    {
        var summary = gen.GenerateFromWorkspace(workspaceRoot, 6);
        await store.SaveGeneratedCasesAsync(summary.Candidates, summary.DataAnnotationsFound, summary.SqlConstraintsFound);
        snap = store.GetSnapshot();
    }
    IEnumerable<GeneratedTestCaseCandidate> q = snap.GeneratedCases;
    if (!string.IsNullOrWhiteSpace(module)) q = q.Where(c => c.ModuleName.Equals(module, StringComparison.OrdinalIgnoreCase));
    if (!string.IsNullOrWhiteSpace(technique)) q = q.Where(c => c.DesignTechnique.Equals(technique, StringComparison.OrdinalIgnoreCase));
    return Results.Ok(new
    {
        success = true,
        data = new
        {
            total = snap.GeneratedCases.Count,
            lastGeneratedAtUtc = snap.LastGeneratedAtUtc,
            dataAnnotationsFound = snap.LastDataAnnotationsFound,
            sqlConstraintsFound = snap.LastSqlConstraintsFound,
            cases = q.ToList()
        }
    });
});

app.MapGet("/api/qa/advanced/validation-payloads", (HttpContext ctx) =>
{
    if (EnforcePermission(ctx, QaPermissions.DashboardView, out _) is { } denied) return denied;
    return Results.Ok(new { success = true, data = InputValidationPayloadLibrary.GetAllPayloads() });
});

app.MapPost("/api/qa/advanced/boundary-values", (HttpContext ctx, BoundaryGenRequest req) =>
{
    if (EnforcePermission(ctx, QaPermissions.DashboardView, out _) is { } denied) return denied;
    var result = string.Equals(req.Kind, "string", StringComparison.OrdinalIgnoreCase)
        ? InputValidationPayloadLibrary.GenerateStringLengthBoundaries(req.FieldName, (int)req.Min, (int)req.Max)
        : InputValidationPayloadLibrary.GenerateNumericBoundaries(req.FieldName, req.Min, req.Max, req.DecimalScale);
    return Results.Ok(new { success = true, data = result });
});

app.MapGet("/api/qa/advanced/business-rules", (HttpContext ctx, BusinessRuleRegistryService brs, string? module) =>
{
    if (EnforcePermission(ctx, QaPermissions.DashboardView, out _) is { } denied) return denied;
    var rules = brs.GetAllRules(module);
    return Results.Ok(new
    {
        success = true,
        data = new
        {
            total = rules.Count,
            conflicts = rules.Count(r => r.HasRequirementConflict),
            rules
        }
    });
});

app.MapGet("/api/qa/advanced/business-rules/{ruleCode}/impact", (HttpContext ctx, string ruleCode, BusinessRuleRegistryService brs) =>
{
    if (EnforcePermission(ctx, QaPermissions.DashboardView, out _) is { } denied) return denied;
    return Results.Ok(new { success = true, data = brs.AnalyzeImpactOfRuleChange(ruleCode) });
});

app.MapGet("/api/qa/advanced/state-machines", (HttpContext ctx, StateMachineTestingEngine sm) =>
{
    if (EnforcePermission(ctx, QaPermissions.DashboardView, out _) is { } denied) return denied;
    var models = sm.GetAllStateMachines();
    return Results.Ok(new
    {
        success = true,
        data = new
        {
            totalEntities = models.Count,
            totalStates = models.Sum(m => m.States.Count),
            totalTransitions = models.Sum(m => m.Transitions.Count),
            models
        }
    });
});

app.MapPost("/api/qa/advanced/state-machines/evaluate", async (
    HttpContext ctx,
    StateTransitionEvalRequest req,
    StateMachineTestingEngine sm,
    AdvancedQaStateStore store) =>
{
    if (EnforcePermission(ctx, QaPermissions.ExecutionRun, out _) is { } denied) return denied;
    var (allowed, matchedRule, reason) = sm.EvaluateTransition(req.EntityName, req.FromState, req.ToState);
    var assertion = AdvancedAssertionEngine.Evaluate(
        Guid.NewGuid(),
        $"SM-{req.EntityName}-{req.FromState}-{req.ToState}",
        new AssertionSpec
        {
            ValidationCategory = ValidationCategory.V07_STATE_TRANSITION,
            Target = $"{req.EntityName}:{req.FromState}->{req.ToState}",
            Operator = AssertionOperator.StateTransitionValid,
            ExpectedValue = req.ExpectAllowed.ToString(),
            IsMandatory = true
        },
        allowed == req.ExpectAllowed,
        $"state-machine:{req.EntityName}");
    await store.AddAssertionsAsync(new[] { assertion });
    return Results.Ok(new { success = true, data = new { allowed, matchedRule, reason, assertion } });
});

app.MapPost("/api/qa/advanced/reconcile", async (
    HttpContext ctx,
    DataReconciliationEngine recon,
    AdvancedQaStateStore store,
    ILiveExecutionHub hub,
    IQaRepository repo,
    bool pollEventual = false) =>
{
    if (EnforcePermission(ctx, QaPermissions.ExecutionRun, out var principal) is { } denied) return denied;
    var report = await recon.ExecuteReadOnlyReconciliationAsync(null, null, pollEventual, ctx.RequestAborted);
    await store.AddReconciliationAsync(report);

    var assertionList = report.Items.Select(item =>
    {
        var cat = item.Domain switch
        {
            "FINANCIAL" => ValidationCategory.V08_FINANCIAL,
            "INVENTORY" => ValidationCategory.V09_INVENTORY,
            "EVENT" => ValidationCategory.V12_EVENT,
            "AUDIT" => ValidationCategory.V15_AUDIT,
            _ => ValidationCategory.V05_DATABASE
        };
        var op = item.CheckCode.Contains("ORPHAN") ? AssertionOperator.NoOrphan
            : item.CheckCode.Contains("DUP") ? AssertionOperator.NoDuplicate
            : item.CheckCode.Contains("RLS") ? AssertionOperator.TenantIsolation
            : AssertionOperator.RowCount;

        return new DetailedAssertionResult
        {
            TestRunId = report.ReconciliationId,
            TestCaseId = item.CheckCode,
            ValidationCategory = cat,
            Target = item.Target,
            Operator = op,
            ExpectedValue = item.ExpectedDeltaOrInvariant,
            ActualValue = item.ActualDeltaOrValue,
            Status = item.Passed ? TestResultStatus.PASS : TestResultStatus.FAIL,
            IsMandatory = true,
            DurationMs = report.DurationMs / Math.Max(1, report.Items.Count),
            EvidenceReference = $"reconciliation:{report.ReconciliationId:N}",
            FailureMessage = item.Passed ? null : item.Detail
        };
    }).ToList();

    await store.AddAssertionsAsync(assertionList);
    hub.PublishLog(new LiveExecutionLogEntry
    {
        Level = report.Passed ? "PASS" : "WARN",
        Step = "CROSS_DB_RECONCILIATION",
        Message = $"Read-Only Cross-DB Reconciliation finished in {report.DurationMs}ms: {report.Items.Count(i => i.Passed)}/{report.Items.Count} passed, {report.Discrepancies.Count} discrepancies detected.",
        Result = report.Passed ? "PASS" : "FAIL"
    });
    await repo.WriteAuditAsync(new QaAuditLogRecord
    {
        Actor = principal.Username, ActorRole = principal.Role,
        ActionType = "CROSS_DB_RECONCILE", TargetType = "SQL_SHARED_READONLY", TargetId = report.ReconciliationId.ToString(),
        Outcome = report.Passed ? "PASS" : "DISCREPANCIES_FOUND"
    });
    return Results.Ok(new { success = true, data = new { report, assertions = assertionList } });
});

app.MapGet("/api/qa/advanced/reconciliations", (HttpContext ctx, AdvancedQaStateStore store) =>
{
    if (EnforcePermission(ctx, QaPermissions.DashboardView, out _) is { } denied) return denied;
    return Results.Ok(new { success = true, data = store.GetSnapshot().Reconciliations });
});

app.MapPost("/api/qa/advanced/assertions/evaluate", async (
    HttpContext ctx,
    BatchAssertionEvalRequest req,
    AdvancedQaStateStore store) =>
{
    if (EnforcePermission(ctx, QaPermissions.ExecutionRun, out _) is { } denied) return denied;
    var runId = req.TestRunId ?? Guid.NewGuid();
    var results = new List<DetailedAssertionResult>();
    foreach (var item in req.Items)
    {
        results.Add(AdvancedAssertionEngine.Evaluate(runId, req.TestCaseId, item.Spec, item.ActualValue, item.EvidenceReference, item.BeforeValue));
    }
    var overallVerdict = AdvancedAssertionEngine.ComputeOverallVerdict(results);
    await store.AddAssertionsAsync(results);
    return Results.Ok(new { success = true, data = new { testRunId = runId, testCaseId = req.TestCaseId, overallVerdict, assertions = results } });
});

app.MapGet("/api/qa/advanced/assertions", (HttpContext ctx, AdvancedQaStateStore store, string? category, string? status, int top = 150) =>
{
    if (EnforcePermission(ctx, QaPermissions.DashboardView, out _) is { } denied) return denied;
    IEnumerable<DetailedAssertionResult> q = store.GetSnapshot().Assertions;
    if (!string.IsNullOrWhiteSpace(category)) q = q.Where(a => a.ValidationCategory.ToString().Equals(category, StringComparison.OrdinalIgnoreCase));
    if (!string.IsNullOrWhiteSpace(status)) q = q.Where(a => a.Status.ToString().Equals(status, StringComparison.OrdinalIgnoreCase));
    return Results.Ok(new { success = true, data = q.Take(Math.Clamp(top, 1, 500)).ToList() });
});

app.MapPost("/api/qa/advanced/techniques/run", async (
    HttpContext ctx,
    AdvancedQaStateStore store,
    ILiveExecutionHub hub) =>
{
    if (EnforcePermission(ctx, QaPermissions.ExecutionRun, out _) is { } denied) return denied;
    var runId = Guid.NewGuid();

    // 1. Pairwise with High-Risk Override
    var factors = new Dictionary<string, List<string>>
    {
        ["Channel"] = new() { "POS", "WEB_STOREFRONT", "B2B_PORTAL" },
        ["Payment"] = new() { "COD", "VNPAY", "MOMO", "BANK_TRANSFER" },
        ["DiscountType"] = new() { "NONE", "PERCENT_10", "VOUCHER_FIXED", "LOYALTY_POINTS" },
        ["Role"] = new() { "CASHIER", "SALES_MANAGER", "CUSTOMER" }
    };
    var highRisk = new List<Dictionary<string, string>>
    {
        new() { ["Channel"] = "WEB_STOREFRONT", ["Payment"] = "VNPAY", ["DiscountType"] = "LOYALTY_POINTS", ["Role"] = "CUSTOMER" },
        new() { ["Channel"] = "POS", ["Payment"] = "COD", ["DiscountType"] = "PERCENT_10", ["Role"] = "CASHIER" }
    };
    var pairwiseMatrix = AdvancedTestingTechniquesEngine.GeneratePairwiseWithHighRiskOverride(factors, highRisk);

    // 2. Property-Based Testing (100 deterministic seeded trials)
    var (propPassed, propTrials, propViolations) = AdvancedTestingTechniquesEngine.RunPropertyBasedFinancialAndInventoryTests(100, seed: 20261129);

    // 3. Metamorphic Testing (Order line permutation invariance)
    var (metaPassed, metaDetail) = AdvancedTestingTechniquesEngine.RunMetamorphicOrderPermutationTest();

    // 4. Differential Testing (VAT Formula 0.10 vs 10% BUG-FIN-03 detector)
    var (diffDetected, diffDetail) = AdvancedTestingTechniquesEngine.RunDifferentialFormulaVatTest();

    // 5. Bounded Fuzzing (safe non-destructive input generator)
    var fuzzSamples = AdvancedTestingTechniquesEngine.GenerateBoundedFuzzInputs(15);

    var recorded = new List<DetailedAssertionResult>
    {
        AdvancedAssertionEngine.Evaluate(runId, "TECH-PROPERTY-100", new AssertionSpec { ValidationCategory = ValidationCategory.V08_FINANCIAL, Target = "PropertyBased.FinancialAndInventory(100 trials)", Operator = AssertionOperator.Equals, ExpectedValue = "True" }, propPassed, "technique:property-based"),
        AdvancedAssertionEngine.Evaluate(runId, "TECH-METAMORPHIC-01", new AssertionSpec { ValidationCategory = ValidationCategory.V04_BUSINESS_RULE, Target = "Metamorphic.OrderPermutationInvariance", Operator = AssertionOperator.Equals, ExpectedValue = "True" }, metaPassed, "technique:metamorphic"),
        AdvancedAssertionEngine.Evaluate(runId, "TECH-DIFF-VAT-BUG-FIN-03", new AssertionSpec { ValidationCategory = ValidationCategory.V08_FINANCIAL, Target = "Differential.VatRate(0.10 vs 10%)", Operator = AssertionOperator.Equals, ExpectedValue = "False" }, diffDetected, "technique:differential")
    };
    await store.AddAssertionsAsync(recorded);

    hub.PublishLog(new LiveExecutionLogEntry
    {
        Level = "INFO",
        Step = "ADVANCED_TECHNIQUES",
        Message = $"Executed Pairwise ({pairwiseMatrix.Count} combos), Property-Based ({propTrials} trials, passed={propPassed}), Metamorphic (passed={metaPassed}), Differential VAT (BUG-FIN-03 discrepancyDetected={diffDetected}), Bounded Fuzz ({fuzzSamples.Count} safe inputs).",
        Result = "COMPLETED"
    });

    return Results.Ok(new
    {
        success = true,
        data = new
        {
            pairwise = new { combinationCount = pairwiseMatrix.Count, highRiskPreserved = highRisk.Count, matrix = pairwiseMatrix },
            propertyBased = new { passed = propPassed, trials = propTrials, violations = propViolations },
            metamorphic = new { passed = metaPassed, detail = metaDetail },
            differential = new { discrepancyDetected = diffDetected, detail = diffDetail, catchesBug = "BUG-FIN-03" },
            boundedFuzz = new { count = fuzzSamples.Count, samples = fuzzSamples },
            assertions = recorded
        }
    });
});

app.MapGet("/api/qa/advanced/coverage-intelligence", async (
    HttpContext ctx,
    IQaRepository repo,
    AdvancedQaStateStore store,
    ApiContractTestCaseGenerator gen,
    BusinessRuleRegistryService brs,
    StateMachineTestingEngine sm,
    IntelligentCoverageAnalyzer analyzer) =>
{
    if (EnforcePermission(ctx, QaPermissions.ReportView, out _) is { } denied) return denied;
    var snap = store.GetSnapshot();
    if (snap.GeneratedCases.Count == 0)
    {
        var summary = gen.GenerateFromWorkspace(workspaceRoot, 6);
        await store.SaveGeneratedCasesAsync(summary.Candidates, summary.DataAnnotationsFound, summary.SqlConstraintsFound);
        snap = store.GetSnapshot();
    }
    var catalog = await repo.GetCatalogAsync();
    var cases = await repo.GetTestCasesAsync();
    var results = await repo.GetAllResultsAsync();
    var report = analyzer.Analyze(catalog, cases, results, snap.GeneratedCases, brs.GetAllRules(), sm.GetAllStateMachines(), snap.Assertions);
    return Results.Ok(new { success = true, data = report });
});

app.MapGet("/api/qa/advanced/regression-candidates", (HttpContext ctx, IntelligentDefectAndRegressionService regSvc) =>
{
    if (EnforcePermission(ctx, QaPermissions.DashboardView, out _) is { } denied) return denied;
    var candidates = regSvc.GetConfirmedBugRegressionCandidates();
    return Results.Ok(new
    {
        success = true,
        data = new
        {
            total = candidates.Count,
            executableNow = candidates.Count(c => c.IsExecutableNow),
            blocked = candidates.Count(c => !c.IsExecutableNow),
            candidates
        }
    });
});

app.Run();

public sealed record BoundaryGenRequest(string FieldName, decimal Min, decimal Max, int DecimalScale = 2, string Kind = "numeric");
public sealed record StateTransitionEvalRequest(string EntityName, string FromState, string ToState, bool ExpectAllowed = true);
public sealed record SingleAssertionEvalInput(AssertionSpec Spec, string? ActualValue, string? BeforeValue = null, string? EvidenceReference = null);
public sealed record BatchAssertionEvalRequest(string TestCaseId, List<SingleAssertionEvalInput> Items, Guid? TestRunId = null);

/// <summary>
/// Section 6 — Startup-Aware Autonomous Execution Worker:
/// Auto-registers capabilities, recovers interrupted jobs, checks ERP System Health,
/// runs optional safe AutoStartSmokeTest, processes queued jobs, and drives Continuous QA.
/// </summary>
public sealed class QaBackgroundExecutionWorker : BackgroundService
{
    private readonly IQaRepository _repo;
    private readonly AllowlistedRunnerRegistry _registry;
    private readonly TestExecutionOrchestrator _orchestrator;
    private readonly AutonomousQaOrchestrator _autonomous;
    private readonly SystemHealthProbeService _healthProbe;
    private readonly ILiveExecutionHub _liveHub;
    private readonly IConfiguration _config;
    private readonly ConcurrentDictionary<Guid, CancellationTokenSource> _cancels;
    private readonly ILogger<QaBackgroundExecutionWorker> _logger;
    private readonly string _workerId = $"qa-api-worker-{Environment.MachineName}-{Environment.ProcessId}";
    private int _completedJobs = 0;

    public QaBackgroundExecutionWorker(
        IQaRepository repo,
        AllowlistedRunnerRegistry registry,
        TestExecutionOrchestrator orchestrator,
        AutonomousQaOrchestrator autonomous,
        SystemHealthProbeService healthProbe,
        ILiveExecutionHub liveHub,
        IConfiguration config,
        ConcurrentDictionary<Guid, CancellationTokenSource> cancels,
        ILogger<QaBackgroundExecutionWorker> logger)
    {
        _repo = repo;
        _registry = registry;
        _orchestrator = orchestrator;
        _autonomous = autonomous;
        _healthProbe = healthProbe;
        _liveHub = liveHub;
        _config = config;
        _cancels = cancels;
        _logger = logger;
    }

    private async Task HeartbeatAsync(string status, Guid? runId = null, string? step = null)
    {
        var browser = HostCapabilityProbe.DetectBrowserPath();
        var reg = new WorkerRegistration
        {
            WorkerId = _workerId,
            HostName = Environment.MachineName,
            ProcessId = Environment.ProcessId,
            WorkerRole = "EMBEDDED_API_WORKER",
            Status = status,
            Capabilities = _registry.ListAdapters().Select(a => a.AdapterKey).ToList(),
            BrowserDetected = browser != null,
            BrowserPath = browser,
            K6Installed = HostCapabilityProbe.IsExecutableInPath("k6"),
            CurrentRunId = runId,
            CurrentStep = step,
            CompletedJobs = _completedJobs,
            LastHeartbeatUtc = DateTime.UtcNow
        };
        await _repo.UpsertWorkerAsync(reg);
        _liveHub.BroadcastEvent("worker", reg);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // 1. Register Worker immediately on startup
        await HeartbeatAsync("ONLINE", null, "Startup initialization");
        _liveHub.PublishLog(new LiveExecutionLogEntry
        {
            Level = "INFO",
            WorkerId = _workerId,
            Step = "WORKER_STARTUP",
            Message = $"QA Execution Worker '{_workerId}' ONLINE with {_registry.ListAdapters().Count} allowlisted runners (Browser={(HostCapabilityProbe.DetectBrowserPath() != null ? "YES" : "NO")}, k6={(HostCapabilityProbe.IsExecutableInPath("k6") ? "YES" : "NO")}).",
            Result = "ONLINE"
        });

        // 2. Recover interrupted jobs from previous crash/restart
        var recovered = await _repo.RecoverInterruptedJobsAsync();
        if (recovered > 0)
        {
            _liveHub.PublishLog(new LiveExecutionLogEntry
            {
                Level = "WARN",
                WorkerId = _workerId,
                Step = "CRASH_RECOVERY",
                Message = $"Recovered {recovered} interrupted execution job(s) after restart.",
                Result = "RECOVERED"
            });
        }

        // 3. Startup Safe System Health Probe
        try
        {
            var sqlHost = Environment.GetEnvironmentVariable("ERP_SQL_SERVER") ?? "localhost";
            var health = await _healthProbe.CheckAllAsync(sqlHost, stoppingToken);
            await _repo.SaveHealthSnapshotAsync(health);
            _liveHub.BroadcastEvent("health", health);
            _liveHub.PublishLog(new LiveExecutionLogEntry
            {
                Level = health.OfflineCount > 0 ? "WARN" : "PASS",
                WorkerId = _workerId,
                Step = "STARTUP_HEALTH_CHECK",
                Message = $"Startup Health Check complete: {health.OnlineCount}/{health.TotalChecked} components ONLINE. Blockers: {health.OfflineCount}.",
                Result = "INFO"
            });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Startup health probe warning.");
        }

        // 4. Optional AutoStartSmokeTest (runs once per fresh API startup when enabled & not paused)
        try
        {
            var autoStartSmoke = _config.GetValue<bool>("QaPlatform:AutoStartSmokeTest", true);
            var ctrl0 = await _repo.GetControlStateAsync();
            if (autoStartSmoke && !ctrl0.IsEmergencyStopped && !ctrl0.IsSchedulingPaused)
            {
                ctrl0.AutoStartSmokeExecuted = true;
                await _repo.SaveControlStateAsync(ctrl0);
                _liveHub.PublishLog(new LiveExecutionLogEntry
                {
                    Level = "INFO",
                    WorkerId = _workerId,
                    Step = "AUTO_START_SMOKE",
                    Message = "AutoStartSmokeTest=true — Automatically dispatching safe non-destructive QUICK_SMOKE verification.",
                    Result = "QUEUED"
                });
                await _autonomous.StartAutonomousRunAsync(
                    new StartAutonomousAuditRequest { Mode = "QUICK_SMOKE", ExecuteSynchronously = false, CommitHash = "startup-auto-smoke" },
                    new QaPrincipal("qa-startup-autobot", "QA_ARCHITECT"),
                    stoppingToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "AutoStartSmokeTest dispatch failed.");
        }

        // 5. Continuous Queue Processing + Scheduled Continuous QA Loop
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var ctrl = await _repo.GetControlStateAsync();
                    if (ctrl.IsEmergencyStopped || ctrl.IsSchedulingPaused)
                    {
                        await HeartbeatAsync("PAUSED", null, ctrl.IsEmergencyStopped ? "Emergency Stopped" : "Scheduling Paused");
                        await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                        continue;
                    }

                    // Trigger Continuous QA if enabled and interval elapsed
                    if (ctrl.ContinuousQaEnabled && (!ctrl.LastContinuousRunUtc.HasValue || (DateTime.UtcNow - ctrl.LastContinuousRunUtc.Value).TotalMinutes >= ctrl.ContinuousIntervalMinutes))
                    {
                        ctrl.LastContinuousRunUtc = DateTime.UtcNow;
                        await _repo.SaveControlStateAsync(ctrl);
                        await _autonomous.StartAutonomousRunAsync(
                            new StartAutonomousAuditRequest { Mode = "CONTINUOUS_QA", ExecuteSynchronously = false, CommitHash = "continuous-qa" },
                            new QaPrincipal("qa-scheduler", "QA_ARCHITECT"),
                            stoppingToken);
                    }

                    await HeartbeatAsync("ONLINE", null, "Polling execution queue");
                    var job = await _repo.AcquireNextJobAsync(_workerId, leaseSeconds: 180);
                    if (job != null)
                    {
                        using var linked = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                        _cancels[job.TestRunId] = linked;
                        await HeartbeatAsync("BUSY", job.TestRunId, $"Running job {job.JobId:N}");
                        try
                        {
                            var run = await _repo.GetTestRunByIdAsync(job.TestRunId);
                            var principal = new QaPrincipal(run?.TriggeredBy ?? "qa-worker", "QA_ARCHITECT");
                            var result = await _orchestrator.ExecuteRunAsync(job.TestRunId, principal, job.AttemptNo, linked.Token, workerId: _workerId);
                            await _repo.CompleteJobAsync(job.JobId, result.State == TestRunState.COMPLETED ? "COMPLETED" : "FAILED");
                            _completedJobs++;
                            await HeartbeatAsync("ONLINE", null, $"Finished run {result.RunCode}");
                        }
                        finally
                        {
                            _cancels.TryRemove(job.TestRunId, out _);
                        }
                        continue;
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "QA background worker loop error.");
                }

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }
        finally
        {
            try
            {
                await HeartbeatAsync("OFFLINE", null, "Shutting down");
            }
            catch (Exception shutEx)
            {
                _logger.LogWarning(shutEx, "QA background worker failed to publish OFFLINE heartbeat.");
            }
        }
    }
}
