using ERP.QA.Domain.Entities;
using ERP.QA.Domain.Security;
using Xunit;

namespace ERP.QA.PlatformTests;

public class ChaosGuardPolicyTests
{
    [Fact]
    public void EvaluateChaosRunner_OnSharedAdminOrStagingOrProd_MustFailClosedWithErrEnvGuardBlocked()
    {
        var admin = new QaPrincipal("qa_sre", "QA_SUPER_ADMIN");

        var sharedLocal = new QaEnvironment
        {
            EnvCode = "LOCAL-SHARED",
            EnvTier = "LOCAL",
            BaseUrl = "http://localhost:5100",
            DatabaseHostRef = "ADMIN",
            DatabaseNameRef = "Shop_OrderDb",
            TargetFingerprint = "SHA256:LOCAL",
            AllowedTestTypes = new() { "CHAOS" },
            IsVerified = true
        };

        var resShared = EnvironmentGuard.EvaluateChaosRunner(sharedLocal, admin, "toxiproxy-erp-faults");
        Assert.False(resShared.IsAllowed);
        Assert.Contains("ERR_ENV_GUARD_BLOCKED", resShared.Reason);

        var prodEnv = new QaEnvironment
        {
            EnvCode = "PROD",
            EnvTier = "PRODUCTION",
            BaseUrl = "https://erp-prod.company.vn",
            DatabaseHostRef = "SQL-PROD",
            DatabaseNameRef = "Shop_OrderDb",
            TargetFingerprint = "SHA256:PROD",
            AllowedTestTypes = new() { "CHAOS" },
            IsVerified = true,
            IsProductionLike = true
        };

        var resProd = EnvironmentGuard.EvaluateChaosRunner(prodEnv, admin, "toxiproxy-erp-faults");
        Assert.False(resProd.IsAllowed);
        Assert.Contains("ERR_ENV_GUARD_BLOCKED", resProd.Reason);
    }

    [Fact]
    public void EvaluateChaosRunner_OnIsolatedQaWithAuthorizedPrincipalAndWhitelistedRunner_ShouldAllow()
    {
        var admin = new QaPrincipal("qa_sre", "QA_SUPER_ADMIN");
        var isolatedQa = new QaEnvironment
        {
            EnvCode = "QA-ISOLATED-DOCKER",
            EnvTier = "QA_ISOLATED",
            BaseUrl = "http://qa-gateway:5100",
            DatabaseHostRef = "sqlserver-qa",
            DatabaseNameRef = "Shop_QaIsolatedDb",
            TargetFingerprint = "SHA256:QA-ISO-01",
            AllowedTestTypes = new() { "CHAOS", "RESILIENCE" },
            IsVerified = true,
            IsProductionLike = false
        };

        var ok = EnvironmentGuard.EvaluateChaosRunner(isolatedQa, admin, "toxiproxy-erp-faults");
        Assert.True(ok.IsAllowed);

        var unknownRunner = EnvironmentGuard.EvaluateChaosRunner(isolatedQa, admin, "arbitrary-shell-script");
        Assert.False(unknownRunner.IsAllowed);
        Assert.Contains("ERR_ENV_GUARD_BLOCKED", unknownRunner.Reason);
    }

    [Fact]
    public void ChaosArtifactsAndDrDrill_ShouldExistAndBePureAscii()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "deploy.manifest.json")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        var root = dir!.FullName;

        var chaosJs = Path.Combine(root, "QA", "automation", "chaos", "toxiproxy-erp-faults.mjs");
        var drPs1 = Path.Combine(root, "QA", "automation", "chaos", "dr-restore-drill.ps1");
        var runbook = Path.Combine(root, "docs", "OPERATIONS_DR_RUNBOOK.md");

        Assert.True(File.Exists(chaosJs));
        Assert.True(File.Exists(drPs1));
        Assert.True(File.Exists(runbook));

        var drText = File.ReadAllText(drPs1);
        Assert.DoesNotContain(drText, c => c > 127);
        Assert.Contains("DBCC CHECKDB", drText);
    }
}
