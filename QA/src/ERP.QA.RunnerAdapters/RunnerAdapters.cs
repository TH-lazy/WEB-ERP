using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ERP.QA.Contracts;
using ERP.QA.Domain.Entities;
using ERP.QA.Domain.Security;
using ERP.QA.Domain.Services;
using Microsoft.Data.SqlClient;

namespace ERP.QA.RunnerAdapters;

public sealed class AllowlistedRunnerRegistry
{
    private readonly Dictionary<string, IRunnerAdapter> _adapters;

    public AllowlistedRunnerRegistry(IEnumerable<IRunnerAdapter> adapters)
    {
        _adapters = adapters.ToDictionary(a => a.Info.AdapterKey, StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyList<RunnerAdapterInfo> ListAdapters() => _adapters.Values.Select(a => a.Info).ToList();

    public IRunnerAdapter? Resolve(string adapterKey) =>
        !string.IsNullOrWhiteSpace(adapterKey) && _adapters.TryGetValue(adapterKey.Trim(), out var adapter)
            ? adapter
            : null;
}

/// <summary>
/// Real xUnit / dotnet test Runner Adapter with strict path allowlisting and full TRX XML parser.
/// Satisfies Acceptance Scenario #2 (real PASS/FAIL/SKIPPED + exact durations + raw TRX artifact).
/// </summary>
public sealed class XunitDotnetRunnerAdapter : IRunnerAdapter
{
    private static readonly Regex UnsafeTokenRegex = new(@"[;&|`$<>]", RegexOptions.Compiled);

    public RunnerAdapterInfo Info => new(
        "xunit-dotnet",
        "xUnit (.NET 8 dotnet test + TRX Parser)",
        new[] { "UNIT", "INTEGRATION", "CONTRACT", "SECURITY", "FINANCIAL" });

    public Task<IReadOnlyList<string>> DiscoverAsync(string workspaceRoot, CancellationToken ct = default)
    {
        if (!Directory.Exists(workspaceRoot))
            return Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());

        var projects = Directory.GetFiles(workspaceRoot, "*Tests.csproj", SearchOption.AllDirectories)
            .Select(p => Path.GetRelativePath(workspaceRoot, p).Replace('\\', '/'))
            .OrderBy(p => p)
            .ToList();
        return Task.FromResult<IReadOnlyList<string>>(projects);
    }

    public (bool IsValid, string? Error) ValidateConfiguration(RunnerExecutionRequest request)
    {
        if (!request.TestCase.AdapterConfig.TryGetValue("projectPath", out var relPath) || string.IsNullOrWhiteSpace(relPath))
            return (false, "Missing required adapterConfig.projectPath.");

        if (relPath.Contains("..", StringComparison.Ordinal) || Path.IsPathRooted(relPath) || UnsafeTokenRegex.IsMatch(relPath))
            return (false, $"Path traversal or shell metacharacters rejected in projectPath: '{relPath}'.");

        if (!relPath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
            return (false, "Only .csproj test projects are allowlisted for xunit-dotnet.");

        var fullProject = Path.GetFullPath(Path.Combine(request.WorkspaceRoot, relPath));
        var rootFull = Path.GetFullPath(request.WorkspaceRoot);
        if (!fullProject.StartsWith(rootFull, StringComparison.OrdinalIgnoreCase))
            return (false, "Resolved project path escapes workspace root.");

        if (!File.Exists(fullProject))
            return (false, $"Test project not found at '{relPath}'.");

        if (request.TestCase.AdapterConfig.TryGetValue("filter", out var filter) && !string.IsNullOrWhiteSpace(filter) && UnsafeTokenRegex.IsMatch(filter))
            return (false, "Unsafe characters detected in dotnet test filter.");

        return (true, null);
    }

    public Task PrepareAsync(RunnerExecutionRequest request, CancellationToken ct = default)
    {
        Directory.CreateDirectory(request.ArtifactDirectory);
        return Task.CompletedTask;
    }

    public async Task<RunnerExecutionOutput> ExecuteAsync(RunnerExecutionRequest request, CancellationToken ct = default)
    {
        var relPath = request.TestCase.AdapterConfig["projectPath"];
        var fullProject = Path.GetFullPath(Path.Combine(request.WorkspaceRoot, relPath));
        var trxFileName = $"run_{request.TestRunId:N}_attempt{request.AttemptNo}.trx";
        var trxFullPath = Path.Combine(request.ArtifactDirectory, trxFileName);

        var psi = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = request.WorkspaceRoot,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        psi.ArgumentList.Add("test");
        psi.ArgumentList.Add(fullProject);
        psi.ArgumentList.Add("-c");
        psi.ArgumentList.Add("Release");
        psi.ArgumentList.Add("--nologo");
        if (request.TestCase.AdapterConfig.TryGetValue("noBuild", out var nb) && string.Equals(nb, "true", StringComparison.OrdinalIgnoreCase))
            psi.ArgumentList.Add("--no-build");
        if (request.TestCase.AdapterConfig.TryGetValue("filter", out var filter) && !string.IsNullOrWhiteSpace(filter))
        {
            psi.ArgumentList.Add("--filter");
            psi.ArgumentList.Add(filter.Trim());
        }
        psi.ArgumentList.Add("--logger");
        psi.ArgumentList.Add($"trx;LogFileName={trxFileName}");
        psi.ArgumentList.Add("--results-directory");
        psi.ArgumentList.Add(request.ArtifactDirectory);

        using var proc = new Process { StartInfo = psi };
        proc.Start();
        var stdOutTask = proc.StandardOutput.ReadToEndAsync(ct);
        var stdErrTask = proc.StandardError.ReadToEndAsync(ct);

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(request.TimeoutSeconds, 10, 600)));

        try
        {
            await proc.WaitForExitAsync(timeoutCts.Token);
        }
        catch (OperationCanceledException)
        {
            try { proc.Kill(entireProcessTree: true); } catch { /* ignore */ }
            throw;
        }

        var rawLog = SecretRedactor.Redact((await stdOutTask) + "\n" + (await stdErrTask));
        var output = new RunnerExecutionOutput
        {
            ExitCode = proc.ExitCode,
            RawLog = rawLog,
            Succeeded = proc.ExitCode == 0
        };

        if (File.Exists(trxFullPath))
        {
            output.Artifacts.Add(new RunnerArtifactOutput
            {
                EvidenceType = "TRX",
                FileName = trxFileName,
                FullPath = trxFullPath
            });
            output.Results.AddRange(ParseTrxFile(trxFullPath, request));
        }
        else
        {
            output.Results.Add(new NormalizedTestResult
            {
                TestCaseCode = request.TestCase.CaseCode,
                TestCaseTitle = request.TestCase.Title,
                TestRunId = request.TestRunId,
                Attempt = request.AttemptNo,
                Status = TestResultStatus.ERROR,
                FailureCategory = FailureCategory.INFRASTRUCTURE_ERROR,
                Expected = request.TestCase.ExpectedOutcome,
                Actual = $"TRX output was not generated (exitCode={proc.ExitCode}).",
                EnvironmentCode = request.Environment.EnvCode,
                CommitHash = request.CommitHash,
                CorrelationId = request.CorrelationId
            });
        }

        return output;
    }

    public static List<NormalizedTestResult> ParseTrxFile(string trxPath, RunnerExecutionRequest request)
    {
        var doc = XDocument.Load(trxPath);
        XNamespace ns = doc.Root?.GetDefaultNamespace() ?? XNamespace.None;
        var results = new List<NormalizedTestResult>();

        foreach (var el in doc.Descendants(ns + "UnitTestResult"))
        {
            var testName = el.Attribute("testName")?.Value ?? request.TestCase.CaseCode;
            var outcome = el.Attribute("outcome")?.Value ?? "Failed";
            var durationStr = el.Attribute("duration")?.Value ?? "00:00:00";
            var durationMs = TimeSpan.TryParse(durationStr, CultureInfo.InvariantCulture, out var ts)
                ? (long)Math.Max(0, ts.TotalMilliseconds)
                : 0L;

            var status = outcome.ToUpperInvariant() switch
            {
                "PASSED" => TestResultStatus.PASS,
                "FAILED" => TestResultStatus.FAIL,
                "NOTEXECUTED" or "SKIPPED" => TestResultStatus.SKIPPED,
                _ => TestResultStatus.ERROR
            };

            var errMsg = el.Descendants(ns + "Message").FirstOrDefault()?.Value;
            results.Add(new NormalizedTestResult
            {
                TestCaseCode = testName,
                TestCaseTitle = testName,
                TestRunId = request.TestRunId,
                Attempt = request.AttemptNo,
                Status = status,
                DurationMs = durationMs,
                Expected = request.TestCase.ExpectedOutcome,
                Actual = status == TestResultStatus.PASS
                    ? $"Passed ({durationMs} ms)"
                    : SecretRedactor.Redact(errMsg ?? $"Outcome={outcome}"),
                FailureCategory = status == TestResultStatus.FAIL ? FailureCategory.ASSERTION_FAILURE : FailureCategory.NONE,
                EnvironmentCode = request.Environment.EnvCode,
                CommitHash = request.CommitHash,
                CorrelationId = request.CorrelationId
            });
        }

        return results;
    }

    public Task CleanupAsync(RunnerExecutionRequest request, CancellationToken ct = default) => Task.CompletedTask;
}

/// <summary>
/// Real HTTP API Semantic Runner Adapter (Acceptance Scenario #3: detects business errors even on HTTP 200!).
/// </summary>
public sealed class HttpApiProbeRunnerAdapter : IRunnerAdapter
{
    private readonly IHttpClientFactory _httpFactory;

    public HttpApiProbeRunnerAdapter(IHttpClientFactory httpFactory) => _httpFactory = httpFactory;

    public RunnerAdapterInfo Info => new(
        "http-api-probe",
        "HTTP API Semantic & Contract Runner",
        new[] { "API", "CONTRACT", "SECURITY", "BUSINESS" });

    public Task<IReadOnlyList<string>> DiscoverAsync(string workspaceRoot, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<string>>(new[] { "http-api-probe" });

    public (bool IsValid, string? Error) ValidateConfiguration(RunnerExecutionRequest request)
    {
        if (!request.TestCase.AdapterConfig.TryGetValue("path", out var path) || string.IsNullOrWhiteSpace(path) || !path.StartsWith('/'))
            return (false, "adapterConfig.path must be a relative path starting with '/'.");
        if (!Uri.TryCreate(request.Environment.BaseUrl, UriKind.Absolute, out var uri) || (uri.Scheme != "http" && uri.Scheme != "https"))
            return (false, $"Invalid environment BaseUrl '{request.Environment.BaseUrl}'.");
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
        var method = request.TestCase.AdapterConfig.GetValueOrDefault("method", "GET").ToUpperInvariant();
        var path = request.TestCase.AdapterConfig["path"];
        var expectedStatus = int.TryParse(request.TestCase.AdapterConfig.GetValueOrDefault("expectedStatus", "200"), out var s) ? s : 200;
        var assertJsonPath = request.TestCase.AdapterConfig.GetValueOrDefault("assertJsonField");
        var assertJsonEquals = request.TestCase.AdapterConfig.GetValueOrDefault("assertJsonEquals");

        var client = _httpFactory.CreateClient("QaProbe");
        client.Timeout = TimeSpan.FromSeconds(Math.Clamp(request.TimeoutSeconds, 5, 120));

        var url = $"{request.Environment.BaseUrl.TrimEnd('/')}{path}";
        using var req = new HttpRequestMessage(new HttpMethod(method), url);
        req.Headers.TryAddWithoutValidation("X-Correlation-Id", request.CorrelationId);
        if (request.TestCase.AdapterConfig.TryGetValue("bodyJson", out var bodyJson) && !string.IsNullOrWhiteSpace(bodyJson))
            req.Content = new StringContent(bodyJson, System.Text.Encoding.UTF8, "application/json");

        var assertions = new List<TestAssertionResult>();
        try
        {
            using var res = await client.SendAsync(req, ct);
            var body = SecretRedactor.Redact(await res.Content.ReadAsStringAsync(ct));
            sw.Stop();

            var statusOk = (int)res.StatusCode == expectedStatus;
            assertions.Add(new TestAssertionResult
            {
                Name = "HttpStatusCheck",
                Passed = statusOk,
                Expected = $"HTTP {expectedStatus}",
                Actual = $"HTTP {(int)res.StatusCode}"
            });

            var semanticOk = true;
            if (!string.IsNullOrWhiteSpace(assertJsonPath))
            {
                string? actualVal = null;
                try
                {
                    using var doc = JsonDocument.Parse(body);
                    actualVal = ResolveJsonField(doc.RootElement, assertJsonPath);
                }
                catch { /* invalid json */ }

                semanticOk = string.Equals(actualVal, assertJsonEquals, StringComparison.OrdinalIgnoreCase);
                assertions.Add(new TestAssertionResult
                {
                    Name = $"SemanticJsonField:{assertJsonPath}",
                    Passed = semanticOk,
                    Expected = assertJsonEquals ?? "<non-null>",
                    Actual = actualVal ?? "<missing>"
                });
            }

            var allPassed = statusOk && semanticOk;
            var artifactFile = Path.Combine(request.ArtifactDirectory, $"api_{request.TestRunId:N}_{request.TestCase.CaseCode}.json");
            await File.WriteAllTextAsync(artifactFile, JsonSerializer.Serialize(new
            {
                request = new { method, url, correlationId = request.CorrelationId },
                response = new { status = (int)res.StatusCode, bodyPreview = body[..Math.Min(body.Length, 4000)] },
                assertions
            }, new JsonSerializerOptions { WriteIndented = true }), ct);

            return new RunnerExecutionOutput
            {
                Succeeded = allPassed,
                ExitCode = allPassed ? 0 : 1,
                Artifacts = new() { new RunnerArtifactOutput { EvidenceType = "JSON", FileName = Path.GetFileName(artifactFile), FullPath = artifactFile } },
                Results = new()
                {
                    new NormalizedTestResult
                    {
                        TestCaseCode = request.TestCase.CaseCode,
                        TestCaseTitle = request.TestCase.Title,
                        TestRunId = request.TestRunId,
                        Attempt = request.AttemptNo,
                        Status = allPassed ? TestResultStatus.PASS : TestResultStatus.FAIL,
                        FailureCategory = allPassed ? FailureCategory.NONE : (!semanticOk ? FailureCategory.BUSINESS_RULE_FAILURE : FailureCategory.CONTRACT_FAILURE),
                        DurationMs = sw.ElapsedMilliseconds,
                        Expected = request.TestCase.ExpectedOutcome,
                        Actual = allPassed ? $"HTTP {(int)res.StatusCode} + semantic assertions passed" : $"Failed assertions: {string.Join("; ", assertions.Where(a => !a.Passed).Select(a => $"{a.Name} expected={a.Expected} actual={a.Actual}"))}",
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
            var isOffline = ex is HttpRequestException || ex.InnerException is System.Net.Sockets.SocketException;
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
                        Status = isOffline ? TestResultStatus.BLOCKED : TestResultStatus.ERROR,
                        FailureCategory = FailureCategory.INFRASTRUCTURE_ERROR,
                        DurationMs = sw.ElapsedMilliseconds,
                        Expected = request.TestCase.ExpectedOutcome,
                        Actual = isOffline
                            ? $"Environment dependency offline ({url}): {SecretRedactor.Redact(ex.Message)}"
                            : SecretRedactor.Redact(ex.Message),
                        EnvironmentCode = request.Environment.EnvCode,
                        CommitHash = request.CommitHash,
                        CorrelationId = request.CorrelationId
                    }
                }
            };
        }
    }

    private static string? ResolveJsonField(JsonElement root, string dotPath)
    {
        var cur = root;
        foreach (var part in dotPath.Split('.', StringSplitOptions.RemoveEmptyEntries))
        {
            if (cur.ValueKind == JsonValueKind.Object && cur.TryGetProperty(part, out var next))
                cur = next;
            else
                return null;
        }
        return cur.ValueKind == JsonValueKind.String ? cur.GetString() : cur.ToString();
    }

    public Task CleanupAsync(RunnerExecutionRequest request, CancellationToken ct = default) => Task.CompletedTask;
}

/// <summary>
/// Independent Financial Reconciliation Runner Adapter (Module 12 — Acceptance Scenario #6).
/// Verifies Double-Entry GL Balance, Exact COGS vs Fallback, and MWAC independently of ERP code.
/// </summary>
public sealed class FinancialOracleRunnerAdapter : IRunnerAdapter
{
    public RunnerAdapterInfo Info => new(
        "financial-oracle",
        "Independent Decimal Financial Oracle (TT200 / Exact COGS / MWAC)",
        new[] { "FINANCIAL", "BUSINESS" });

    public Task<IReadOnlyList<string>> DiscoverAsync(string workspaceRoot, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<string>>(new[] { "journal-balance", "exact-cogs", "mwac-zero-cost" });

    public (bool IsValid, string? Error) ValidateConfiguration(RunnerExecutionRequest request) =>
        request.TestCase.AdapterConfig.ContainsKey("rule")
            ? (true, null)
            : (false, "Missing adapterConfig.rule (journal-balance | exact-cogs | mwac-zero-cost).");

    public Task PrepareAsync(RunnerExecutionRequest request, CancellationToken ct = default)
    {
        Directory.CreateDirectory(request.ArtifactDirectory);
        return Task.CompletedTask;
    }

    public async Task<RunnerExecutionOutput> ExecuteAsync(RunnerExecutionRequest request, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var rule = request.TestCase.AdapterConfig["rule"].Trim().ToLowerInvariant();
        var assertions = new List<TestAssertionResult>();
        bool passed;
        string actual;

        if (rule == "journal-balance")
        {
            var linesJson = request.TestCase.AdapterConfig.GetValueOrDefault("linesJson", "[]");
            var lines = JsonSerializer.Deserialize<List<FinancialOracleEngine.JournalLineCheck>>(linesJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();
            var (isValid, violations) = FinancialOracleEngine.ValidateDoubleEntryJournal(lines);
            passed = isValid;
            actual = isValid ? "Journal lines strictly balanced & Circular 200 compliant." : string.Join(" | ", violations);
            assertions.Add(new TestAssertionResult { Name = "TT200DoubleEntryCheck", Passed = isValid, Expected = "0 violations", Actual = actual });
        }
        else if (rule == "exact-cogs")
        {
            var reported = decimal.Parse(request.TestCase.AdapterConfig.GetValueOrDefault("reportedCogs", "0"), CultureInfo.InvariantCulture);
            var qty = decimal.Parse(request.TestCase.AdapterConfig.GetValueOrDefault("qty", "1"), CultureInfo.InvariantCulture);
            var trueMwac = decimal.Parse(request.TestCase.AdapterConfig.GetValueOrDefault("trueMwac", "0"), CultureInfo.InvariantCulture);
            var (matches, variance) = FinancialOracleEngine.VerifyExactCogs(reported, new[] { (qty, trueMwac) });
            passed = matches;
            actual = matches ? $"Exact COGS matches ({reported:N2})" : $"COGS discrepancy detected: reported={reported:N2}, expected={qty * trueMwac:N2}, variance={variance:N2}";
            assertions.Add(new TestAssertionResult { Name = "ExactCogsOracle", Passed = matches, Expected = $"{qty * trueMwac:N2}", Actual = $"{reported:N2}" });
        }
        else
        {
            var exQty = decimal.Parse(request.TestCase.AdapterConfig.GetValueOrDefault("existingQty", "10"), CultureInfo.InvariantCulture);
            var exCost = decimal.Parse(request.TestCase.AdapterConfig.GetValueOrDefault("existingAvgCost", "100000"), CultureInfo.InvariantCulture);
            var inQty = decimal.Parse(request.TestCase.AdapterConfig.GetValueOrDefault("inQty", "10"), CultureInfo.InvariantCulture);
            var inCost = decimal.Parse(request.TestCase.AdapterConfig.GetValueOrDefault("inUnitCost", "0"), CultureInfo.InvariantCulture);
            var reportedAvg = decimal.Parse(request.TestCase.AdapterConfig.GetValueOrDefault("reportedAvgCost", "50000"), CultureInfo.InvariantCulture);
            var expectedMwac = FinancialOracleEngine.ComputeExpectedMwac(exQty, exCost, inQty, inCost);
            passed = Math.Abs(reportedAvg - expectedMwac) <= 0.01m;
            actual = passed ? $"MWAC verified ({expectedMwac:N4})" : $"MWAC mismatch: reported={reportedAvg:N4} vs expected={expectedMwac:N4}";
            assertions.Add(new TestAssertionResult { Name = "MwacOracle", Passed = passed, Expected = $"{expectedMwac:N4}", Actual = $"{reportedAvg:N4}" });
        }

        sw.Stop();
        var evPath = Path.Combine(request.ArtifactDirectory, $"fin_{request.TestRunId:N}_{request.TestCase.CaseCode}.json");
        await File.WriteAllTextAsync(evPath, JsonSerializer.Serialize(new { rule, passed, actual, assertions }, new JsonSerializerOptions { WriteIndented = true }), ct);

        return new RunnerExecutionOutput
        {
            Succeeded = passed,
            ExitCode = passed ? 0 : 1,
            Artifacts = new() { new RunnerArtifactOutput { EvidenceType = "JSON", FileName = Path.GetFileName(evPath), FullPath = evPath } },
            Results = new()
            {
                new NormalizedTestResult
                {
                    TestCaseCode = request.TestCase.CaseCode,
                    TestCaseTitle = request.TestCase.Title,
                    TestRunId = request.TestRunId,
                    Attempt = request.AttemptNo,
                    Status = passed ? TestResultStatus.PASS : TestResultStatus.FAIL,
                    FailureCategory = passed ? FailureCategory.NONE : FailureCategory.BUSINESS_RULE_FAILURE,
                    DurationMs = sw.ElapsedMilliseconds,
                    Expected = request.TestCase.ExpectedOutcome,
                    Actual = actual,
                    EnvironmentCode = request.Environment.EnvCode,
                    CommitHash = request.CommitHash,
                    CorrelationId = request.CorrelationId,
                    Assertions = assertions
                }
            }
        };
    }

    public Task CleanupAsync(RunnerExecutionRequest request, CancellationToken ct = default) => Task.CompletedTask;
}

/// <summary>
/// Read-Only Parameterized SQL Assertion Runner Adapter (Module 10 — Acceptance Scenario #4).
/// Strictly forbids ALL write/DDL/EXEC statements (Zero SQL Mutation Console).
/// </summary>
public sealed class SqlReadOnlyAssertionRunnerAdapter : IRunnerAdapter
{
    private static readonly Regex ForbiddenSqlRegex = new(
        @"\b(INSERT|UPDATE|DELETE|DROP|ALTER|TRUNCATE|MERGE|EXEC|EXECUTE|CREATE|GRANT|REVOKE|DENY|SP_|XP_|SHUTDOWN)\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Dictionary<string, string> AllowlistedQueryTemplates = new(StringComparer.OrdinalIgnoreCase)
    {
        ["accounting.gl-unbalanced-count"] = "SELECT COUNT(*) FROM Shop_AccountingDb.acc.JournalEntries WHERE TotalDebit <> TotalCredit",
        ["inventory.broken-balance-count"] = "SELECT COUNT(*) FROM Shop_InventoryDb.inv.InventoryBalances WHERE QtyOnHand < 0 OR QtyReserved < 0 OR QtyReserved > QtyOnHand",
        ["inventory.zero-cost-stock-count"] = "SELECT COUNT(*) FROM Shop_InventoryDb.inv.InventoryBalances WHERE AvgCost = 0 AND QtyOnHand > 0",
        ["order.missing-exact-cogs-count"] = "SELECT COUNT(*) FROM Shop_OrderDb.ord.SalesOrderLines WHERE UnitCostSnapshot IS NULL",
        ["identity.non-pbkdf2-user-count"] = "SELECT COUNT(*) FROM Shop_IdentityDb.iam.Users WHERE PasswordHash NOT LIKE 'PBKDF2$%'"
    };

    public RunnerAdapterInfo Info => new(
        "sql-readonly-assertion",
        "SQL Server Read-Only Allowlisted Assertion Runner",
        new[] { "DATABASE", "SQL_READONLY", "DATA_INTEGRITY" });

    public Task<IReadOnlyList<string>> DiscoverAsync(string workspaceRoot, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<string>>(AllowlistedQueryTemplates.Keys.OrderBy(k => k).ToList());

    public static bool IsQuerySafeReadOnly(string sql) =>
        !string.IsNullOrWhiteSpace(sql)
        && sql.TrimStart().StartsWith("SELECT", StringComparison.OrdinalIgnoreCase)
        && !sql.Contains(';')
        && !ForbiddenSqlRegex.IsMatch(sql);

    public (bool IsValid, string? Error) ValidateConfiguration(RunnerExecutionRequest request)
    {
        if (!request.TestCase.AdapterConfig.TryGetValue("queryRef", out var queryRef) || !AllowlistedQueryTemplates.TryGetValue(queryRef, out var sql))
            return (false, $"Unregistered or forbidden queryRef '{request.TestCase.AdapterConfig.GetValueOrDefault("queryRef")}'. Only allowlisted read-only templates are permitted.");

        if (!IsQuerySafeReadOnly(sql))
            return (false, "Query template failed read-only safety validation.");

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
        var queryRef = request.TestCase.AdapterConfig["queryRef"];
        var sql = AllowlistedQueryTemplates[queryRef];
        var expectedScalar = decimal.Parse(request.TestCase.AdapterConfig.GetValueOrDefault("expectedEquals", "0"), CultureInfo.InvariantCulture);
        var host = request.Environment.DatabaseHostRef ?? Environment.GetEnvironmentVariable("ERP_SQL_SERVER") ?? "localhost";
        var connStr = $"Server={host};Integrated Security=True;TrustServerCertificate=True;ApplicationIntent=ReadOnly;Connect Timeout=5;";

        try
        {
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(sql, conn) { CommandTimeout = 15 };
            var scalarObj = await cmd.ExecuteScalarAsync(ct);
            var actualVal = Convert.ToDecimal(scalarObj ?? 0m, CultureInfo.InvariantCulture);
            sw.Stop();

            var passed = actualVal == expectedScalar;
            var evPath = Path.Combine(request.ArtifactDirectory, $"sql_{request.TestRunId:N}_{request.TestCase.CaseCode}.json");
            await File.WriteAllTextAsync(evPath, JsonSerializer.Serialize(new
            {
                queryRef,
                server = host,
                expectedEquals = expectedScalar,
                actual = actualVal,
                passed
            }, new JsonSerializerOptions { WriteIndented = true }), ct);

            return new RunnerExecutionOutput
            {
                Succeeded = passed,
                ExitCode = passed ? 0 : 1,
                Artifacts = new() { new RunnerArtifactOutput { EvidenceType = "SQL", FileName = Path.GetFileName(evPath), FullPath = evPath } },
                Results = new()
                {
                    new NormalizedTestResult
                    {
                        TestCaseCode = request.TestCase.CaseCode,
                        TestCaseTitle = request.TestCase.Title,
                        TestRunId = request.TestRunId,
                        Attempt = request.AttemptNo,
                        Status = passed ? TestResultStatus.PASS : TestResultStatus.FAIL,
                        FailureCategory = passed ? FailureCategory.NONE : FailureCategory.DATA_INTEGRITY_FAILURE,
                        DurationMs = sw.ElapsedMilliseconds,
                        Expected = $"Scalar({queryRef}) == {expectedScalar}",
                        Actual = $"Scalar({queryRef}) == {actualVal}",
                        EnvironmentCode = request.Environment.EnvCode,
                        CommitHash = request.CommitHash,
                        CorrelationId = request.CorrelationId,
                        Assertions = new() { new TestAssertionResult { Name = queryRef, Passed = passed, Expected = expectedScalar.ToString(CultureInfo.InvariantCulture), Actual = actualVal.ToString(CultureInfo.InvariantCulture) } }
                    }
                }
            };
        }
        catch (Exception ex)
        {
            sw.Stop();
            var isSqlOffline = ex is SqlException || ex.InnerException is System.Net.Sockets.SocketException;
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
                        Status = isSqlOffline ? TestResultStatus.BLOCKED : TestResultStatus.ERROR,
                        FailureCategory = FailureCategory.INFRASTRUCTURE_ERROR,
                        DurationMs = sw.ElapsedMilliseconds,
                        Expected = request.TestCase.ExpectedOutcome,
                        Actual = isSqlOffline
                            ? $"SQL Server dependency unavailable ({host}): {SecretRedactor.Redact(ex.Message)}"
                            : SecretRedactor.Redact(ex.Message),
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
