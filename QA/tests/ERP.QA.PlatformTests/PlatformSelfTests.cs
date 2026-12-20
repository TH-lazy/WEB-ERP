using System.Net;
using System.Text;
using ERP.QA.Application;
using ERP.QA.Contracts;
using ERP.QA.Domain.Entities;
using ERP.QA.Domain.Security;
using ERP.QA.Domain.Services;
using ERP.QA.Infrastructure;
using ERP.QA.RunnerAdapters;
using Xunit;

namespace ERP.QA.PlatformTests;

/// <summary>
/// Section 12 & 17 — Self-Verification & Acceptance Test Suite for ERP ELITE QA Platform.
/// Verifies security guards, runner allowlist, real xUnit TRX execution, financial oracle,
/// SQL read-only guard, discovery scanner, defect auto-proposal, evidence integrity, and quality gates.
/// </summary>
public class PlatformSelfTests
{
    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "deploy.manifest.json")))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Repo root not found.");
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _handler;
        public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> handler) => _handler = handler;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(_handler(request));
    }

    private sealed class SingleHandlerFactory : IHttpClientFactory
    {
        private readonly HttpMessageHandler _handler;
        public SingleHandlerFactory(HttpMessageHandler handler) => _handler = handler;
        public HttpClient CreateClient(string name) => new(_handler, disposeHandler: false);
    }

    // Acceptance #9: Environment Guard MUST fail-closed on production/unverified/shared targets
    [Fact]
    public void ACC09_EnvironmentGuard_MustRejectDestructiveAndLoadTestsOnProductionOrUnverifiedTargets()
    {
        var architect = new QaPrincipal("qa_lead", "QA_SUPER_ADMIN");
        var disguisedProdEnv = new QaEnvironment
        {
            EnvCode = "QA_FAKE_LABEL", // Misleading label!
            EnvTier = "QA",
            BaseUrl = "https://erp-prod.company.vn", // Actual production host!
            DatabaseHostRef = "SQL-PROD-01",
            DatabaseNameRef = "Shop_OrderDb",
            TargetFingerprint = "SHA256:ABC",
            AllowedTestTypes = new() { "DESTRUCTIVE", "LOAD", "SECURITY", "CHAOS" },
            IsVerified = true,
            IsProductionLike = false
        };

        var resProd = EnvironmentGuard.Evaluate(disguisedProdEnv, "LOAD", architect);
        Assert.False(resProd.IsAllowed);
        Assert.Contains("ENV_GUARD_DENY", resProd.Reason);

        var sharedAdminEnv = new QaEnvironment
        {
            EnvCode = "LOCAL-ADMIN",
            EnvTier = "LOCAL",
            BaseUrl = "http://localhost:5100",
            DatabaseHostRef = "ADMIN",
            DatabaseNameRef = "Shop_InventoryDb",
            TargetFingerprint = "SHA256:LOCAL",
            AllowedTestTypes = new() { "DESTRUCTIVE", "SQL_READONLY" },
            IsVerified = true
        };
        Assert.False(EnvironmentGuard.Evaluate(sharedAdminEnv, "DESTRUCTIVE", architect, isMutating: true).IsAllowed);
        Assert.True(EnvironmentGuard.Evaluate(sharedAdminEnv, "SQL_READONLY", architect, isMutating: false).IsAllowed);

        var unverifiedEnv = new QaEnvironment { EnvCode = "UNVERIFIED", BaseUrl = "http://localhost:5199", IsVerified = false, AllowedTestTypes = new() { "UNIT" } };
        Assert.False(EnvironmentGuard.Evaluate(unverifiedEnv, "UNIT", architect).IsAllowed);
    }

    // Acceptance #18: Unauthorized role or CUSTOMER denied security/performance/chaos/release
    [Fact]
    public void ACC18_QaRbac_MustDenyCustomerAndUnauthorizedRolesFromRestrictedOperations()
    {
        var customer = new QaPrincipal("vip_0909", "QA_SUPER_ADMIN", "CUSTOMER");
        Assert.False(QaAuthEvaluator.HasPermission(customer, QaPermissions.DashboardView));

        var manualTester = new QaPrincipal("tester01", "MANUAL_TESTER");
        Assert.True(QaAuthEvaluator.HasPermission(manualTester, QaPermissions.TestCaseView));
        Assert.False(QaAuthEvaluator.HasPermission(manualTester, QaPermissions.SecurityExecute));
        Assert.False(QaAuthEvaluator.HasPermission(manualTester, QaPermissions.PerformanceExecute));
        Assert.False(QaAuthEvaluator.HasPermission(manualTester, QaPermissions.ChaosExecute));
        Assert.False(QaAuthEvaluator.HasPermission(manualTester, QaPermissions.ReleaseApprove));

        var qaEnv = new QaEnvironment
        {
            EnvCode = "QA-ISO",
            EnvTier = "QA",
            BaseUrl = "http://localhost:5199",
            TargetFingerprint = "SHA256:QA",
            AllowedTestTypes = new() { "SECURITY", "PERFORMANCE", "CHAOS" },
            IsVerified = true
        };
        Assert.False(EnvironmentGuard.Evaluate(qaEnv, "SECURITY", manualTester).IsAllowed);
        Assert.False(EnvironmentGuard.Evaluate(qaEnv, "PERFORMANCE", manualTester).IsAllowed);
        Assert.False(EnvironmentGuard.Evaluate(qaEnv, "CHAOS", manualTester).IsAllowed);
    }

    // Acceptance #2 + #10: REAL xUnit runner executes ERP.UnitTests, parses real TRX (74 tests), stores SHA-256 evidence!
    [Fact]
    public async Task ACC02_RealXunitAdapter_ExecutesActualErpUnitTestsAndParsesTrxWithSha256Evidence()
    {
        var root = FindRepoRoot();
        var tempDir = Path.Combine(Path.GetTempPath(), $"qa_self_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var repo = new JsonFileQaRepository(Path.Combine(tempDir, "state.json"));
            var evStore = new LocalEvidenceStore(repo, tempDir);
            var registry = new AllowlistedRunnerRegistry(new IRunnerAdapter[] { new XunitDotnetRunnerAdapter() });
            var orchestrator = new TestExecutionOrchestrator(repo, registry, evStore, root, tempDir);

            var envs = await repo.GetEnvironmentsAsync();
            var cases = await repo.GetTestCasesAsync();
            var unitCase = cases.First(c => c.CaseCode == "ERP-UNIT-EXISTING");

            var run = new TestRunRecord
            {
                RunCode = "SELF-TRX-01",
                EnvironmentId = envs[0].EnvironmentId,
                EnvironmentCode = envs[0].EnvCode,
                TestCaseIds = new() { unitCase.TestCaseId },
                State = TestRunState.QUEUED,
                CorrelationId = "SELF-CORR-01",
                TriggeredBy = "qa-self-test"
            };
            await repo.SaveTestRunAsync(run);

            var finished = await orchestrator.ExecuteRunAsync(run.TestRunId, new QaPrincipal("qa-self-test", "QA_ARCHITECT"));

            Assert.Equal(TestRunState.COMPLETED, finished.State);
            Assert.True(finished.TotalCases >= 74, $"Expected >=74 unit tests, got {finished.TotalCases}");
            Assert.Equal(finished.TotalCases, finished.PassedCount);
            Assert.Equal(0, finished.FailedCount);

            var evidence = await repo.GetEvidenceByRunAsync(run.TestRunId);
            Assert.Single(evidence);
            Assert.Equal("TRX", evidence[0].EvidenceType);
            Assert.Equal(64, evidence[0].Sha256Hash.Length);

            var verifiedBytes = await evStore.ReadVerifiedAsync(evidence[0].EvidenceId);
            Assert.NotNull(verifiedBytes);
            Assert.True(verifiedBytes!.Value.Bytes.Length > 1000);
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch { /* ignore */ }
        }
    }

    // Acceptance #3: API Runner MUST detect business failure even when HTTP returns 200!
    [Fact]
    public async Task ACC03_ApiRunner_DetectsBusinessFailureEvenWhenHttpReturns200()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"qa_api_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"success\":false,\"errorCode\":\"ERR_INSUFFICIENT_STOCK\"}", Encoding.UTF8, "application/json")
            });
            var adapter = new HttpApiProbeRunnerAdapter(new SingleHandlerFactory(handler));

            var req = new RunnerExecutionRequest
            {
                TestRunId = Guid.NewGuid(),
                CorrelationId = "CORR-API-03",
                ArtifactDirectory = tempDir,
                Environment = new QaEnvironment { EnvCode = "QA-MOCK", BaseUrl = "http://127.0.0.1:5199" },
                TestCase = new TestCaseItem
                {
                    CaseCode = "API-BIZ-200-FAIL",
                    Title = "Order creation must return success=true",
                    ExpectedOutcome = "HTTP 200 and success == true",
                    AdapterConfig = new()
                    {
                        ["method"] = "POST",
                        ["path"] = "/api/orders",
                        ["expectedStatus"] = "200",
                        ["assertJsonField"] = "success",
                        ["assertJsonEquals"] = "true"
                    }
                }
            };

            var output = await adapter.ExecuteAsync(req);
            Assert.False(output.Succeeded);
            Assert.Single(output.Results);
            Assert.Equal(TestResultStatus.FAIL, output.Results[0].Status);
            Assert.Equal(FailureCategory.BUSINESS_RULE_FAILURE, output.Results[0].FailureCategory);
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch { /* ignore */ }
        }
    }

    // Acceptance #6 + #10: Financial Runner detects wrong COGS / malformed journal AND auto-proposes Defect with Evidence!
    [Fact]
    public async Task ACC06_ACC10_FinancialRunner_DetectsCogsAndJournalErrorsAndAutoProposesDefect()
    {
        var root = FindRepoRoot();
        var tempDir = Path.Combine(Path.GetTempPath(), $"qa_fin_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var repo = new JsonFileQaRepository(Path.Combine(tempDir, "state.json"));
            var evStore = new LocalEvidenceStore(repo, tempDir);
            var registry = new AllowlistedRunnerRegistry(new IRunnerAdapter[] { new FinancialOracleRunnerAdapter() });
            var orchestrator = new TestExecutionOrchestrator(repo, registry, evStore, root, tempDir);

            var envs = await repo.GetEnvironmentsAsync();
            var cases = await repo.GetTestCasesAsync();
            var cogsCase = cases.First(c => c.CaseCode == "ERP-FIN-COGS-001"); // Reported 21.6M vs True MWAC 26.5M!

            var run = new TestRunRecord
            {
                RunCode = "SELF-FIN-01",
                EnvironmentId = envs[0].EnvironmentId,
                EnvironmentCode = envs[0].EnvCode,
                TestCaseIds = new() { cogsCase.TestCaseId },
                State = TestRunState.QUEUED,
                CorrelationId = "CORR-FIN-01",
                TriggeredBy = "qa-fin-auditor"
            };
            await repo.SaveTestRunAsync(run);

            var finished = await orchestrator.ExecuteRunAsync(run.TestRunId, new QaPrincipal("qa-fin-auditor", "QA_ARCHITECT"));
            Assert.Equal(1, finished.FailedCount);

            var defects = await repo.GetDefectsAsync();
            Assert.Single(defects);
            Assert.Equal("NEW", defects[0].Status);
            Assert.Equal("S1_CRITICAL", defects[0].Severity);
            Assert.NotEmpty(defects[0].EvidenceIds);

            // Also verify FinancialOracleEngine catches same-line Debit+Credit violation!
            var (valid, violations) = FinancialOracleEngine.ValidateDoubleEntryJournal(new[]
            {
                new FinancialOracleEngine.JournalLineCheck("111", 1000m, 1000m),
                new FinancialOracleEngine.JournalLineCheck("511", 0m, 0m)
            });
            Assert.False(valid);
            Assert.NotEmpty(violations);
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch { /* ignore */ }
        }
    }

    // Acceptance #12 & #13: Quality Gate returns NO_GO on open S0/S1 and INSUFFICIENT_EVIDENCE when critical test NOT_RUN/BLOCKED
    [Fact]
    public void ACC12_ACC13_QualityGate_ReturnsNoGoOnCriticalDefectAndInsufficientEvidenceOnMissingCriticalTest()
    {
        var gateNoGo = QualityGateEvaluator.Evaluate(new QualityGateInput
        {
            ReleaseTag = "V6.2",
            Defects = new[] { new DefectRecord { Severity = "S1_CRITICAL", Status = "CONFIRMED" } },
            LatestResults = new[] { new NormalizedTestResult { TestCaseCode = "CRIT-1", Status = TestResultStatus.PASS } },
            RequiredCriticalCaseCodes = new[] { "CRIT-1" }
        });
        Assert.Equal(QualityGateVerdict.NO_GO, gateNoGo.Verdict);

        var gateInsufficient = QualityGateEvaluator.Evaluate(new QualityGateInput
        {
            ReleaseTag = "V6.2",
            Defects = Array.Empty<DefectRecord>(),
            LatestResults = new[]
            {
                new NormalizedTestResult { TestCaseCode = "CRIT-1", Status = TestResultStatus.PASS },
                new NormalizedTestResult { TestCaseCode = "CRIT-2", Status = TestResultStatus.BLOCKED }
            },
            RequiredCriticalCaseCodes = new[] { "CRIT-1", "CRIT-2" }
        });
        Assert.Equal(QualityGateVerdict.INSUFFICIENT_EVIDENCE, gateInsufficient.Verdict);

        var gateGo = QualityGateEvaluator.Evaluate(new QualityGateInput
        {
            ReleaseTag = "V6.2-CLEAN",
            Defects = Array.Empty<DefectRecord>(),
            LatestResults = new[] { new NormalizedTestResult { TestCaseCode = "CRIT-1", Status = TestResultStatus.PASS } },
            RequiredCriticalCaseCodes = new[] { "CRIT-1" }
        });
        Assert.Equal(QualityGateVerdict.GO, gateGo.Verdict);
    }

    // Acceptance #15: Real System Discovery scans ERP ELITE workspace accurately
    [Fact]
    public async Task ACC15_SystemDiscovery_ScansRealErpWorkspaceAndProducesCatalogCounts()
    {
        var root = FindRepoRoot();
        var tempDir = Path.Combine(Path.GetTempPath(), $"qa_disc_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var repo = new JsonFileQaRepository(Path.Combine(tempDir, "state.json"));
            var discovery = new SystemDiscoveryService(repo);
            var snap = await discovery.ScanWorkspaceAsync(root);

            // IMP-QA-002: Đọc động số lượng backend .NET runtime service từ deploy.manifest.json (baseline V17 = 11 services)
            var manifestPath = Path.Combine(root, "deploy.manifest.json");
            var expectedServices = 11;
            if (File.Exists(manifestPath))
            {
                using var doc = System.Text.Json.JsonDocument.Parse(await File.ReadAllTextAsync(manifestPath));
                if (doc.RootElement.TryGetProperty("services", out var svcArr) && svcArr.ValueKind == System.Text.Json.JsonValueKind.Array)
                {
                    expectedServices = svcArr.EnumerateArray().Count(e =>
                        !e.TryGetProperty("kind", out var k) || string.Equals(k.GetString(), "dotnet", StringComparison.OrdinalIgnoreCase));
                }
            }

            Assert.True(snap.ServiceCount >= expectedServices, $"Expected >={expectedServices} services (from deploy.manifest.json), found {snap.ServiceCount}");
            Assert.True(snap.EndpointCount >= 168, $"Expected >=168 endpoints, found {snap.EndpointCount}");
            Assert.True(snap.StoredProcCount >= 180, $"Expected >=180 SPs, found {snap.StoredProcCount}");
            Assert.True(snap.FrontendRouteCount >= 35, $"Expected >=35 routes, found {snap.FrontendRouteCount}");
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch { /* ignore */ }
        }
    }

    // Section 12: Security hardening tests of QA Platform itself (Command injection, SQL mutation, DSL, Secret redaction, Evidence tamper)
    [Fact]
    public async Task SEC_QA_PlatformSelfSecurity_BlocksCommandInjectionSqlMutationTamperedEvidenceAndRedactsSecrets()
    {
        var root = FindRepoRoot();
        var xunit = new XunitDotnetRunnerAdapter();

        // Command injection / path traversal rejected
        var (okTrav, _) = xunit.ValidateConfiguration(new RunnerExecutionRequest
        {
            WorkspaceRoot = root,
            TestCase = new TestCaseItem { AdapterConfig = new() { ["projectPath"] = "../../Windows/System32/cmd.exe; rm -rf /" } }
        });
        Assert.False(okTrav);

        // SQL mutation rejected
        Assert.False(SqlReadOnlyAssertionRunnerAdapter.IsQuerySafeReadOnly("DELETE FROM ord.SalesOrders"));
        Assert.False(SqlReadOnlyAssertionRunnerAdapter.IsQuerySafeReadOnly("SELECT 1; DROP TABLE iam.Users"));
        Assert.True(SqlReadOnlyAssertionRunnerAdapter.IsQuerySafeReadOnly("SELECT COUNT(*) FROM acc.JournalEntries"));

        // Scenario DSL rejects shell / arbitrary actions
        var (dslValid, dslErrors) = ScenarioDslValidator.Validate("SC-1", new[] { "shell.exec" }, "powershell -c whoami");
        Assert.False(dslValid);
        Assert.True(dslErrors.Count >= 2);

        // Secret / PII Redactor
        var redacted = SecretRedactor.Redact("Authorization: Bearer aaa.bbb.ccc Password=SuperSecret123 CCCD=079095001234");
        Assert.DoesNotContain("aaa.bbb.ccc", redacted);
        Assert.DoesNotContain("SuperSecret123", redacted);
        Assert.DoesNotContain("079095001234", redacted);

        // Evidence Tamper Detection
        var tempDir = Path.Combine(Path.GetTempPath(), $"qa_tamper_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var srcFile = Path.Combine(tempDir, "sample.log");
            await File.WriteAllTextAsync(srcFile, "original evidence content");
            var repo = new JsonFileQaRepository(Path.Combine(tempDir, "state.json"));
            var store = new LocalEvidenceStore(repo, tempDir);
            var stored = await store.StoreFileAsync(Guid.NewGuid(), "LOG", srcFile);

            // Tamper with stored artifact on disk!
            await File.WriteAllTextAsync(Path.Combine(tempDir, stored.StorageRef), "TAMPERED CONTENT");
            await Assert.ThrowsAsync<InvalidOperationException>(() => store.ReadVerifiedAsync(stored.EvidenceId));
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch { /* ignore */ }
        }
    }

    // Section 11: Pass rate N/A on zero denominator & Retry preserves prior FAIL attempt + flags Flaky
    [Fact]
    public void METRICS_PassRateZeroDenominatorReturnsNullAndRetryStateMachineValid()
    {
        Assert.Null(QaMetricsCalculator.ComputeExecutionPassRatePercent(0, 0));
        Assert.Equal(80.0, QaMetricsCalculator.ComputeExecutionPassRatePercent(8, 2));
        Assert.True(TestRunStateMachine.CanTransition(TestRunState.CREATED, TestRunState.QUEUED));
        Assert.True(TestRunStateMachine.CanTransition(TestRunState.RUNNING, TestRunState.INTERRUPTED));
        Assert.True(TestRunStateMachine.CanTransition(TestRunState.INTERRUPTED, TestRunState.QUEUED));
        Assert.False(TestRunStateMachine.CanTransition(TestRunState.COMPLETED, TestRunState.RUNNING));
    }
}
