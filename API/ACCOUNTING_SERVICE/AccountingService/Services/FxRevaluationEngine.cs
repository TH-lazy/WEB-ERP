using System.ComponentModel.DataAnnotations;
using System.Data;
using AccountingService.Data;
using AccountingService.Models;
using Dapper;
using ERP.BuildingBlocks.Exceptions;
using Microsoft.Data.SqlClient;

namespace AccountingService.Services;

public sealed record RealizedFxResult(
    decimal GainOrLossVnd,
    bool IsGain,
    string TargetAccountCode,
    List<JournalLineInput> JournalLines);

public sealed record MonetaryFxBalanceInput(
    string AccountCode,
    string CurrencyCode,
    decimal OriginalBalance,
    decimal BookedRate,
    decimal ClosingRate,
    bool IsAsset);

public sealed record UnrealizedFxRevaluationResult(
    decimal NetUnrealizedVnd,
    List<JournalLineInput> JournalLines);

public static class FxRevaluationEngine
{
    public static RealizedFxResult ComputeRealizedFx(
        decimal originalAmount,
        decimal bookedRate,
        decimal settlementRate,
        bool isAssetReceivable,
        string counterAccountCode = "112")
    {
        if (originalAmount <= 0m || bookedRate <= 0m || settlementRate <= 0m)
            throw new BusinessException("Số tiền nguyên tệ và tỷ giá phải lớn hơn 0.");

        var bookedVnd = Math.Round(originalAmount * bookedRate, 2, MidpointRounding.AwayFromZero);
        var settledVnd = Math.Round(originalAmount * settlementRate, 2, MidpointRounding.AwayFromZero);
        var gainOrLoss = isAssetReceivable ? (settledVnd - bookedVnd) : (bookedVnd - settledVnd);

        var lines = new List<JournalLineInput>();
        if (gainOrLoss > 0m)
        {
            lines.Add(new JournalLineInput { AccountCode = counterAccountCode, DebitAmount = gainOrLoss, CreditAmount = 0m, LineNote = "Lãi chênh lệch tỷ giá thực hiện" });
            lines.Add(new JournalLineInput { AccountCode = "515", DebitAmount = 0m, CreditAmount = gainOrLoss, LineNote = "Doanh thu tài chính - Lãi tỷ giá (515)" });
            AccountingAppService.ValidateDoubleEntryBalance(lines);
            return new RealizedFxResult(gainOrLoss, true, "515", lines);
        }

        if (gainOrLoss < 0m)
        {
            var loss = Math.Abs(gainOrLoss);
            lines.Add(new JournalLineInput { AccountCode = "635", DebitAmount = loss, CreditAmount = 0m, LineNote = "Chi phí tài chính - Lỗ tỷ giá (635)" });
            lines.Add(new JournalLineInput { AccountCode = counterAccountCode, DebitAmount = 0m, CreditAmount = loss, LineNote = "Lỗ chênh lệch tỷ giá thực hiện" });
            AccountingAppService.ValidateDoubleEntryBalance(lines);
            return new RealizedFxResult(gainOrLoss, false, "635", lines);
        }

        return new RealizedFxResult(0m, true, "515", lines);
    }

    public static UnrealizedFxRevaluationResult ComputePeriodEndRevaluation(IReadOnlyList<MonetaryFxBalanceInput> items)
    {
        if (items == null) throw new BusinessException("Danh sách số dư ngoại tệ không được null.");

        var lines = new List<JournalLineInput>();
        decimal net = 0m;

        foreach (var item in items)
        {
            if (item.OriginalBalance <= 0m || item.BookedRate <= 0m || item.ClosingRate <= 0m) continue;
            var booked = Math.Round(item.OriginalBalance * item.BookedRate, 2, MidpointRounding.AwayFromZero);
            var closing = Math.Round(item.OriginalBalance * item.ClosingRate, 2, MidpointRounding.AwayFromZero);
            var diff = item.IsAsset ? (closing - booked) : (booked - closing);
            if (diff == 0m) continue;

            net += diff;
            var abs = Math.Abs(diff);
            if (diff > 0m)
            {
                lines.Add(new JournalLineInput { AccountCode = item.AccountCode, DebitAmount = abs, CreditAmount = 0m, LineNote = $"Đánh giá tăng {item.CurrencyCode} TK {item.AccountCode}" });
                lines.Add(new JournalLineInput { AccountCode = "413", DebitAmount = 0m, CreditAmount = abs, LineNote = $"Chênh lệch tỷ giá chưa thực hiện ({item.CurrencyCode})" });
            }
            else
            {
                lines.Add(new JournalLineInput { AccountCode = "413", DebitAmount = abs, CreditAmount = 0m, LineNote = $"Chênh lệch tỷ giá chưa thực hiện ({item.CurrencyCode})" });
                lines.Add(new JournalLineInput { AccountCode = item.AccountCode, DebitAmount = 0m, CreditAmount = abs, LineNote = $"Đánh giá giảm {item.CurrencyCode} TK {item.AccountCode}" });
            }
        }

        if (lines.Count >= 2)
            AccountingAppService.ValidateDoubleEntryBalance(lines);

        return new UnrealizedFxRevaluationResult(net, lines);
    }
}

public sealed class UpsertExchangeRateRequest
{
    [Required, StringLength(3, MinimumLength = 3)] public string CurrencyCode { get; set; } = "USD";
    public string BaseCurrency { get; set; } = "VND";
    public DateTime? RateDate { get; set; }
    [Range(0.000001, 100_000_000)] public decimal BuyRate { get; set; }
    [Range(0.000001, 100_000_000)] public decimal SellRate { get; set; }
    [Range(0.000001, 100_000_000)] public decimal MidRate { get; set; }
    public string? SourceName { get; set; }
}

public sealed class RunFxRevaluationRequest
{
    [Range(2020, 2100)] public int PeriodYear { get; set; }
    [Range(1, 12)] public int PeriodMonth { get; set; }
    [Required, StringLength(3, MinimumLength = 3)] public string CurrencyCode { get; set; } = "USD";
    [Range(0.000001, 100_000_000)] public decimal ClosingRate { get; set; }
}

public sealed class FxRevaluationAppService
{
    private readonly AccountingDbContext _db;
    public FxRevaluationAppService(AccountingDbContext db) => _db = db;

    public async Task<dynamic?> UpsertExchangeRateAsync(Guid orgId, UpsertExchangeRateRequest req, string actor)
    {
        using var conn = _db.CreateConnection();
        try
        {
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "acc.usp_ExchangeRate_Upsert",
                new
                {
                    OrganizationId = orgId,
                    CurrencyCode = req.CurrencyCode.Trim().ToUpperInvariant(),
                    BaseCurrency = req.BaseCurrency.Trim().ToUpperInvariant(),
                    RateDate = (req.RateDate ?? DateTime.UtcNow).Date,
                    req.BuyRate,
                    req.SellRate,
                    req.MidRate,
                    SourceName = req.SourceName ?? "MANUAL",
                    Actor = actor
                },
                commandType: CommandType.StoredProcedure);
        }
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }

    public async Task<List<dynamic>> GetExchangeRatesAsync(Guid orgId, string? currencyCode, DateTime? asOfDate)
    {
        using var conn = _db.CreateConnection();
        var rows = await conn.QueryAsync<dynamic>(
            "acc.usp_ExchangeRate_GetAsOf",
            new { OrganizationId = orgId, CurrencyCode = currencyCode, AsOfDate = asOfDate?.Date },
            commandType: CommandType.StoredProcedure);
        return rows.ToList();
    }

    public async Task<dynamic?> RunPeriodRevaluationAsync(Guid orgId, RunFxRevaluationRequest req, string actor)
    {
        using var conn = _db.CreateConnection();
        try
        {
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "acc.usp_Fx_RunPeriodRevaluation",
                new
                {
                    OrganizationId = orgId,
                    req.PeriodYear,
                    req.PeriodMonth,
                    CurrencyCode = req.CurrencyCode.Trim().ToUpperInvariant(),
                    req.ClosingRate,
                    Actor = actor
                },
                commandType: CommandType.StoredProcedure);
        }
        catch (SqlException ex)
        {
            if (ex.Number == 50012) throw new ConflictException(ex.Message, ex);
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }
}
