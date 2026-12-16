using System.ComponentModel.DataAnnotations;
using System.Data;
using AccountingService.Data;
using Dapper;
using ERP.BuildingBlocks.Exceptions;
using Microsoft.Data.SqlClient;

namespace AccountingService.Services;

public sealed record BudgetAvailabilityDecision(
    bool IsAllowed,
    string Status,
    decimal UtilizationPercent,
    decimal RemainingAfterRequest);

public sealed record CostCenterLedgerEntry(
    string CostCenterCode,
    string AccountCode,
    decimal DebitAmount,
    decimal CreditAmount);

public sealed record CostCenterPnlSlice(
    string CostCenterCode,
    decimal Revenue,
    decimal Expense,
    decimal NetProfit);

public static class BudgetControllingEngine
{
    private static readonly HashSet<string> RevenueAccounts = new(StringComparer.OrdinalIgnoreCase) { "511", "515", "711" };
    private static readonly HashSet<string> ExpenseAccounts = new(StringComparer.OrdinalIgnoreCase) { "521", "627", "632", "635", "641", "642", "811" };

    public static BudgetAvailabilityDecision EvaluateBudgetAvailability(
        decimal budgetLimit,
        decimal actualSpent,
        decimal requestedAmount,
        string enforcementMode = "WARN",
        decimal warnThresholdPercent = 85m)
    {
        if (budgetLimit <= 0m || requestedAmount < 0m)
            throw new BusinessException("Thông số hạn mức ngân sách hoặc số tiền đề xuất không hợp lệ.");

        var projected = actualSpent + requestedAmount;
        var utilPct = Math.Round((projected / budgetLimit) * 100m, 2, MidpointRounding.AwayFromZero);
        var remaining = budgetLimit - projected;

        if (projected > budgetLimit && string.Equals(enforcementMode, "HARD_BLOCK", StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessException(
                $"ERR_BUDGET_EXCEEDED (SQL 50015): Chi phí dự kiến ({projected:N0}) vượt ngân sách ({budgetLimit:N0}) ở chế độ HARD_BLOCK.");
        }

        var status = projected > budgetLimit
            ? "OVERRUN_WARN"
            : (utilPct >= warnThresholdPercent ? "WARN" : "OK");

        return new BudgetAvailabilityDecision(true, status, utilPct, remaining);
    }

    public static IReadOnlyList<CostCenterPnlSlice> SlicePnlByCostCenter(IReadOnlyList<CostCenterLedgerEntry> entries)
    {
        return (entries ?? Array.Empty<CostCenterLedgerEntry>())
            .GroupBy(e => string.IsNullOrWhiteSpace(e.CostCenterCode) ? "UNASSIGNED" : e.CostCenterCode.Trim())
            .Select(g =>
            {
                var rev = g.Where(x => RevenueAccounts.Contains(x.AccountCode)).Sum(x => x.CreditAmount - x.DebitAmount);
                var exp = g.Where(x => ExpenseAccounts.Contains(x.AccountCode)).Sum(x => x.DebitAmount - x.CreditAmount);
                return new CostCenterPnlSlice(g.Key, rev, exp, rev - exp);
            })
            .OrderByDescending(x => x.NetProfit)
            .ToList();
    }
}

public sealed class CheckBudgetRequest
{
    [Required] public Guid CostCenterId { get; set; }
    [Required] public string AccountCode { get; set; } = "642";
    [Range(2020, 2100)] public int PeriodYear { get; set; }
    [Range(1, 12)] public int PeriodMonth { get; set; }
    [Range(0.01, 100_000_000_000)] public decimal RequestedAmount { get; set; }
}

public sealed class BudgetControllingAppService
{
    private readonly AccountingDbContext _db;
    public BudgetControllingAppService(AccountingDbContext db) => _db = db;

    public async Task<dynamic?> CheckBudgetAvailabilityAsync(Guid orgId, CheckBudgetRequest req)
    {
        using var conn = _db.CreateConnection();
        try
        {
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "acc.usp_Budget_CheckAvailability",
                new
                {
                    OrganizationId = orgId,
                    req.CostCenterId,
                    req.AccountCode,
                    req.PeriodYear,
                    req.PeriodMonth,
                    req.RequestedAmount
                },
                commandType: CommandType.StoredProcedure);
        }
        catch (SqlException ex)
        {
            if (ex.Number == 50015) throw new BusinessException($"ERR_BUDGET_EXCEEDED (50015): {ex.Message}");
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }

    public async Task<List<dynamic>> GetBudgetVsActualAsync(Guid orgId, int fiscalYear)
    {
        using var conn = _db.CreateConnection();
        var rows = await conn.QueryAsync<dynamic>(
            "acc.usp_Report_BudgetVsActual",
            new { OrganizationId = orgId, FiscalYear = fiscalYear },
            commandType: CommandType.StoredProcedure);
        return rows.ToList();
    }

    public async Task<List<dynamic>> GetPnlByCostCenterAsync(Guid orgId, int days)
    {
        using var conn = _db.CreateConnection();
        var rows = await conn.QueryAsync<dynamic>(
            "acc.usp_Report_PnlByCostCenter",
            new { OrganizationId = orgId, Days = Math.Clamp(days, 1, 3650) },
            commandType: CommandType.StoredProcedure);
        return rows.ToList();
    }
}
