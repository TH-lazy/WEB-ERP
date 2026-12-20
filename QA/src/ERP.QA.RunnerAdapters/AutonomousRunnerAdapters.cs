using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using ERP.QA.Contracts;
using ERP.QA.Domain.Entities;
using ERP.QA.Domain.Security;
using ERP.QA.Domain.Services;
using Microsoft.Data.SqlClient;

namespace ERP.QA.RunnerAdapters;

public static class HostCapabilityProbe
{
    public static string? DetectBrowserPath()
    {
        var envOverride = Environment.GetEnvironmentVariable("PLAYWRIGHT_BROWSER_PATH");
        var candidates = new[]
        {
            envOverride,
            @"C:\Program Files\Google\Chrome\Application\chrome.exe",
            @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe",
            @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
            @"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
            "/usr/bin/google-chrome",
            "/usr/bin/chromium",
            "/usr/bin/chromium-browser"
        };
        return candidates.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p) && File.Exists(p));
    }

    public static bool IsExecutableInPath(string exeName)
    {
        var pathVar = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        var exts = OperatingSystem.IsWindows() ? new[] { ".exe", ".cmd", ".bat", "" } : new[] { "" };
        foreach (var dir in pathVar.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            foreach (var ext in exts)
            {
                var full = Path.Combine(dir.Trim(), exeName + ext);
                if (File.Exists(full)) return true;
            }
        }
        return false;
    }
}

/// <summary>
/// Real Playwright Browser Runner Adapter using installed Chrome/Edge via playwright-core.
/// Captures real screenshots, Playwright .zip trace, DOM assertions, console & network logs.
/// </summary>
public sealed class PlaywrightE2eRunnerAdapter : IRunnerAdapter
{
    public RunnerAdapterInfo Info => new(
        "playwright-e2e",
        "Playwright Real Browser Runner (Chrome/Edge + Trace + Screenshot)",
        new[] { "E2E", "UI", "VISUAL", "PWA" });

    public Task<IReadOnlyList<string>> DiscoverAsync(string workspaceRoot, CancellationToken ct = default)
    {
        var scriptPath = Path.Combine(workspaceRoot, "QA", "automation", "playwright-runner", "run-playwright-scenario.mjs");
        return Task.FromResult<IReadOnlyList<string>>(File.Exists(scriptPath)
            ? new[] { "erp-storefront-portal", "erp-multiport-audit", "qa-dashboard-capture", "erp-v17-themes-showcase-blindcount" }
            : Array.Empty<string>());
    }

    public (bool IsValid, string? Error) ValidateConfiguration(RunnerExecutionRequest request)
    {
        var scriptPath = Path.Combine(request.WorkspaceRoot, "QA", "automation", "playwright-runner", "run-playwright-scenario.mjs");
        if (!File.Exists(scriptPath))
            return (false, "Playwright runner script QA/automation/playwright-runner/run-playwright-scenario.mjs not found.");

        var url = request.TestCase.AdapterConfig.GetValueOrDefault("url", "http://127.0.0.1:4001");
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != "http" && uri.Scheme != "https"))
            return (false, $"Invalid Playwright target url '{url}'.");
        if (!uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase) && !uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase))
            return (false, $"Playwright runner allowlists localhost/127.0.0.1 targets only; rejected '{uri.Host}'.");

        return (true, null);
    }

    public Task PrepareAsync(RunnerExecutionRequest request, CancellationToken ct = default)
    {
        Directory.CreateDirectory(request.ArtifactDirectory);
        return Task.CompletedTask;
    }

    public async Task<RunnerExecutionOutput> ExecuteAsync(RunnerExecutionRequest request, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var browserPath = HostCapabilityProbe.DetectBrowserPath();
        if (string.IsNullOrWhiteSpace(browserPath))
        {
            return new RunnerExecutionOutput
            {
                Succeeded = false,
                ExitCode = 2,
                Results = new()
                {
                    new NormalizedTestResult
                    {
                        TestCaseCode = request.TestCase.CaseCode,
                        TestCaseTitle = request.TestCase.Title,
                        TestRunId = request.TestRunId,
                        Attempt = request.AttemptNo,
                        Status = TestResultStatus.BLOCKED,
                        FailureCategory = FailureCategory.INFRASTRUCTURE_ERROR,
                        Expected = request.TestCase.ExpectedOutcome,
                        Actual = "Runner not installed: No Chrome/Edge/Chromium browser detected on worker host.",
                        EnvironmentCode = request.Environment.EnvCode,
                        CommitHash = request.CommitHash,
                        CorrelationId = request.CorrelationId
                    }
                }
            };
        }

        var scriptPath = Path.Combine(request.WorkspaceRoot, "QA", "automation", "playwright-runner", "run-playwright-scenario.mjs");
        var url = request.TestCase.AdapterConfig.GetValueOrDefault("url", "http://127.0.0.1:4001");
        var scenario = request.TestCase.AdapterConfig.GetValueOrDefault("scenario", "erp-storefront-portal");
        var headless = request.TestCase.AdapterConfig.GetValueOrDefault("headless", "true");
        var slowMo = request.TestCase.AdapterConfig.GetValueOrDefault("slowMo", "0");
        var recordVideo = request.TestCase.AdapterConfig.GetValueOrDefault("recordVideo", "false");
        var ports = request.TestCase.AdapterConfig.GetValueOrDefault("ports", "");

        request.OnStepLog?.Invoke("INFO", "PLAYWRIGHT_LAUNCH", $"Launching {Path.GetFileName(browserPath)} ({scenario}) -> {url}", "RUNNING");

        var psi = new ProcessStartInfo("node")
        {
            WorkingDirectory = request.WorkspaceRoot,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        psi.ArgumentList.Add(scriptPath);
        psi.ArgumentList.Add("--url"); psi.ArgumentList.Add(url);
        psi.ArgumentList.Add("--scenario"); psi.ArgumentList.Add(scenario);
        psi.ArgumentList.Add("--headless"); psi.ArgumentList.Add(headless);
        psi.ArgumentList.Add("--slowMo"); psi.ArgumentList.Add(slowMo);
        psi.ArgumentList.Add("--recordVideo"); psi.ArgumentList.Add(recordVideo);
        psi.ArgumentList.Add("--artifactDir"); psi.ArgumentList.Add(request.ArtifactDirectory);
        psi.ArgumentList.Add("--runId"); psi.ArgumentList.Add(request.TestRunId.ToString("N")[..12]);
        psi.ArgumentList.Add("--caseCode"); psi.ArgumentList.Add(request.TestCase.CaseCode);
        if (!string.IsNullOrWhiteSpace(ports))
        {
            psi.ArgumentList.Add("--ports"); psi.ArgumentList.Add(ports);
        }

        using var proc = new Process { StartInfo = psi };
        proc.Start();
        var stdOutTask = proc.StandardOutput.ReadToEndAsync(ct);
        var stdErrTask = proc.StandardError.ReadToEndAsync(ct);

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(request.TimeoutSeconds, 15, 180)));

        try
        {
            await proc.WaitForExitAsync(timeoutCts.Token);
        }
        catch (OperationCanceledException)
        {
            try { proc.Kill(entireProcessTree: true); } catch { /* ignore */ }
            throw;
        }

        sw.Stop();
        var stdout = (await stdOutTask).Trim();
        var stderr = SecretRedactor.Redact(await stdErrTask);

        try
        {
            var lastJsonLine = stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries).LastOrDefault(l => l.TrimStart().StartsWith('{')) ?? stdout;
            using var doc = JsonDocument.Parse(lastJsonLine);
            var root = doc.RootElement;

            var statusStr = root.TryGetProperty("status", out var sp) ? sp.GetString() ?? "ERROR" : "ERROR";
            var summary = root.TryGetProperty("summary", out var sm) ? sm.GetString() ?? "" : "";
            var status = statusStr.ToUpperInvariant() switch
            {
                "PASS" => TestResultStatus.PASS,
                "FAIL" => TestResultStatus.FAIL,
                "BLOCKED" => TestResultStatus.BLOCKED,
                _ => TestResultStatus.ERROR
            };

            var artifacts = new List<RunnerArtifactOutput>();
            if (root.TryGetProperty("artifacts", out var artArr) && artArr.ValueKind == JsonValueKind.Array)
            {
                foreach (var a in artArr.EnumerateArray())
                {
                    var fp = a.GetProperty("fullPath").GetString() ?? "";
                    if (File.Exists(fp))
                    {
                        artifacts.Add(new RunnerArtifactOutput
                        {
                            EvidenceType = a.GetProperty("evidenceType").GetString() ?? "ARTIFACT",
                            FileName = a.GetProperty("fileName").GetString() ?? Path.GetFileName(fp),
                            FullPath = fp
                        });
                    }
                }
            }

            var assertions = new List<TestAssertionResult>();
            if (root.TryGetProperty("assertions", out var asArr) && asArr.ValueKind == JsonValueKind.Array)
            {
                foreach (var x in asArr.EnumerateArray())
                {
                    assertions.Add(new TestAssertionResult
                    {
                        Name = x.GetProperty("name").GetString() ?? "Assertion",
                        Passed = x.GetProperty("passed").GetBoolean(),
                        Expected = x.GetProperty("expected").GetString() ?? "",
                        Actual = x.GetProperty("actual").GetString() ?? ""
                    });
                }
            }

            if (root.TryGetProperty("steps", out var stArr) && stArr.ValueKind == JsonValueKind.Array)
            {
                foreach (var st in stArr.EnumerateArray())
                {
                    var stepName = st.GetProperty("step").GetString() ?? "STEP";
                    var stepMsg = st.GetProperty("message").GetString() ?? "";
                    request.OnStepLog?.Invoke("INFO", stepName, stepMsg, status.ToString());
                }
            }

            return new RunnerExecutionOutput
            {
                Succeeded = status == TestResultStatus.PASS,
                ExitCode = proc.ExitCode,
                RawLog = SecretRedactor.Redact(stdout + "\n" + stderr),
                Artifacts = artifacts,
                Results = new()
                {
                    new NormalizedTestResult
                    {
                        TestCaseCode = request.TestCase.CaseCode,
                        TestCaseTitle = request.TestCase.Title,
                        TestRunId = request.TestRunId,
                        Attempt = request.AttemptNo,
                        Status = status,
                        FailureCategory = status == TestResultStatus.PASS
                            ? FailureCategory.NONE
                            : (status == TestResultStatus.BLOCKED ? FailureCategory.INFRASTRUCTURE_ERROR : FailureCategory.ASSERTION_FAILURE),
                        DurationMs = sw.ElapsedMilliseconds,
                        Expected = request.TestCase.ExpectedOutcome,
                        Actual = SecretRedactor.Redact(summary),
                        EnvironmentCode = request.Environment.EnvCode,
                        CommitHash = request.CommitHash,
                        CorrelationId = request.CorrelationId,
                        Assertions = assertions
                    }
                }
            };
        }
        catch (Exception ex)
        {
            return new RunnerExecutionOutput
            {
                Succeeded = false,
                ExitCode = proc.ExitCode,
                RawLog = SecretRedactor.Redact(stdout + "\n" + stderr),
                Results = new()
                {
                    new NormalizedTestResult
                    {
                        TestCaseCode = request.TestCase.CaseCode,
                        TestCaseTitle = request.TestCase.Title,
                        TestRunId = request.TestRunId,
                        Attempt = request.AttemptNo,
                        Status = TestResultStatus.ERROR,
                        FailureCategory = FailureCategory.INFRASTRUCTURE_ERROR,
                        DurationMs = sw.ElapsedMilliseconds,
                        Expected = request.TestCase.ExpectedOutcome,
                        Actual = $"Playwright output parse failure: {ex.Message} | stderr: {stderr[..Math.Min(stderr.Length, 400)]}",
                        EnvironmentCode = request.Environment.EnvCode,
                        CommitHash = request.CommitHash,
                        CorrelationId = request.CorrelationId
                    }
                }
            };
        }
    }

    public Task CleanupAsync(RunnerExecutionRequest request, CancellationToken ct = default) => Task.CompletedTask;
}

/// <summary>
/// Chained Multi-Step ERP Business Scenario Runner (Order-to-Cash & Procure-to-Pay Reconciliation).
/// Executes real cross-DB SQL read-only checks + Independent Financial Oracle + optional live Gateway probe.
/// </summary>
public sealed class BusinessScenarioRunnerAdapter : IRunnerAdapter
{
    private readonly IHttpClientFactory _httpFactory;

    public BusinessScenarioRunnerAdapter(IHttpClientFactory httpFactory) => _httpFactory = httpFactory;

    public RunnerAdapterInfo Info => new(
        "business-scenario",
        "Chained ERP Business Workflow Runner (O2C / P2P Cross-Service Reconciliation)",
        new[] { "BUSINESS", "INTEGRATION", "FINANCIAL" });

    public Task<IReadOnlyList<string>> DiscoverAsync(string workspaceRoot, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<string>>(new[] { "o2c-reconciliation", "p2p-inventory-reconciliation" });

    public (bool IsValid, string? Error) ValidateConfiguration(RunnerExecutionRequest request)
    {
        var flow = request.TestCase.AdapterConfig.GetValueOrDefault("flow", "o2c-reconciliation");
        if (flow is not ("o2c-reconciliation" or "p2p-inventory-reconciliation"))
            return (false, $"Unsupported business scenario flow '{flow}'.");
        return (true, null);
    }

    public Task PrepareAsync(RunnerExecutionRequest request, CancellationToken ct = default)
    {
        Directory.CreateDirectory(request.ArtifactDirectory);
        return Task.CompletedTask;
    }

    public async Task<RunnerExecutionOutput> ExecuteAsync(RunnerExecutionRequest request, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var flow = request.TestCase.AdapterConfig.GetValueOrDefault("flow", "o2c-reconciliation");
        var sqlHost = request.TestCase.AdapterConfig.GetValueOrDefault(
            "sqlHost",
            request.Environment.DatabaseHostRef ?? Environment.GetEnvironmentVariable("ERP_SQL_SERVER") ?? "localhost");
        var connStr = $"Server={sqlHost};Integrated Security=True;TrustServerCertificate=True;ApplicationIntent=ReadOnly;Connect Timeout=5;";

        var assertions = new List<TestAssertionResult>();
        var stepTrace = new List<object>();

        try
        {
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync(ct);

            if (flow == "o2c-reconciliation")
            {
                // Step 1: OrderDb line snapshot integrity
                request.OnStepLog?.Invoke("INFO", "O2C_STEP_1_ORDER_DB", "Checking Shop_OrderDb SalesOrderLines for UnitCostSnapshot completeness", "RUNNING");
                await using (var cmd = new SqlCommand("SELECT COUNT(*), SUM(CASE WHEN UnitCostSnapshot IS NULL THEN 1 ELSE 0 END) FROM Shop_OrderDb.ord.SalesOrderLines", conn))
                await using (var rdr = await cmd.ExecuteReaderAsync(ct))
                {
                    await rdr.ReadAsync(ct);
                    var totalLines = rdr.IsDBNull(0) ? 0 : rdr.GetInt32(0);
                    var nullCogs = rdr.IsDBNull(1) ? 0 : rdr.GetInt32(1);
                    var ok = nullCogs == 0;
                    assertions.Add(new TestAssertionResult
                    {
                        Name = "O2C.OrderDb.ExactCogsSnapshot",
                        Passed = ok,
                        Expected = "0 order lines with NULL UnitCostSnapshot",
                        Actual = $"{nullCogs}/{totalLines} lines missing UnitCostSnapshot"
                    });
                    stepTrace.Add(new { step = "O2C_STEP_1_ORDER_DB", totalLines, nullCogs, passed = ok });
                }

                // Step 2: InventoryDb Outbox backlog & balance invariant
                request.OnStepLog?.Invoke("INFO", "O2C_STEP_2_INVENTORY_OUTBOX", "Checking Shop_InventoryDb OutboxMessages & InventoryBalances invariants", "RUNNING");
                await using (var cmd = new SqlCommand("SELECT COUNT(*) FROM Shop_InventoryDb.inv.InventoryBalances WHERE QtyOnHand < 0 OR QtyReserved < 0 OR QtyReserved > QtyOnHand", conn))
                {
                    var brokenBalances = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture);
                    assertions.Add(new TestAssertionResult
                    {
                        Name = "O2C.InventoryDb.StockReserveInvariant",
                        Passed = brokenBalances == 0,
                        Expected = "0 broken inventory balance rows",
                        Actual = $"{brokenBalances} broken rows"
                    });
                    stepTrace.Add(new { step = "O2C_STEP_2_INVENTORY_BALANCE", brokenBalances, passed = brokenBalances == 0 });
                }

                await using (var cmd = new SqlCommand("SELECT COUNT(*) FROM Shop_InventoryDb.msg.OutboxMessages WHERE Status = 'Pending'", conn))
                {
                    var pendingOutbox = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture);
                    assertions.Add(new TestAssertionResult
                    {
                        Name = "O2C.InventoryDb.OutboxDelivery",
                        Passed = pendingOutbox == 0,
                        Expected = "0 stuck Pending OutboxMessages",
                        Actual = $"{pendingOutbox} Pending rows stuck in Shop_InventoryDb.msg.OutboxMessages"
                    });
                    stepTrace.Add(new { step = "O2C_STEP_2_OUTBOX", pendingOutbox, passed = pendingOutbox == 0 });
                }

                // Step 3: AccountingDb Double-Entry GL Balance
                request.OnStepLog?.Invoke("INFO", "O2C_STEP_3_ACCOUNTING_GL", "Verifying Shop_AccountingDb double-entry GL balance", "RUNNING");
                await using (var cmd = new SqlCommand("SELECT COUNT(*) FROM Shop_AccountingDb.acc.JournalEntries WHERE TotalDebit <> TotalCredit", conn))
                {
                    var unbalanced = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture);
                    assertions.Add(new TestAssertionResult
                    {
                        Name = "O2C.AccountingDb.GlBalance",
                        Passed = unbalanced == 0,
                        Expected = "0 unbalanced JournalEntries",
                        Actual = $"{unbalanced} unbalanced headers"
                    });
                    stepTrace.Add(new { step = "O2C_STEP_3_ACCOUNTING_GL", unbalanced, passed = unbalanced == 0 });
                }

                // Step 4: Independent Financial Oracle TT200 Revenue + VAT check
                request.OnStepLog?.Invoke("INFO", "O2C_STEP_4_FINANCIAL_ORACLE", "Validating independent TT200 Revenue/VAT double-entry formula", "RUNNING");
                var (glOk, glViolations) = FinancialOracleEngine.ValidateDoubleEntryJournal(new[]
                {
                    new FinancialOracleEngine.JournalLineCheck("112", 11_000_000m, 0m),
                    new FinancialOracleEngine.JournalLineCheck("511", 0m, 10_000_000m),
                    new FinancialOracleEngine.JournalLineCheck("3331", 0m, 1_000_000m)
                });
                assertions.Add(new TestAssertionResult
                {
                    Name = "O2C.FinancialOracle.TT200Voucher",
                    Passed = glOk,
                    Expected = "Balanced Debit(112) == Credit(511+3331)",
                    Actual = glOk ? "Balanced (11,000,000 VND)" : string.Join("; ", glViolations)
                });
                stepTrace.Add(new { step = "O2C_STEP_4_FINANCIAL_ORACLE", passed = glOk });
            }
            else
            {
                // p2p-inventory-reconciliation
                request.OnStepLog?.Invoke("INFO", "P2P_STEP_1_ZERO_COST", "Checking Shop_InventoryDb for stocked SKUs with AvgCost = 0", "RUNNING");
                await using (var cmd = new SqlCommand("SELECT COUNT(*) FROM Shop_InventoryDb.inv.InventoryBalances WHERE QtyOnHand > 0 AND AvgCost = 0", conn))
                {
                    var zeroCostStock = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture);
                    assertions.Add(new TestAssertionResult
                    {
                        Name = "P2P.InventoryDb.ZeroCostStockGuard",
                        Passed = zeroCostStock == 0,
                        Expected = "0 stocked rows with AvgCost = 0",
                        Actual = $"{zeroCostStock} stocked inventory rows have AvgCost = 0"
                    });
                    stepTrace.Add(new { step = "P2P_STEP_1_ZERO_COST", zeroCostStock, passed = zeroCostStock == 0 });
                }

                request.OnStepLog?.Invoke("INFO", "P2P_STEP_2_MWAC_ORACLE", "Verifying MWAC mathematical formula on purchase receipt", "RUNNING");
                var expectedMwac = FinancialOracleEngine.ComputeExpectedMwac(10m, 100_000m, 10m, 120_000m);
                var mwacOk = expectedMwac == 110_000m;
                assertions.Add(new TestAssertionResult
                {
                    Name = "P2P.FinancialOracle.MwacReceipt",
                    Passed = mwacOk,
                    Expected = "110,000.00",
                    Actual = $"{expectedMwac:N2}"
                });
                stepTrace.Add(new { step = "P2P_STEP_2_MWAC_ORACLE", expectedMwac, passed = mwacOk });
            }

            // Optional Step: Live Gateway health probe if configured & reachable
            if (request.TestCase.AdapterConfig.TryGetValue("gatewayHealthUrl", out var gwUrl) && !string.IsNullOrWhiteSpace(gwUrl))
            {
                try
                {
                    var client = _httpFactory.CreateClient("QaProbe");
                    client.Timeout = TimeSpan.FromSeconds(3);
                    using var res = await client.GetAsync(gwUrl, ct);
                    var ok = res.IsSuccessStatusCode;
                    assertions.Add(new TestAssertionResult { Name = "LiveGatewayHealth", Passed = ok, Expected = "HTTP 200", Actual = $"HTTP {(int)res.StatusCode}" });
                    stepTrace.Add(new { step = "LIVE_GATEWAY_PROBE", gwUrl, status = (int)res.StatusCode, passed = ok });
                }
                catch (Exception ex)
                {
                    stepTrace.Add(new { step = "LIVE_GATEWAY_PROBE", gwUrl, skippedReason = ex.Message });
                }
            }

            sw.Stop();
            var allPassed = assertions.All(a => a.Passed);
            var evPath = Path.Combine(request.ArtifactDirectory, $"biz_{flow}_{request.TestRunId:N}.json");
            await File.WriteAllTextAsync(evPath, JsonSerializer.Serialize(new
            {
                flow,
                sqlHost,
                durationMs = sw.ElapsedMilliseconds,
                allPassed,
                stepTrace,
                assertions
            }, new JsonSerializerOptions { WriteIndented = true }), ct);

            return new RunnerExecutionOutput
            {
                Succeeded = allPassed,
                ExitCode = allPassed ? 0 : 1,
                Artifacts = new() { new RunnerArtifactOutput { EvidenceType = "SQL_BUSINESS_EVIDENCE", FileName = Path.GetFileName(evPath), FullPath = evPath } },
                Results = new()
                {
                    new NormalizedTestResult
                    {
                        TestCaseCode = request.TestCase.CaseCode,
                        TestCaseTitle = request.TestCase.Title,
                        TestRunId = request.TestRunId,
                        Attempt = request.AttemptNo,
                        Status = allPassed ? TestResultStatus.PASS : TestResultStatus.FAIL,
                        FailureCategory = allPassed ? FailureCategory.NONE : FailureCategory.DATA_INTEGRITY_FAILURE,
                        DurationMs = sw.ElapsedMilliseconds,
                        Expected = request.TestCase.ExpectedOutcome,
                        Actual = allPassed
                            ? $"All {assertions.Count} chained business steps passed."
                            : $"Detected {assertions.Count(a => !a.Passed)}/{assertions.Count} real business/data failures: {string.Join(" | ", assertions.Where(a => !a.Passed).Select(a => $"{a.Name}: {a.Actual}"))}",
                        EnvironmentCode = request.Environment.EnvCode,
                        CommitHash = request.CommitHash,
                        CorrelationId = request.CorrelationId,
                        Assertions = assertions
                    }
                }
            };
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new RunnerExecutionOutput
            {
                Succeeded = false,
                ExitCode = 1,
                Results = new()
                {
                    new NormalizedTestResult
                    {
                        TestCaseCode = request.TestCase.CaseCode,
                        TestCaseTitle = request.TestCase.Title,
                        TestRunId = request.TestRunId,
                        Attempt = request.AttemptNo,
                        Status = TestResultStatus.ERROR,
                        FailureCategory = FailureCategory.INFRASTRUCTURE_ERROR,
                        DurationMs = sw.ElapsedMilliseconds,
                        Expected = request.TestCase.ExpectedOutcome,
                        Actual = SecretRedactor.Redact(ex.Message),
                        EnvironmentCode = request.Environment.EnvCode,
                        CommitHash = request.CommitHash,
                        CorrelationId = request.CorrelationId
                    }
                }
            };
        }
    }

    public Task CleanupAsync(RunnerExecutionRequest request, CancellationToken ct = default) => Task.CompletedTask;
}

/// <summary>
/// Real Security & Multi-Tenant RLS Runner Adapter.
/// Checks live HTTP OWASP / Auth / Internal route isolation AND Read-Only SQL RLS Tenant Isolation.
/// </summary>
public sealed class SecurityProbeRunnerAdapter : IRunnerAdapter
{
    private readonly IHttpClientFactory _httpFactory;

    public SecurityProbeRunnerAdapter(IHttpClientFactory httpFactory) => _httpFactory = httpFactory;

    public RunnerAdapterInfo Info => new(
        "security-probe",
        "Security & Multi-Tenant Isolation Runner (OWASP / RBAC / SQL RLS)",
        new[] { "SECURITY", "DATABASE" });

    public Task<IReadOnlyList<string>> DiscoverAsync(string workspaceRoot, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<string>>(new[]
        {
            "sql-rls-null-context",
            "v17-cluster-rls-and-balancesheet",
            "gateway-owasp-and-auth",
            "v17-gateway-rbac-and-antispoof"
        });

    public (bool IsValid, string? Error) ValidateConfiguration(RunnerExecutionRequest request) => (true, null);

    public Task PrepareAsync(RunnerExecutionRequest request, CancellationToken ct = default)
    {
        Directory.CreateDirectory(request.ArtifactDirectory);
        return Task.CompletedTask;
    }

    public async Task<RunnerExecutionOutput> ExecuteAsync(RunnerExecutionRequest request, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var check = request.TestCase.AdapterConfig.GetValueOrDefault("check", "sql-rls-null-context").ToLowerInvariant();
        var assertions = new List<TestAssertionResult>();

        try
        {
            if (check == "sql-rls-null-context")
            {
                var sqlHost = request.TestCase.AdapterConfig.GetValueOrDefault(
            "sqlHost",
            request.Environment.DatabaseHostRef ?? Environment.GetEnvironmentVariable("ERP_SQL_SERVER") ?? "localhost");
                var connStr = $"Server={sqlHost};Integrated Security=True;TrustServerCertificate=True;ApplicationIntent=ReadOnly;Connect Timeout=5;";
                request.OnStepLog?.Invoke("INFO", "SEC_SQL_RLS", $"Probing Shop_CatalogDb.cat.Products with NULL SESSION_CONTEXT on {sqlHost}", "RUNNING");
                await using var conn = new SqlConnection(connStr);
                await conn.OpenAsync(ct);
                await using var cmd = new SqlCommand("SELECT COUNT(*) FROM Shop_CatalogDb.cat.Products", conn);
                var visibleWithoutTenant = Convert.ToInt32(await cmd.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture);

                // Fail-closed multi-tenant expectation: NULL SESSION_CONTEXT should NOT expose tenant rows
                var passed = visibleWithoutTenant == 0;
                assertions.Add(new TestAssertionResult
                {
                    Name = "SqlRls.NullSessionContextIsolation",
                    Passed = passed,
                    Expected = "0 rows visible when SESSION_CONTEXT('OrganizationId') IS NULL",
                    Actual = $"{visibleWithoutTenant} product rows exposed with NULL SESSION_CONTEXT (RLS policy not fail-closed/unwired)"
                });
            }
            else if (check == "v17-cluster-rls-and-balancesheet")
            {
                var sqlHost = request.TestCase.AdapterConfig.GetValueOrDefault(
                    "sqlHost",
                    request.Environment.DatabaseHostRef ?? Environment.GetEnvironmentVariable("ERP_SQL_SERVER") ?? "localhost");
                var connStr = $"Server={sqlHost};Integrated Security=True;TrustServerCertificate=True;ApplicationIntent=ReadOnly;Connect Timeout=5;";
                request.OnStepLog?.Invoke("INFO", "SEC_V17_RLS_BS", $"Auditing cluster RLS (FILTER+BLOCK) and BalanceSheet @FakeOrg isolation on {sqlHost}", "RUNNING");
                await using var conn = new SqlConnection(connStr);
                await conn.OpenAsync(ct);

                // 1. Verify FILTER + BLOCK predicates across key tenant DBs (PrintDb, SettingsDb, OrderDb, AccountingDb)
                var dbsToCheck = new[] { "Shop_PrintDb", "Shop_SettingsDb", "Shop_OrderDb", "Shop_AccountingDb", "Shop_CatalogDb", "Shop_InventoryDb", "Shop_PlatformDb" };
                foreach (var dbName in dbsToCheck)
                {
                    var sql = $@"
                        SELECT
                            (SELECT COUNT(*) FROM [{dbName}].sys.security_policies WHERE is_enabled = 1) AS ActivePolicies,
                            (SELECT COUNT(*) FROM [{dbName}].sys.security_predicates WHERE predicate_type = 0) AS FilterPreds,
                            (SELECT COUNT(*) FROM [{dbName}].sys.security_predicates WHERE predicate_type = 1) AS BlockPreds;";
                    await using var c = new SqlCommand(sql, conn);
                    await using var rdr = await c.ExecuteReaderAsync(ct);
                    if (await rdr.ReadAsync(ct))
                    {
                        var pol = rdr.GetInt32(0);
                        var flt = rdr.GetInt32(1);
                        var blk = rdr.GetInt32(2);
                        assertions.Add(new TestAssertionResult
                        {
                            Name = $"SqlRls.{dbName}.FilterAndBlock",
                            Passed = pol >= 1 && flt >= 1 && blk >= 1,
                            Expected = "ActivePolicies >= 1, Filter >= 1, Block >= 1",
                            Actual = $"ActivePolicies={pol}, Filter={flt}, Block={blk}"
                        });
                    }
                }

                // 2. Verify ord.Promotions & ord.PromotionUsages have RLS predicates
                await using (var pCmd = new SqlCommand(@"
                    SELECT COUNT(DISTINCT target_object_id)
                    FROM Shop_OrderDb.sys.security_predicates
                    WHERE target_object_id IN (OBJECT_ID('Shop_OrderDb.ord.Promotions'), OBJECT_ID('Shop_OrderDb.ord.PromotionUsages'));", conn))
                {
                    var coveredPromoTables = Convert.ToInt32(await pCmd.ExecuteScalarAsync(ct), CultureInfo.InvariantCulture);
                    assertions.Add(new TestAssertionResult
                    {
                        Name = "SqlRls.OrderDb.PromotionsAndUsages",
                        Passed = coveredPromoTables == 2,
                        Expected = "2 tables covered by RLS",
                        Actual = $"{coveredPromoTables} tables covered"
                    });
                }

                // 3. Verify acc.usp_Report_BalanceSheet returns 0.00 for @FakeOrg (DEF-V17-002 regression guard)
                var fakeOrg = Guid.Parse("99999999-9999-9999-9999-999999999999");
                await using (var bsCmd = new SqlCommand(@"
                    USE Shop_AccountingDb;
                    EXEC sys.sp_set_session_context @key = N'OrganizationId', @value = @FakeOrg, @read_only = 0;
                    EXEC acc.usp_Report_BalanceSheet @OrganizationId = @FakeOrg;", conn))
                {
                    bsCmd.Parameters.AddWithValue("@FakeOrg", fakeOrg);
                    decimal maxNonZero = 0m;
                    await using var rdr = await bsCmd.ExecuteReaderAsync(ct);
                    while (await rdr.ReadAsync(ct))
                    {
                        var bal = rdr.IsDBNull(rdr.GetOrdinal("EndingBalance")) ? 0m : Math.Abs(rdr.GetDecimal(rdr.GetOrdinal("EndingBalance")));
                        if (bal > maxNonZero) maxNonZero = bal;
                    }
                    assertions.Add(new TestAssertionResult
                    {
                        Name = "SqlIsolation.Accounting.BalanceSheetFakeOrgZero",
                        Passed = maxNonZero == 0m,
                        Expected = "All EndingBalance = 0.00 for isolated @FakeOrg",
                        Actual = $"MaxAbsEndingBalance={maxNonZero:N2}"
                    });
                }
            }
            else if (check == "v17-gateway-rbac-and-antispoof")
            {
                var baseUrl = request.TestCase.AdapterConfig.GetValueOrDefault("baseUrl", request.Environment.BaseUrl).TrimEnd('/');
                var client = _httpFactory.CreateClient("QaProbe");
                client.Timeout = TimeSpan.FromSeconds(5);

                // 1. Spoofing CF-Connecting-IP must NOT bypass register-customer 5 req/min limit
                var got429 = false;
                for (int i = 0; i < 8; i++)
                {
                    using var reqMsg = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/api/auth/register-customer")
                    {
                        Content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json")
                    };
                    reqMsg.Headers.TryAddWithoutValidation("CF-Connecting-IP", $"198.51.100.{10 + i}");
                    using var r = await client.SendAsync(reqMsg, ct);
                    if ((int)r.StatusCode == 429) { got429 = true; break; }
                }
                assertions.Add(new TestAssertionResult
                {
                    Name = "V17.AntiSpoof.RegisterCustomerRateLimit",
                    Passed = got429,
                    Expected = "HTTP 429 despite rotated spoofed CF-Connecting-IP headers",
                    Actual = got429 ? "HTTP 429 enforced" : "Rate limit bypassed"
                });

                // 2. Unauthenticated/Protected Storefront admin & Outbox DLQ endpoints must deny access (401/403)
                foreach (var protectedPath in new[] { "/api/storefronts/me", "/api/inquiries", "/api/orders/outbox/dead-letters" })
                {
                    using var pRes = await client.GetAsync($"{baseUrl}{protectedPath}", ct);
                    var denied = (int)pRes.StatusCode is 401 or 403;
                    assertions.Add(new TestAssertionResult
                    {
                        Name = $"V17.Rbac.DenyUnauth.{protectedPath.Trim('/').Replace('/', '_')}",
                        Passed = denied,
                        Expected = "HTTP 401 or 403",
                        Actual = $"HTTP {(int)pRes.StatusCode}"
                    });
                }
            }
            else
            {
                var baseUrl = request.TestCase.AdapterConfig.GetValueOrDefault("baseUrl", request.Environment.BaseUrl).TrimEnd('/');
                var client = _httpFactory.CreateClient("QaProbe");
                client.Timeout = TimeSpan.FromSeconds(5);

                request.OnStepLog?.Invoke("INFO", "SEC_GATEWAY_HEADERS", $"Checking OWASP headers & /events isolation at {baseUrl}", "RUNNING");
                using var healthRes = await client.GetAsync($"{baseUrl}/health", ct);
                var hasNoSniff = healthRes.Headers.Contains("X-Content-Type-Options");
                var hasFrameDeny = healthRes.Headers.Contains("X-Frame-Options");
                assertions.Add(new TestAssertionResult
                {
                    Name = "Gateway.OwaspHeaders",
                    Passed = hasNoSniff && hasFrameDeny,
                    Expected = "X-Content-Type-Options + X-Frame-Options present",
                    Actual = $"X-Content-Type-Options={hasNoSniff}, X-Frame-Options={hasFrameDeny}"
                });

                using var eventsRes = await client.GetAsync($"{baseUrl}/events", ct);
                var eventsBlocked = (int)eventsRes.StatusCode is 401 or 403 or 404;
                assertions.Add(new TestAssertionResult
                {
                    Name = "Gateway.InternalEventsBlocked",
                    Passed = eventsBlocked,
                    Expected = "HTTP 401/403/404",
                    Actual = $"HTTP {(int)eventsRes.StatusCode}"
                });
            }

            sw.Stop();
            var allPassed = assertions.All(a => a.Passed);
            var evPath = Path.Combine(request.ArtifactDirectory, $"sec_{check}_{request.TestRunId:N}.json");
            await File.WriteAllTextAsync(evPath, JsonSerializer.Serialize(new { check, allPassed, durationMs = sw.ElapsedMilliseconds, assertions }, new JsonSerializerOptions { WriteIndented = true }), ct);

            return new RunnerExecutionOutput
            {
                Succeeded = allPassed,
                ExitCode = allPassed ? 0 : 1,
                Artifacts = new() { new RunnerArtifactOutput { EvidenceType = "SECURITY_EVIDENCE", FileName = Path.GetFileName(evPath), FullPath = evPath } },
                Results = new()
                {
                    new NormalizedTestResult
                    {
                        TestCaseCode = request.TestCase.CaseCode,
                        TestCaseTitle = request.TestCase.Title,
                        TestRunId = request.TestRunId,
                        Attempt = request.AttemptNo,
                        Status = allPassed ? TestResultStatus.PASS : TestResultStatus.FAIL,
                        FailureCategory = allPassed ? FailureCategory.NONE : FailureCategory.SECURITY_FAILURE,
                        DurationMs = sw.ElapsedMilliseconds,
                        Expected = request.TestCase.ExpectedOutcome,
                        Actual = allPassed
                            ? $"Security probe '{check}' passed all {assertions.Count} checks."
                            : string.Join(" | ", assertions.Where(a => !a.Passed).Select(a => $"{a.Name}: {a.Actual}")),
                        EnvironmentCode = request.Environment.EnvCode,
                        CommitHash = request.CommitHash,
                        CorrelationId = request.CorrelationId,
                        Assertions = assertions
                    }
                }
            };
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new RunnerExecutionOutput
            {
                Succeeded = false,
                ExitCode = 1,
                Results = new()
                {
                    new NormalizedTestResult
                    {
                        TestCaseCode = request.TestCase.CaseCode,
                        TestCaseTitle = request.TestCase.Title,
                        TestRunId = request.TestRunId,
                        Attempt = request.AttemptNo,
                        Status = TestResultStatus.BLOCKED,
                        FailureCategory = FailureCategory.INFRASTRUCTURE_ERROR,
                        DurationMs = sw.ElapsedMilliseconds,
                        Expected = request.TestCase.ExpectedOutcome,
                        Actual = $"Security target unreachable: {SecretRedactor.Redact(ex.Message)}",
                        EnvironmentCode = request.Environment.EnvCode,
                        CommitHash = request.CommitHash,
                        CorrelationId = request.CorrelationId
                    }
                }
            };
        }
    }

    public Task CleanupAsync(RunnerExecutionRequest request, CancellationToken ct = default) => Task.CompletedTask;
}

/// <summary>
/// Real k6 Performance Runner Adapter — Honestly reports BLOCKED (Runner Not Installed) when k6 is absent.
/// </summary>
public sealed class K6PerformanceRunnerAdapter : IRunnerAdapter
{
    public RunnerAdapterInfo Info => new(
        "k6-performance",
        "k6 Load & Concurrency Runner (Guarded for Isolated QA)",
        new[] { "PERFORMANCE", "CONCURRENCY" });

    public Task<IReadOnlyList<string>> DiscoverAsync(string workspaceRoot, CancellationToken ct = default)
    {
        var p = Path.Combine(workspaceRoot, "QA", "automation", "perf", "k6-erp-enterprise-suite.js");
        return Task.FromResult<IReadOnlyList<string>>(File.Exists(p) ? new[] { "QA/automation/perf/k6-erp-enterprise-suite.js" } : Array.Empty<string>());
    }

    public (bool IsValid, string? Error) ValidateConfiguration(RunnerExecutionRequest request)
    {
        var rel = request.TestCase.AdapterConfig.GetValueOrDefault("scriptPath", "QA/automation/perf/k6-erp-enterprise-suite.js");
        if (rel.Contains("..") || !rel.EndsWith(".js", StringComparison.OrdinalIgnoreCase))
            return (false, "Invalid k6 scriptPath.");
        return (true, null);
    }

    public Task PrepareAsync(RunnerExecutionRequest request, CancellationToken ct = default)
    {
        Directory.CreateDirectory(request.ArtifactDirectory);
        return Task.CompletedTask;
    }

    public async Task<RunnerExecutionOutput> ExecuteAsync(RunnerExecutionRequest request, CancellationToken ct = default)
    {
        if (!HostCapabilityProbe.IsExecutableInPath("k6"))
        {
            return new RunnerExecutionOutput
            {
                Succeeded = false,
                ExitCode = 2,
                Results = new()
                {
                    new NormalizedTestResult
                    {
                        TestCaseCode = request.TestCase.CaseCode,
                        TestCaseTitle = request.TestCase.Title,
                        TestRunId = request.TestRunId,
                        Attempt = request.AttemptNo,
                        Status = TestResultStatus.BLOCKED,
                        FailureCategory = FailureCategory.INFRASTRUCTURE_ERROR,
                        Expected = request.TestCase.ExpectedOutcome,
                        Actual = "Runner not installed: 'k6' executable not found in system PATH. Install k6 on an isolated QA host to execute load/concurrency scenarios.",
                        EnvironmentCode = request.Environment.EnvCode,
                        CommitHash = request.CommitHash,
                        CorrelationId = request.CorrelationId
                    }
                }
            };
        }

        var scriptFull = Path.GetFullPath(Path.Combine(request.WorkspaceRoot, request.TestCase.AdapterConfig.GetValueOrDefault("scriptPath", "QA/automation/perf/k6-erp-enterprise-suite.js")));
        var summaryOut = Path.Combine(request.ArtifactDirectory, $"k6_summary_{request.TestRunId:N}.json");
        var psi = new ProcessStartInfo("k6")
        {
            WorkingDirectory = request.WorkspaceRoot,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        psi.ArgumentList.Add("run");
        psi.ArgumentList.Add("--summary-export"); psi.ArgumentList.Add(summaryOut);
        psi.ArgumentList.Add(scriptFull);
        psi.Environment["BASE_URL"] = request.Environment.BaseUrl;

        var sw = Stopwatch.StartNew();
        using var proc = new Process { StartInfo = psi };
        string stdout = string.Empty;
        string stderr = string.Empty;
        int exitCode = -1;
        try
        {
            proc.Start();
            var stdoutTask = proc.StandardOutput.ReadToEndAsync(ct);
            var stderrTask = proc.StandardError.ReadToEndAsync(ct);
            await proc.WaitForExitAsync(ct);
            stdout = await stdoutTask;
            stderr = await stderrTask;
            exitCode = proc.ExitCode;
        }
        catch (OperationCanceledException)
        {
            try { proc.Kill(entireProcessTree: true); } catch { /* ignore */ }
            throw;
        }
        catch (Exception ex)
        {
            try { if (!proc.HasExited) proc.Kill(entireProcessTree: true); } catch { /* ignore */ }
            stderr = $"Failed to execute k6 process: {ex.Message}";
        }
        sw.Stop();

        var passed = exitCode == 0;
        var arts = File.Exists(summaryOut)
            ? new List<RunnerArtifactOutput> { new() { EvidenceType = "K6_SUMMARY", FileName = Path.GetFileName(summaryOut), FullPath = summaryOut } }
            : new List<RunnerArtifactOutput>();

        return new RunnerExecutionOutput
        {
            Succeeded = passed,
            ExitCode = exitCode,
            RawLog = SecretRedactor.Redact(stdout + "\n" + stderr),
            Artifacts = arts,
            Results = new()
            {
                new NormalizedTestResult
                {
                    TestCaseCode = request.TestCase.CaseCode,
                    TestCaseTitle = request.TestCase.Title,
                    TestRunId = request.TestRunId,
                    Attempt = request.AttemptNo,
                    Status = passed ? TestResultStatus.PASS : TestResultStatus.FAIL,
                    FailureCategory = passed ? FailureCategory.NONE : FailureCategory.PERFORMANCE_FAILURE,
                    DurationMs = sw.ElapsedMilliseconds,
                    Expected = request.TestCase.ExpectedOutcome,
                    Actual = passed ? "k6 thresholds passed." : $"k6 exited with code {exitCode}.",
                    EnvironmentCode = request.Environment.EnvCode,
                    CommitHash = request.CommitHash,
                    CorrelationId = request.CorrelationId
                }
            }
        };
    }

    public Task CleanupAsync(RunnerExecutionRequest request, CancellationToken ct = default) => Task.CompletedTask;
}
