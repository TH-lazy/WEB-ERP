using System.Data;
using CrmService.Data;
using Dapper;
using ERP.BuildingBlocks.Exceptions;

namespace CrmService.Services;

public sealed record CreditExposureDecision(
    bool IsAllowed,
    string? ErrorCode,
    decimal ExceededAmount,
    string Message);

public sealed record AgingDebtLine(Guid PartyId, string PartyName, DateTime DueDateUtc, decimal RemainingAmount);

public sealed record AgingBucketSummary(
    decimal Bucket0To30,
    decimal Bucket31To60,
    decimal Bucket61To90,
    decimal BucketOver90)
{
    public decimal TotalOutstanding => Bucket0To30 + Bucket31To60 + Bucket61To90 + BucketOver90;
}

public sealed record DunningActionDecision(string ActionType, bool ShouldFreezeCredit);

public static class CreditAndDunningEngine
{
    public static CreditExposureDecision EvaluateCreditExposure(
        decimal creditLimit,
        decimal currentOpenDebt,
        decimal newOrderTotal,
        bool isCreditFrozen,
        bool hasManagerOverride)
    {
        if (hasManagerOverride)
            return new CreditExposureDecision(true, null, 0m, "Được phê duyệt vượt hạn mức bởi quản lý.");

        if (isCreditFrozen)
            return new CreditExposureDecision(false, "ERR_CREDIT_FROZEN", Math.Max(0m, newOrderTotal),
                "Tài khoản tín dụng khách hàng đang bị tạm khóa do công nợ quá hạn (Dunning Freeze).");

        if (creditLimit > 0m)
        {
            var projected = currentOpenDebt + newOrderTotal;
            if (projected > creditLimit)
            {
                var exceeded = projected - creditLimit;
                return new CreditExposureDecision(false, "ERR_CREDIT_LIMIT_EXCEEDED", exceeded,
                    $"Tổng công nợ dự kiến ({projected:N0}) vượt hạn mức tín dụng ({creditLimit:N0}) thêm {exceeded:N0}.");
            }
        }

        return new CreditExposureDecision(true, null, 0m, "Hạn mức tín dụng hợp lệ.");
    }

    public static AgingBucketSummary ComputeAgingBuckets(IReadOnlyList<AgingDebtLine> lines, DateTime asOfUtc)
    {
        decimal b0 = 0m, b31 = 0m, b61 = 0m, b90 = 0m;
        foreach (var line in lines ?? Array.Empty<AgingDebtLine>())
        {
            if (line.RemainingAmount <= 0m) continue;
            var days = (asOfUtc.Date - line.DueDateUtc.Date).Days;
            if (days <= 30) b0 += line.RemainingAmount;
            else if (days <= 60) b31 += line.RemainingAmount;
            else if (days <= 90) b61 += line.RemainingAmount;
            else b90 += line.RemainingAmount;
        }
        return new AgingBucketSummary(b0, b31, b61, b90);
    }

    public static DunningActionDecision EvaluateDunningLevel(int overdueDays, int freezeAfterDays = 60, int reminderL2Days = 30, int reminderL1Days = 7)
    {
        if (overdueDays >= freezeAfterDays)
            return new DunningActionDecision("FREEZE_CREDIT", true);
        if (overdueDays >= reminderL2Days)
            return new DunningActionDecision("REMINDER_L2", false);
        if (overdueDays >= reminderL1Days)
            return new DunningActionDecision("REMINDER_L1", false);
        return new DunningActionDecision("NONE", false);
    }
}

public sealed class CreditAndDunningAppService
{
    private readonly CrmDbContext _db;
    public CreditAndDunningAppService(CrmDbContext db) => _db = db;

    public async Task<dynamic?> CheckCreditExposureAsync(Guid orgId, Guid customerId, decimal newOrderTotal)
    {
        if (newOrderTotal < 0m)
            throw new BusinessException("Giá trị đơn hàng kiểm tra hạn mức không hợp lệ.");
        using var conn = _db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "crm.usp_Customer_CheckCreditExposure",
            new { OrganizationId = orgId, CustomerId = customerId, NewOrderTotal = newOrderTotal },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<List<dynamic>> GetArAgingReportAsync(Guid orgId, DateTime? asOfDate)
    {
        using var conn = _db.CreateConnection();
        var rows = await conn.QueryAsync<dynamic>(
            "crm.usp_Report_ArAging",
            new { OrganizationId = orgId, AsOfDate = asOfDate?.Date },
            commandType: CommandType.StoredProcedure);
        return rows.ToList();
    }

    public async Task<dynamic?> RunDunningBatchAsync(Guid? orgId)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "crm.usp_Dunning_RunBatch",
            new { OrganizationId = orgId },
            commandType: CommandType.StoredProcedure);
    }
}
