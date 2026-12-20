using AccountingService.Repositories;
using ERP.BuildingBlocks.Exceptions;
using Microsoft.Data.SqlClient;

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
    private readonly ConsolidationRepository _repo;
    public ConsolidationAppService(ConsolidationRepository repo) => _repo = repo;

    public async Task<List<dynamic>> GetConsolidatedTrialBalanceAsync(Guid orgId, Guid? groupId, int days)
    {
        if (orgId == Guid.Empty) throw new BusinessException("Thiếu OrganizationId khi hợp nhất Cân đối Phát sinh.");
        try { return await _repo.GetConsolidatedTrialBalanceAsync(orgId, groupId, days); }
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }

    public async Task<List<dynamic>> GetConsolidatedBalanceSheetAsync(Guid orgId, Guid? groupId, DateTime? asOfDate)
    {
        if (orgId == Guid.Empty) throw new BusinessException("Thiếu OrganizationId khi hợp nhất Bảng Cân đối Kế toán.");
        try { return await _repo.GetConsolidatedBalanceSheetAsync(orgId, groupId, asOfDate); }
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }
}
