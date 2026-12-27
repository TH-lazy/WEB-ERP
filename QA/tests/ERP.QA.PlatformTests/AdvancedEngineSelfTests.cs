using ERP.QA.Application;
using ERP.QA.Domain.Entities;
using ERP.QA.Domain.Security;
using ERP.QA.Domain.Services;
using Xunit;

namespace ERP.QA.PlatformTests;

public sealed class AdvancedEngineSelfTests
{
    [Fact]
    public async Task All33AssertionOperators_And_VerdictRules_WorkStrictly()
    {
        var runId = Guid.NewGuid();
        var opsTested = new HashSet<AssertionOperator>();

        void Check(AssertionOperator op, object? actual, string? expected, string? secondary = null, object? before = null, string target = "field")
        {
            opsTested.Add(op);
            var res = AdvancedAssertionEngine.Evaluate(runId, "TC-OPS", new AssertionSpec
            {
                ValidationCategory = ValidationCategory.V04_BUSINESS_RULE,
                Target = target,
                Operator = op,
                ExpectedValue = expected,
                SecondaryExpectedValue = secondary,
                IsMandatory = true
            }, actual, "ev:unit", before);
            Assert.Equal(TestResultStatus.PASS, res.Status);
        }

        Check(AssertionOperator.Equals, "200", "200");
        Check(AssertionOperator.NotEquals, "400", "500");
        Check(AssertionOperator.GreaterThan, 10m, "5");
        Check(AssertionOperator.GreaterThanOrEqual, 10m, "10");
        Check(AssertionOperator.LessThan, 4m, "5");
        Check(AssertionOperator.LessThanOrEqual, 5m, "5");
        Check(AssertionOperator.Between, 201m, "200", "299");
        Check(AssertionOperator.Contains, "ERR_VALIDATION_FAILED", "VALIDATION");
        Check(AssertionOperator.NotContains, "OK", "Exception");
        Check(AssertionOperator.IsNull, null, null);
        Check(AssertionOperator.NotNull, "abc", "true");
        Check(AssertionOperator.IsEmpty, "", "true");
        Check(AssertionOperator.NotEmpty, "data", "true");
        Check(AssertionOperator.MatchesRegex, "SO-2026-0001", @"^SO-\d{4}-\d{4}$");
        Check(AssertionOperator.JsonPathEquals, "{\"order\":{\"status\":\"CONFIRMED\"}}", "CONFIRMED", target: "$.order.status");
        Check(AssertionOperator.SchemaValid, "{\"id\":\"1\",\"total\":100}", "id,total");
        Check(AssertionOperator.RowCount, 0, "0");
        Check(AssertionOperator.Exists, 1, "true");
        Check(AssertionOperator.NotExists, 0, "true");
        Check(AssertionOperator.NoDuplicate, 0, "0");
        Check(AssertionOperator.NoOrphan, 0, "0");
        Check(AssertionOperator.SumEquals, new[] { 10.50m, 20.25m, 9.25m }, "40.00");
        Check(AssertionOperator.SetEquals, new[] { "A", "B" }, "B,A");
        Check(AssertionOperator.BeforeAfterDelta, 95m, "-5", before: 100m);
        Check(AssertionOperator.WithinTolerance, 100.005m, "100.00", "0.01");
        Check(AssertionOperator.EventuallyEquals, "POSTED", "POSTED");
        Check(AssertionOperator.StateTransitionValid, true, "true");
        Check(AssertionOperator.EventOccurred, 1, "1");
        Check(AssertionOperator.EventEffectOnce, 1, "1");
        Check(AssertionOperator.FinancialBalance, (500_000m, 500_000m), "balanced");
        Check(AssertionOperator.InventoryConservation, (100m, 25m, 75m), "conserved");
        Check(AssertionOperator.TenantIsolation, 0, "0");
        Check(AssertionOperator.NoUnexpectedSideEffects, 0, "0");

        // Verify ALL 33 enum values are covered!
        Assert.Equal(33, opsTested.Count);
        Assert.Equal(Enum.GetValues<AssertionOperator>().Length, opsTested.Count);

        // Verify EventuallyEquals polling succeeds dynamically without fixed sleep
        int attempts = 0;
        var evRes = await AdvancedAssertionEngine.EvaluateEventuallyAsync(
            runId, "TC-EV",
            new AssertionSpec { ValidationCategory = ValidationCategory.V12_EVENT, Target = "outbox.status", Operator = AssertionOperator.EventuallyEquals, ExpectedValue = "PROCESSED" },
            () => Task.FromResult<object?>(++attempts >= 3 ? "PROCESSED" : "PENDING"),
            TimeSpan.FromSeconds(2),
            TimeSpan.FromMilliseconds(20));
        Assert.Equal(TestResultStatus.PASS, evRes.Status);
        Assert.True(attempts >= 3);

        // Acceptance Criterion #4: HTTP 200 passes, but Mandatory Business Rule fails -> Overall MUST be FAIL!
        var httpOk = AdvancedAssertionEngine.Evaluate(runId, "TC-HTTP200-BIZFAIL",
            new AssertionSpec { ValidationCategory = ValidationCategory.V01_HTTP, Target = "http.status", Operator = AssertionOperator.Equals, ExpectedValue = "200", IsMandatory = true }, 200);
        var bizFail = AdvancedAssertionEngine.Evaluate(runId, "TC-HTTP200-BIZFAIL",
            new AssertionSpec { ValidationCategory = ValidationCategory.V08_FINANCIAL, Target = "gl.balance", Operator = AssertionOperator.FinancialBalance, ExpectedValue = "balanced", IsMandatory = true }, (1_000_000m, 900_000m));
        Assert.Equal(TestResultStatus.PASS, httpOk.Status);
        Assert.Equal(TestResultStatus.FAIL, bizFail.Status);
        Assert.Equal(TestResultStatus.FAIL, AdvancedAssertionEngine.ComputeOverallVerdict(new[] { httpOk, bizFail }));

        // Unexecuted mandatory assertion -> MUST be BLOCKED!
        var unexec = new DetailedAssertionResult { IsMandatory = true, Status = TestResultStatus.NOT_RUN };
        Assert.Equal(TestResultStatus.BLOCKED, AdvancedAssertionEngine.ComputeOverallVerdict(new[] { httpOk, unexec }));
    }

    [Fact]
    public void InputValidationPayloadLibrary_HasAll26Classes_And_PrecisionAwareBoundaries()
    {
        var payloads = InputValidationPayloadLibrary.GetAllPayloads();
        Assert.Equal(26, payloads.Count);
        Assert.Contains(payloads, p => p.Category == "CrossTenantReference");
        Assert.Contains(payloads, p => p.Category == "DuplicateIMEI");
        Assert.Contains(payloads, p => p.Category == "UnexpectedFields");

        var decBva = InputValidationPayloadLibrary.GenerateNumericBoundaries("UnitPrice", 0m, 1000m, decimalScale: 2);
        Assert.Equal("-0.01", decBva.MinMinusOne);
        Assert.Equal("0.00", decBva.Min);
        Assert.Equal("0.01", decBva.MinPlusOne);
        Assert.Equal("999.99", decBva.MaxMinusOne);
        Assert.Equal("1000.00", decBva.Max);
        Assert.Equal("1000.01", decBva.MaxPlusOne);

        var strBva = InputValidationPayloadLibrary.GenerateStringLengthBoundaries("SkuCode", 1, 64);
        Assert.Equal("len=0", strBva.MinMinusOne);
        Assert.Equal("len=65", strBva.MaxPlusOne);
    }

    [Fact]
    public void ApiContractTestCaseGenerator_ParsesRealErpCodebase_And_TracksDataAnnotationsBaseline()
    {
        var workspaceRoot = LocateWorkspaceRoot();
        var brs = new BusinessRuleRegistryService();
        var sm = new StateMachineTestingEngine();
        var gen = new ApiContractTestCaseGenerator(brs, sm);

        var summary = gen.GenerateFromWorkspace(workspaceRoot, maxApiEndpointsPerModule: 4);
        Assert.True(summary.ControllersScanned >= 10, $"Expected >=10 controllers, found {summary.ControllersScanned}");
        Assert.True(summary.EndpointsParsed >= 50, $"Expected >=50 endpoints, found {summary.EndpointsParsed}");
        // IMP-QA-002: Đồng bộ baseline V17 — các module V7..V17 đã bổ sung >= 150 DataAnnotations trên DTO
        Assert.True(summary.DataAnnotationsFound >= 150, $"Expected >=150 DataAnnotations in V17 baseline, found {summary.DataAnnotationsFound}");
        Assert.True(summary.SqlConstraintsFound >= 50, $"Expected >=50 SQL constraints, found {summary.SqlConstraintsFound}");
        Assert.True(summary.Candidates.Count >= 40);
        Assert.Contains(summary.Candidates, c => c.DesignTechnique == "NEGATIVE");
        Assert.Contains(summary.Candidates, c => c.DesignTechnique == "BOUNDARY");
        Assert.Contains(summary.Candidates, c => c.DesignTechnique == "AUTHORIZATION");
        Assert.Contains(summary.Candidates, c => c.ApprovalStatus == "NEEDS_REVIEW");
    }

    [Fact]
    public void BusinessRules_And_11StateMachines_FlagConflictsAndDefects()
    {
        var brs = new BusinessRuleRegistryService();
        var rules = brs.GetAllRules();
        Assert.True(rules.Count >= 16);
        Assert.True(rules.Count(r => r.HasRequirementConflict) >= 5);
        Assert.Contains(rules, r => r.RuleCode == "BR-ORD-01" && r.HasRequirementConflict);
        Assert.Contains(rules, r => r.RuleCode == "BR-ACC-02" && r.HasRequirementConflict);

        var sm = new StateMachineTestingEngine();
        var models = sm.GetAllStateMachines();
        Assert.Equal(11, models.Count);
        var (okCancelShip, _, _) = sm.EvaluateTransition("SalesOrder", "CANCELLED", "SHIPPED");
        Assert.False(okCancelShip);
        var (okDraftRecv, _, _) = sm.EvaluateTransition("PurchaseOrder", "DRAFT", "RECEIVED");
        Assert.False(okDraftRecv);
        var (okConfirmShip, _, _) = sm.EvaluateTransition("SalesOrder", "CONFIRMED", "SHIPPED");
        Assert.True(okConfirmShip);
    }

    [Fact]
    public void AdvancedTestingTechniques_Pairwise_Property_Metamorphic_Differential_BoundedFuzz_AllWork()
    {
        var factors = new Dictionary<string, List<string>>
        {
            ["Channel"] = new() { "POS", "WEB" },
            ["Payment"] = new() { "COD", "VNPAY", "MOMO" },
            ["Role"] = new() { "CASHIER", "CUSTOMER" }
        };
        var hr = new List<Dictionary<string, string>>
        {
            new() { ["Channel"] = "WEB", ["Payment"] = "VNPAY", ["Role"] = "CUSTOMER" }
        };
        var pw = AdvancedTestingTechniquesEngine.GeneratePairwiseWithHighRiskOverride(factors, hr);
        Assert.True(pw.Count >= 6);
        Assert.Contains(pw, r => r["Channel"] == "WEB" && r["Payment"] == "VNPAY" && r["Role"] == "CUSTOMER");

        var (propOk, trials, violations) = AdvancedTestingTechniquesEngine.RunPropertyBasedFinancialAndInventoryTests(100, seed: 42);
        Assert.True(propOk, string.Join("; ", violations));
        Assert.Equal(100, trials);

        var (metaOk, _) = AdvancedTestingTechniquesEngine.RunMetamorphicOrderPermutationTest();
        Assert.True(metaOk);

        var (diffDetected, diffDetail) = AdvancedTestingTechniquesEngine.RunDifferentialFormulaVatTest();
        Assert.True(diffDetected, diffDetail);

        var fuzz = AdvancedTestingTechniquesEngine.GenerateBoundedFuzzInputs(999); // Must cap at 30!
        Assert.True(fuzz.Count <= 30 && fuzz.Count >= 10);
    }

    [Fact]
    public void IntelligentCoverageAnalyzer_ReportsAll19Dimensions_And_FlagsApisMissingNegativeTests()
    {
        var brs = new BusinessRuleRegistryService();
        var sm = new StateMachineTestingEngine();
        var analyzer = new IntelligentCoverageAnalyzer();

        var catalog = new List<CatalogComponent>
        {
            new() { ComponentType = "API", ServiceName = "OrderService", ComponentCode = "POST /api/orders" },
            new() { ComponentType = "API", ServiceName = "ProductService", ComponentCode = "GET /api/products" },
            new() { ComponentType = "STORED_PROC", ServiceName = "Shop_OrderDb", ComponentCode = "ord.usp_Order_Create" },
            new() { ComponentType = "TABLE", ServiceName = "Shop_OrderDb", ComponentCode = "ord.SalesOrders" },
            new() { ComponentType = "ROUTE", ServiceName = "WEB", ComponentCode = "/checkout" }
        };
        var regCases = new List<TestCaseItem>
        {
            new() { CaseCode = "API-POS-01", Title = "Happy path get products", TestType = "API", AdapterKey = "http-api-probe", AdapterConfig = new() { ["path"] = "/api/products" } }
        };

        var report = analyzer.Analyze(catalog, regCases, new List<NormalizedTestResult>(), new List<GeneratedTestCaseCandidate>(), brs.GetAllRules(), sm.GetAllStateMachines(), new List<DetailedAssertionResult>());
        Assert.Equal(19, report.Dimensions.Count);
        Assert.Contains(report.ApisMissingNegativeTests, x => x.Contains("/api/orders"));
        Assert.Contains(report.ApisHappyPathOnly, x => x.Contains("/api/products"));
    }

    [Fact]
    public void EnvironmentGuard_StrictlyBlocksDestructiveOrMutatingTestsOnProductionLikeEnv()
    {
        var prodEnv = new QaEnvironment
        {
            EnvCode = "ADMIN-PROD",
            EnvTier = "PRODUCTION",
            BaseUrl = "http://localhost:5100",
            TargetFingerprint = "sql-admin-live",
            IsVerified = true,
            IsProductionLike = true,
            AllowedTestTypes = new() { "READ_ONLY", "SMOKE" }
        };

        var principal = new QaPrincipal("qa-test", "QA_ARCHITECT");
        Assert.False(EnvironmentGuard.Evaluate(prodEnv, "DESTRUCTIVE", principal, isMutating: true).IsAllowed);
        Assert.False(EnvironmentGuard.Evaluate(prodEnv, "LOAD", principal, isMutating: true).IsAllowed);
        Assert.False(EnvironmentGuard.Evaluate(prodEnv, "CHAOS", principal, isMutating: true).IsAllowed);
        Assert.False(EnvironmentGuard.Evaluate(prodEnv, "CONCURRENCY_WRITE", principal, isMutating: true).IsAllowed);
        Assert.True(EnvironmentGuard.Evaluate(prodEnv, "READ_ONLY", principal, isMutating: false).IsAllowed);
    }

    private static string LocateWorkspaceRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "deploy.manifest.json"))) return dir.FullName;
            dir = dir.Parent;
        }
        return Directory.GetCurrentDirectory();
    }
}
