using System.ComponentModel.DataAnnotations;
using System.Data;
using AccountingService.Data;
using AccountingService.Models;
using Dapper;
using ERP.BuildingBlocks.Exceptions;
using Microsoft.Data.SqlClient;

namespace AccountingService.Services;

public sealed record MonthlyDepreciationResult(decimal DepreciationAmount, decimal NewAccumulatedDepreciation, decimal NewNetBookValue);

public sealed record AssetDisposalJournalResult(decimal GainOrLoss, List<JournalLineInput> Lines);

public static class DepreciationEngine
{
    public static MonthlyDepreciationResult CalculateMonthly(
        string method,
        decimal acquisitionCost,
        decimal salvageValue,
        int usefulLifeMonths,
        decimal accumulatedDepreciation,
        decimal accelerationFactor = 2.0m)
    {
        if (acquisitionCost <= 0m || salvageValue < 0m || salvageValue > acquisitionCost || usefulLifeMonths <= 0)
            throw new BusinessException("Thông số nguyên giá, giá trị thu hồi hoặc thời gian khấu hao không hợp lệ.");

        var currentNbv = acquisitionCost - accumulatedDepreciation;
        if (currentNbv <= salvageValue)
            return new MonthlyDepreciationResult(0m, accumulatedDepreciation, salvageValue);

        var maxRemaining = currentNbv - salvageValue;
        decimal raw = string.Equals(method, "DECLINING_BALANCE", StringComparison.OrdinalIgnoreCase)
            ? Math.Round(currentNbv * (accelerationFactor / usefulLifeMonths), 2, MidpointRounding.AwayFromZero)
            : Math.Round((acquisitionCost - salvageValue) / usefulLifeMonths, 2, MidpointRounding.AwayFromZero);

        var actual = Math.Min(raw, maxRemaining);
        var newAccum = accumulatedDepreciation + actual;
        return new MonthlyDepreciationResult(actual, newAccum, acquisitionCost - newAccum);
    }

    public static AssetDisposalJournalResult BuildDisposalJournal(
        decimal acquisitionCost,
        decimal accumulatedDepreciation,
        decimal proceedsAmount)
    {
        if (acquisitionCost <= 0m || accumulatedDepreciation < 0m || proceedsAmount < 0m)
            throw new BusinessException("Thông số thanh lý tài sản cố định không hợp lệ.");

        var nbv = acquisitionCost - accumulatedDepreciation;
        var gainOrLoss = proceedsAmount - nbv;
        var lines = new List<JournalLineInput>();

        if (proceedsAmount > 0m)
            lines.Add(new JournalLineInput { AccountCode = "112", DebitAmount = proceedsAmount, CreditAmount = 0m, LineNote = "Thu tiền thanh lý TSCĐ" });
        if (accumulatedDepreciation > 0m)
            lines.Add(new JournalLineInput { AccountCode = "214", DebitAmount = accumulatedDepreciation, CreditAmount = 0m, LineNote = "Xóa hao mòn lũy kế TSCĐ" });
        if (gainOrLoss < 0m)
            lines.Add(new JournalLineInput { AccountCode = "811", DebitAmount = Math.Abs(gainOrLoss), CreditAmount = 0m, LineNote = "Lỗ thanh lý TSCĐ (811)" });

        lines.Add(new JournalLineInput { AccountCode = "211", DebitAmount = 0m, CreditAmount = acquisitionCost, LineNote = "Ghi giảm nguyên giá TSCĐ (211)" });

        if (gainOrLoss > 0m)
            lines.Add(new JournalLineInput { AccountCode = "711", DebitAmount = 0m, CreditAmount = gainOrLoss, LineNote = "Lãi thanh lý TSCĐ (711)" });

        AccountingAppService.ValidateDoubleEntryBalance(lines);
        return new AssetDisposalJournalResult(gainOrLoss, lines);
    }
}

public sealed class RegisterFixedAssetRequest
{
    [Required, StringLength(50, MinimumLength = 2)] public string AssetCode { get; set; } = string.Empty;
    [Required, StringLength(250, MinimumLength = 2)] public string AssetName { get; set; } = string.Empty;
    public string AssetCategory { get; set; } = "EQUIPMENT";
    public DateTime? AcquisitionDate { get; set; }
    [Range(1, 100_000_000_000)] public decimal AcquisitionCost { get; set; }
    [Range(0, 100_000_000_000)] public decimal SalvageValue { get; set; }
    [Range(1, 600)] public int UsefulLifeMonths { get; set; } = 36;
    public string DepreciationMethod { get; set; } = "STRAIGHT_LINE";
    public string ExpenseAccountCode { get; set; } = "642";
}

public sealed class RunDepreciationBatchRequest
{
    [Range(2020, 2100)] public int PeriodYear { get; set; }
    [Range(1, 12)] public int PeriodMonth { get; set; }
}

public sealed class DisposeFixedAssetRequest
{
    public DateTime? DisposalDate { get; set; }
    [Range(0, 100_000_000_000)] public decimal ProceedsAmount { get; set; }
    public string? Reason { get; set; }
}

public sealed class FixedAssetsAppService
{
    private readonly AccountingDbContext _db;
    public FixedAssetsAppService(AccountingDbContext db) => _db = db;

    public async Task<List<dynamic>> GetAllAsync(Guid orgId)
    {
        using var conn = _db.CreateConnection();
        var rows = await conn.QueryAsync<dynamic>(
            "acc.usp_FixedAsset_GetAll",
            new { OrganizationId = orgId },
            commandType: CommandType.StoredProcedure);
        return rows.ToList();
    }

    public async Task<dynamic?> RegisterAsync(Guid orgId, RegisterFixedAssetRequest req, string actor)
    {
        using var conn = _db.CreateConnection();
        try
        {
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "acc.usp_FixedAsset_Register",
                new
                {
                    OrganizationId = orgId,
                    req.AssetCode,
                    req.AssetName,
                    req.AssetCategory,
                    AcquisitionDate = (req.AcquisitionDate ?? DateTime.UtcNow).Date,
                    req.AcquisitionCost,
                    req.SalvageValue,
                    req.UsefulLifeMonths,
                    req.DepreciationMethod,
                    req.ExpenseAccountCode,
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

    public async Task<dynamic?> RunMonthlyDepreciationAsync(Guid orgId, RunDepreciationBatchRequest req, string actor)
    {
        using var conn = _db.CreateConnection();
        try
        {
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "acc.usp_FixedAsset_RunMonthlyDepreciation",
                new { OrganizationId = orgId, req.PeriodYear, req.PeriodMonth, Actor = actor },
                commandType: CommandType.StoredProcedure);
        }
        catch (SqlException ex)
        {
            if (ex.Number == 50012) throw new ConflictException(ex.Message, ex);
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }

    public async Task<dynamic?> DisposeAsync(Guid orgId, Guid assetId, DisposeFixedAssetRequest req, string actor)
    {
        using var conn = _db.CreateConnection();
        try
        {
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "acc.usp_FixedAsset_Dispose",
                new
                {
                    OrganizationId = orgId,
                    AssetId = assetId,
                    DisposalDate = (req.DisposalDate ?? DateTime.UtcNow).Date,
                    req.ProceedsAmount,
                    req.Reason,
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
