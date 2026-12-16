using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace ERP.UnitTests;

public class K8sAndBackupOpsTests
{
    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "deploy.manifest.json")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        return dir!.FullName;
    }

    [Fact]
    public void KubernetesClusterManifest_ShouldDefineAll11BackendServices_TlsIngress_AndZeroPlaintextSecrets()
    {
        var root = FindRepoRoot();
        var yamlPath = Path.Combine(root, "infra", "k8s", "erp-elite-cluster.yaml");
        Assert.True(File.Exists(yamlPath), "infra/k8s/erp-elite-cluster.yaml must exist");
        var yaml = File.ReadAllText(yamlPath);

        string[] expectedServices =
        {
            "api-gateway",
            "identity-service",
            "product-service",
            "order-service",
            "purchase-service",
            "crm-service",
            "settings-service",
            "platform-service",
            "accounting-service",
            "print-service",
            "inventory-service",
            "frontend-web"
        };

        foreach (var svc in expectedServices)
        {
            Assert.Matches(new Regex($@"kind:\s*Deployment[\s\S]*?name:\s*{Regex.Escape(svc)}\b"), yaml);
            Assert.Matches(new Regex($@"kind:\s*Service[\s\S]*?name:\s*{Regex.Escape(svc)}\b"), yaml);
        }

        Assert.Contains("tls:", yaml);
        Assert.Contains("secretName: erp-elite-tls-cert", yaml);
        Assert.Contains("Jwt__SecretKey", yaml);
        Assert.Contains("Security__DataEncryptionKey", yaml);
        Assert.Contains("Redis__ConnectionString", yaml);
        Assert.DoesNotContain("Password=", yaml, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("P@ssw0rd", yaml, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void BackupSqlPitrScript_ShouldBePureAscii_SupportDryRun_AbsolutePath_AndEditionDetection()
    {
        var root = FindRepoRoot();
        var scriptPath = Path.Combine(root, "scripts", "backup-sql-pitr.ps1");
        Assert.True(File.Exists(scriptPath), "scripts/backup-sql-pitr.ps1 must exist");
        var content = File.ReadAllText(scriptPath);

        var nonAscii = content.Where(ch => ch > 127).ToArray();
        Assert.Empty(nonAscii);
        Assert.Contains("[switch]$DryRun", content);
        Assert.Contains("GetFullPath", content);
        Assert.Contains("SERVERPROPERTY('Edition')", content);
        Assert.Contains("Express", content);
    }
}
