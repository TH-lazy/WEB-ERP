using System.Data;
using ERP.QA.Domain.Entities;
using ERP.QA.Infrastructure;
using Xunit;

namespace ERP.QA.PlatformTests;

public class SqlQaStoredProcedureClientTests
{
    private sealed class CapturingSpExecutor : IQaSpExecutor
    {
        public List<(string SpName, object? Parameters)> Calls { get; } = new();

        public Task<T?> QueryFirstOrDefaultAsync<T>(string spName, object? param = null, CancellationToken ct = default)
        {
            Calls.Add((spName, param));
            return Task.FromResult(default(T));
        }

        public Task ExecuteAsync(string spName, object? param = null, CancellationToken ct = default)
        {
            Calls.Add((spName, param));
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task SqlQaStoredProcedureClient_ShouldInvokeAll7ShopQaDbStoredProcedures()
    {
        var executor = new CapturingSpExecutor();
        var client = new SqlQaStoredProcedureClient("Server=localhost;Database=Shop_QaDb;", executor);

        await client.GetDashboardSummaryViaSpAsync();
        await client.WriteAuditViaSpAsync(new QaAuditLogRecord
        {
            Actor = "qa-02",
            ActorRole = "QA_LEAD",
            ActionType = "RUN_START",
            TargetType = "TEST_RUN",
            TargetId = "RUN-01",
            Outcome = "OK",
            CorrelationId = "CORR-1",
            DetailsJson = "{\"token\":\"Bearer secret-abc\"}"
        });
        await client.CreateTestCaseViaSpAsync(new QaTestCaseCreateRequest(
            Guid.NewGuid(), "TC-001", "Order Checkout", "ORDER", "REQ-01", "API", "P0", "HIGH",
            "xunit", "{}", "200 OK", "APPROVED", "qa-02", "{}"));
        await client.EnqueueTestRunViaSpAsync(new QaTestRunEnqueueRequest(
            Guid.NewGuid(), "RUN-001", null, Guid.NewGuid(), "abc123", "CORR-2", "qa-02", 1, 2));
        await client.AcquireNextJobViaSpAsync("worker-01", 90);
        await client.RecordTestResultViaSpAsync(new QaTestResultRecordRequest(
            Guid.NewGuid(), "TC-001", 1, "PASS", null, 120, "200 OK", "200 OK", "[]"));
        await client.CreateOrDeduplicateDefectViaSpAsync(new QaDefectUpsertRequest(
            Guid.NewGuid(), "DEF-001", "fp-sha256", "Oversell bug", "INVENTORY", "S0_BLOCKER",
            "P0", "CONCURRENCY", Guid.NewGuid(), "TC-001", "0 oversell", "1 oversell", "Use UPDLOCK", "qa-02"));

        var spNames = executor.Calls.Select(c => c.SpName).ToList();
        Assert.Equal(7, spNames.Count);
        Assert.Contains("qar.usp_Dashboard_GetSummary", spNames);
        Assert.Contains("aud.usp_AuditLog_Write", spNames);
        Assert.Contains("qat.usp_TestCase_Create", spNames);
        Assert.Contains("qae.usp_TestRun_Enqueue", spNames);
        Assert.Contains("qae.usp_Job_AcquireNext", spNames);
        Assert.Contains("qae.usp_TestResult_Record", spNames);
        Assert.Contains("qad.usp_Defect_CreateOrDeduplicate", spNames);
    }

    [Fact]
    public void QaComposeStack_ShouldContainIsolatedSqlRedisRabbitMqK6AndPlaywright()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "deploy.manifest.json")))
            dir = dir.Parent;
        Assert.NotNull(dir);

        var composePath = Path.Combine(dir!.FullName, "infra", "docker-compose.qa.yml");
        Assert.True(File.Exists(composePath), "infra/docker-compose.qa.yml must exist");
        var yaml = File.ReadAllText(composePath);
        Assert.Contains("sqlserver-qa:", yaml);
        Assert.Contains("redis-qa:", yaml);
        Assert.Contains("rabbitmq-qa:", yaml);
        Assert.Contains("k6-runner:", yaml);
        Assert.Contains("playwright-runner:", yaml);
        Assert.DoesNotContain("P@ssw0rd", yaml, StringComparison.OrdinalIgnoreCase);
    }
}
