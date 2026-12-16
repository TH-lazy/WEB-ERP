using System.Data;
using AccountingService.Data;
using Dapper;
using ERP.BuildingBlocks.Exceptions;

namespace AccountingService.Services;

public sealed record EntityTrialBalanceSnapshot(
    Guid OrganizationId,
    string EntityCode,
    decimal TotalAssets,
    decimal TotalLiabilities,
    decimal TotalEquity,
    decimal Revenue,
    decimal Cogs,
    decimal IntercompanyAr131,
    decimal IntercompanyAp331,
    decimal IntercompanyRevenue511,
    decimal IntercompanyCogs632);

public sealed record ConsolidatedFinancialResult(
    decimal ConsolidatedAssets,
    decimal ConsolidatedLiabilities,
    decimal ConsolidatedEquity,
    decimal ConsolidatedRevenue,
    decimal ConsolidatedCogs,
    decimal EliminatedArApAmount,
    decimal EliminatedRevenueCogsAmount,
    bool IsBalanceSheetBalanced);

public static class ConsolidationEngine
{
    public static ConsolidatedFinancialResult Consolidate(IReadOnlyList<EntityTrialBalanceSnapshot> entities)
    {
        if (entities == null || entities.Count == 0)
            throw new BusinessException("Cần ít nhất 1 pháp nhân để hợp nhất báo cáo tài chính.");

        var rawAssets = entities.Sum(e => e.TotalAssets);
        var rawLiab = entities.Sum(e => e.TotalLiabilities);
        var rawEquity = entities.Sum(e => e.TotalEquity);
        var rawRev = entities.Sum(e => e.Revenue);
        var rawCogs = entities.Sum(e => e.Cogs);

        // Eliminate matched intercompany AR (131) against AP (331)
        var icAr = entities.Sum(e => e.IntercompanyAr131);
        var icAp = entities.Sum(e => e.IntercompanyAp331);
        var elimArAp = Math.Min(icAr, icAp);

        // Eliminate matched intercompany Revenue (511) against COGS (632)
        var icRev = entities.Sum(e => e.IntercompanyRevenue511);
        var icCogs = entities.Sum(e => e.IntercompanyCogs632);
        var elimRevCogs = Math.Min(icRev, icCogs);

        var consAssets = rawAssets - elimArAp;
        var consLiab = rawLiab - elimArAp;
        var consEquity = rawEquity;
        var consRev = rawRev - elimRevCogs;
        var consCogs = rawCogs - elimRevCogs;

        return new ConsolidatedFinancialResult(
            ConsolidatedAssets: consAssets,
            ConsolidatedLiabilities: consLiab,
            ConsolidatedEquity: consEquity,
            ConsolidatedRevenue: consRev,
            ConsolidatedCogs: consCogs,
            EliminatedArApAmount: elimArAp,
            EliminatedRevenueCogsAmount: elimRevCogs,
            IsBalanceSheetBalanced: consAssets == (consLiab + consEquity));
    }
}

public sealed class ConsolidationAppService
{
    private readonly AccountingDbContext _db;
    public ConsolidationAppService(AccountingDbContext db) => _db = db;

    public async Task<List<dynamic>> GetConsolidatedTrialBalanceAsync(Guid orgId, Guid? groupId, int days)
    {
        using var conn = _db.CreateConnection();
        var rows = await conn.QueryAsync<dynamic>(
            "acc.usp_Report_ConsolidatedTrialBalance",
            new { OrganizationId = orgId, GroupId = groupId, Days = Math.Clamp(days, 1, 3650) },
            commandType: CommandType.StoredProcedure);
        return rows.ToList();
    }

    public async Task<List<dynamic>> GetConsolidatedBalanceSheetAsync(Guid orgId, Guid? groupId, DateTime? asOfDate)
    {
        using var conn = _db.CreateConnection();
        var rows = await conn.QueryAsync<dynamic>(
            "acc.usp_Report_ConsolidatedBalanceSheet",
            new { OrganizationId = orgId, GroupId = groupId, AsOfDate = asOfDate?.Date },
            commandType: CommandType.StoredProcedure);
        return rows.ToList();
    }
}
