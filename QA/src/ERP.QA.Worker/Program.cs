using ERP.QA.Application;
using ERP.QA.Contracts;
using ERP.QA.Domain.Entities;
using ERP.QA.Domain.Security;
using ERP.QA.Infrastructure;
using ERP.QA.RunnerAdapters;

var builder = Host.CreateApplicationBuilder(args);

var workspaceRoot = builder.Configuration["QaPlatform:WorkspaceRoot"];
if (string.IsNullOrWhiteSpace(workspaceRoot))
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir != null && !File.Exists(Path.Combine(dir.FullName, "deploy.manifest.json")))
        dir = dir.Parent;
    workspaceRoot = dir?.FullName ?? Directory.GetCurrentDirectory();
}
var artifactsRoot = Path.Combine(workspaceRoot, "QA", "artifacts");

builder.Services.AddHttpClient("QaProbe");
builder.Services.AddSingleton<ILiveExecutionHub, LiveExecutionHub>();
builder.Services.AddSingleton<IQaRepository>(_ => new JsonFileQaRepository(Path.Combine(artifactsRoot, "qa-state.json")));
builder.Services.AddSingleton<IEvidenceStore>(sp => new LocalEvidenceStore(sp.GetRequiredService<IQaRepository>(), artifactsRoot));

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
builder.Services.AddSingleton(sp => new TestExecutionOrchestrator(
    sp.GetRequiredService<IQaRepository>(),
    sp.GetRequiredService<AllowlistedRunnerRegistry>(),
    sp.GetRequiredService<IEvidenceStore>(),
    workspaceRoot,
    artifactsRoot,
    sp.GetRequiredService<ILiveExecutionHub>()));
builder.Services.AddHostedService<StandaloneQaRunnerWorker>();

var host = builder.Build();
host.Run();

public sealed class StandaloneQaRunnerWorker : BackgroundService
{
    private readonly IQaRepository _repo;
    private readonly AllowlistedRunnerRegistry _registry;
    private readonly TestExecutionOrchestrator _orchestrator;
    private readonly ILogger<StandaloneQaRunnerWorker> _logger;
    private readonly string _workerId = $"qa-standalone-worker-{Environment.MachineName}-{Environment.ProcessId}";

    public StandaloneQaRunnerWorker(
        IQaRepository repo,
        AllowlistedRunnerRegistry registry,
        TestExecutionOrchestrator orchestrator,
        ILogger<StandaloneQaRunnerWorker> logger)
    {
        _repo = repo;
        _registry = registry;
        _orchestrator = orchestrator;
        _logger = logger;
    }

    private Task HeartbeatAsync(string status, Guid? runId = null, string? step = null)
    {
        var browser = HostCapabilityProbe.DetectBrowserPath();
        return _repo.UpsertWorkerAsync(new WorkerRegistration
        {
            WorkerId = _workerId,
            HostName = Environment.MachineName,
            ProcessId = Environment.ProcessId,
            WorkerRole = "STANDALONE_WORKER",
            Status = status,
            Capabilities = _registry.ListAdapters().Select(a => a.AdapterKey).ToList(),
            BrowserDetected = browser != null,
            BrowserPath = browser,
            K6Installed = HostCapabilityProbe.IsExecutableInPath("k6"),
            CurrentRunId = runId,
            CurrentStep = step,
            LastHeartbeatUtc = DateTime.UtcNow
        });
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ERP QA Standalone Worker started: {WorkerId}", _workerId);
        try
        {
            try
            {
                await _repo.RecoverInterruptedJobsAsync();
                await HeartbeatAsync("ONLINE", null, "Polling job queue");
            }
            catch (Exception initEx)
            {
                _logger.LogError(initEx, "Standalone QA Worker startup recovery/heartbeat error — continuing into polling loop.");
            }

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

                    await HeartbeatAsync("ONLINE", null, "Idle — polling job queue");
                    var job = await _repo.AcquireNextJobAsync(_workerId, leaseSeconds: 180);
                    if (job != null)
                    {
                        await HeartbeatAsync("BUSY", job.TestRunId, $"Executing run {job.TestRunId:N}");
                        _logger.LogInformation("Worker {WorkerId} leased Job {JobId} for Run {RunId} (Attempt {Attempt})", _workerId, job.JobId, job.TestRunId, job.AttemptNo);
                        var run = await _repo.GetTestRunByIdAsync(job.TestRunId);
                        var principal = new QaPrincipal(run?.TriggeredBy ?? _workerId, "QA_ARCHITECT");
                        var finished = await _orchestrator.ExecuteRunAsync(job.TestRunId, principal, job.AttemptNo, stoppingToken, workerId: _workerId);
                        await _repo.CompleteJobAsync(job.JobId, finished.State == TestRunState.COMPLETED ? "COMPLETED" : "FAILED");
                        await HeartbeatAsync("ONLINE", null, $"Completed run {finished.RunCode}");
                        continue;
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Standalone QA Worker execution loop error.");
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
                _logger.LogWarning(shutEx, "Standalone QA Worker failed to record OFFLINE heartbeat during shutdown.");
            }
        }
    }
}
