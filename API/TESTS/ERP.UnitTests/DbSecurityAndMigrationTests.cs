using System;
using System.IO;
using System.Linq;
using Xunit;

namespace ERP.UnitTests;

public class DbSecurityAndMigrationTests
{
    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "deploy.manifest.json")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return dir!.FullName;
    }

    [Fact]
    public void LeastPrivilegeProvisionScript_ShouldBePureAscii_CoverAll10Dbs_AndNeverGrantDbOwner()
    {
        var root = FindRepoRoot();
        var path = Path.Combine(root, "scripts", "provision-least-privilege-db-users.ps1");
        Assert.True(File.Exists(path), "scripts/provision-least-privilege-db-users.ps1 must exist");
        var content = File.ReadAllText(path);

        Assert.DoesNotContain(content, c => c > 127);
        Assert.Contains("Shop_IdentityDb", content);
        Assert.Contains("Shop_CatalogDb", content);
        Assert.Contains("Shop_InventoryDb", content);
        Assert.Contains("Shop_OrderDb", content);
        Assert.Contains("Shop_PurchaseDb", content);
        Assert.Contains("Shop_CrmDb", content);
        Assert.Contains("Shop_SettingsDb", content);
        Assert.Contains("Shop_PlatformDb", content);
        Assert.Contains("Shop_AccountingDb", content);
        Assert.Contains("Shop_PrintDb", content);
        Assert.Contains("GRANT EXECUTE ON SCHEMA", content);
        Assert.DoesNotContain("ADD MEMBER [db_owner]", content, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("sp_addrolemember 'db_owner'", content, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("sysadmin", content, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DeploySqlScript_ShouldBePureAscii_AndRecordSchemaMigrationHistory()
    {
        var root = FindRepoRoot();
        var path = Path.Combine(root, "scripts", "deploy-sql-and-seed.ps1");
        var content = File.ReadAllText(path);

        Assert.DoesNotContain(content, c => c > 127);
        Assert.Contains("SchemaMigrationHistory", content);
        Assert.Contains("SHA256", content);
    }
}
