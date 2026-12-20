using InventoryService.Services;
using Xunit;

namespace ERP.UnitTests;

public class QuickStockInCostLayerTests
{
    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "deploy.manifest.json")))
        {
            dir = dir.Parent;
        }
        return dir?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    [Fact]
    [Trait("Category", "PrivateSql")]
        public void QuickStockInSp_PopulatesInventoryCostLayers_AfterIdempotencyGuard()
    {
        var sqlPath = Path.Combine(FindRepoRoot(), "SQL", "Func", "17_V17_SaaS_Themes_Promotions_Procedures.sql");
        var sql = File.ReadAllText(sqlPath);
        var startIdx = sql.IndexOf("CREATE OR ALTER PROCEDURE inv.usp_QuickStockIn", StringComparison.OrdinalIgnoreCase);
        Assert.True(startIdx >= 0, "inv.usp_QuickStockIn not found in SQL script.");
        var endIdx = sql.IndexOf("\nGO", startIdx, StringComparison.OrdinalIgnoreCase);
        var procBody = endIdx > startIdx ? sql[startIdx..endIdx] : sql[startIdx..];

        var idempIdx = procBody.IndexOf("inv.ActionIdempotency", StringComparison.OrdinalIgnoreCase);
        var layerIdx = procBody.IndexOf("inv.InventoryCostLayers", StringComparison.OrdinalIgnoreCase);

        Assert.True(idempIdx > 0, "Idempotency guard missing in inv.usp_QuickStockIn.");
        Assert.True(layerIdx > idempIdx, "inv.usp_QuickStockIn must populate inv.InventoryCostLayers after the idempotency guard.");
        Assert.Contains("QUICK_IN", procBody, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void QuickStockInCostLayer_ComputesExactValue_AndBlocksDuplicateIdempotencyReplay()
    {
        var tracker = new QuickStockInCostLayerTracker();
        var key = Guid.NewGuid();
        var first = tracker.RecordReceipt(key, 10m, 50000m, "LOT-Q1");
        var replay = tracker.RecordReceipt(key, 10m, 50000m, "LOT-Q1");

        Assert.False(first.IsIdempotentReplay);
        Assert.True(replay.IsIdempotentReplay);
        Assert.Single(tracker.Layers);
        Assert.Equal(10m, tracker.Layers[0].RemainingQty);
        Assert.Equal(500000m, tracker.Layers[0].TotalValue);
    }
}
