using System.Data;
using AccountingService.Data;
using AccountingService.Services;
using Dapper;

namespace AccountingService.Repositories;

public sealed class FxRevaluationRepository
{
    private readonly AccountingDbContext _db;
    public FxRevaluationRepository(AccountingDbContext db) => _db = db;

    public async Task<dynamic?> UpsertExchangeRateAsync(Guid orgId, UpsertExchangeRateRequest req, string actor)
    {
        using var conn = _db.CreateConnection();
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
}

public sealed class FixedAssetsRepository
{
    private readonly AccountingDbContext _db;
    public FixedAssetsRepository(AccountingDbContext db) => _db = db;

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

    public async Task<dynamic?> RunMonthlyDepreciationAsync(Guid orgId, RunDepreciationBatchRequest req, string actor)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "acc.usp_FixedAsset_RunMonthlyDepreciation",
            new { OrganizationId = orgId, req.PeriodYear, req.PeriodMonth, Actor = actor },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<dynamic?> DisposeAsync(Guid orgId, Guid assetId, DisposeFixedAssetRequest req, string actor)
    {
        using var conn = _db.CreateConnection();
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
}

public sealed class BudgetControllingRepository
{
    private readonly AccountingDbContext _db;
    public BudgetControllingRepository(AccountingDbContext db) => _db = db;

    public async Task<dynamic?> CheckBudgetAvailabilityAsync(Guid orgId, CheckBudgetRequest req)
    {
        using var conn = _db.CreateConnection();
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

public sealed class BankReconciliationRepository
{
    private readonly AccountingDbContext _db;
    public BankReconciliationRepository(AccountingDbContext db) => _db = db;

    public async Task<List<dynamic>> GetStatementsAsync(Guid orgId)
    {
        using var conn = _db.CreateConnection();
        var rows = await conn.QueryAsync<dynamic>(
            "acc.usp_BankStatement_GetStatements",
            new { OrganizationId = orgId },
            commandType: CommandType.StoredProcedure);
        return rows.ToList();
    }

    public async Task<List<LedgerBankLineInput>> GetUnreconciledBookEntriesAsync(Guid orgId, int days = 90)
    {
        using var conn = _db.CreateConnection();
        var rows = await conn.QueryAsync<dynamic>(
            "acc.usp_BankStatement_GetUnreconciledBookEntries",
            new { OrganizationId = orgId, Days = Math.Clamp(days, 1, 365) },
            commandType: CommandType.StoredProcedure);

        return rows.Select(r => new LedgerBankLineInput(
            JournalEntryId: (Guid)r.JournalEntryId,
            EntryDate: Convert.ToDateTime(r.EntryDate),
            Amount: Convert.ToDecimal(r.NetAmount),
            ReferenceCode: (string?)r.ReferenceNo ?? string.Empty
        )).ToList();
    }

    public async Task<dynamic?> ImportAndAutoMatchAsync(Guid orgId, ImportBankStatementRequest req, string linesJson, string actor)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "acc.usp_BankStatement_ImportAndAutoMatch",
            new
            {
                OrganizationId = orgId,
                req.BankAccountNo,
                req.BankName,
                StatementDate = (req.StatementDate ?? DateTime.UtcNow).Date,
                req.FileName,
                LinesJson = linesJson,
                Actor = actor
            },
            commandType: CommandType.StoredProcedure);
    }
}

public sealed class ConsolidationRepository
{
    private readonly AccountingDbContext _db;
    public ConsolidationRepository(AccountingDbContext db) => _db = db;

    /// <summary>
    /// DEF-V20-006: Sử dụng CreateSystemBypassConnection sau khi đã xác thực @OrganizationId thuộc holding parent
    /// trong SP (kiểm tra sở hữu acc.EntityGroups & chỉ đọc đúng MemberOrgs của group).
    /// </summary>
    public async Task<List<dynamic>> GetConsolidatedTrialBalanceAsync(Guid orgId, Guid? groupId, int days)
    {
        using var conn = _db.CreateSystemBypassConnection();
        var rows = await conn.QueryAsync<dynamic>(
            "acc.usp_Report_ConsolidatedTrialBalance",
            new { OrganizationId = orgId, GroupId = groupId, Days = Math.Clamp(days, 1, 3650) },
            commandType: CommandType.StoredProcedure);
        return rows.ToList();
    }

    public async Task<List<dynamic>> GetConsolidatedBalanceSheetAsync(Guid orgId, Guid? groupId, DateTime? asOfDate)
    {
        using var conn = _db.CreateSystemBypassConnection();
        var rows = await conn.QueryAsync<dynamic>(
            "acc.usp_Report_ConsolidatedBalanceSheet",
            new { OrganizationId = orgId, GroupId = groupId, AsOfDate = asOfDate?.Date },
            commandType: CommandType.StoredProcedure);
        return rows.ToList();
    }
}

public sealed class StandardCostPpvRepository
{
    private readonly AccountingDbContext _db;
    public StandardCostPpvRepository(AccountingDbContext db) => _db = db;

    public async Task<List<dynamic>> GetAllAsync(Guid orgId)
    {
        using var conn = _db.CreateConnection();
        var rows = await conn.QueryAsync<dynamic>(
            "acc.usp_CostVariance_GetAll",
            new { OrganizationId = orgId },
            commandType: CommandType.StoredProcedure);
        return rows.ToList();
    }

    public async Task<dynamic?> LogPpvAsync(
        Guid orgId,
        string sourceRefNo,
        Guid productVariantId,
        Guid? supplierId,
        decimal receivedQty,
        decimal standardUnitCost,
        decimal actualUnitCost,
        DateTime? entryDate,
        string actor)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "acc.usp_CostVariance_LogPpv",
            new
            {
                OrganizationId = orgId,
                SourceRefNo = sourceRefNo,
                ProductVariantId = productVariantId,
                SupplierId = supplierId,
                ReceivedQty = receivedQty,
                StandardUnitCost = standardUnitCost,
                ActualUnitCost = actualUnitCost,
                EntryDate = entryDate?.Date,
                Actor = actor
            },
            commandType: CommandType.StoredProcedure);
    }
}

public sealed class AccountingV20EventsRepository
{
    private readonly AccountingDbContext _db;
    public AccountingV20EventsRepository(AccountingDbContext db) => _db = db;

    public async Task<dynamic?> PostPayrollAsync(
        Guid messageId,
        Guid orgId,
        int periodYear,
        int periodMonth,
        decimal totalGrossSalary,
        decimal totalEmpInsurance,
        decimal totalErInsurance,
        decimal totalPitTax,
        decimal totalNetSalary,
        string expenseAccount = "642")
    {
        using var conn = _db.CreateSystemBypassConnection();
        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "acc.usp_Event_PostPayroll",
            new
            {
                MessageId = messageId,
                OrganizationId = orgId,
                PeriodYear = periodYear,
                PeriodMonth = periodMonth,
                TotalGrossSalary = totalGrossSalary,
                TotalEmpInsurance = totalEmpInsurance,
                TotalErInsurance = totalErInsurance,
                TotalPitTax = totalPitTax,
                TotalNetSalary = totalNetSalary,
                ExpenseAccount = string.IsNullOrWhiteSpace(expenseAccount) ? "642" : expenseAccount.Trim()
            },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<dynamic?> PostManufacturingWipAsync(
        Guid messageId,
        Guid orgId,
        string workOrderNo,
        string eventKind,
        decimal amount,
        DateTime? entryDate = null)
    {
        using var conn = _db.CreateSystemBypassConnection();
        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "acc.usp_Event_PostManufacturingWip",
            new
            {
                MessageId = messageId,
                OrganizationId = orgId,
                WorkOrderNo = workOrderNo,
                EventKind = eventKind,
                Amount = amount,
                EntryDate = entryDate?.Date
            },
            commandType: CommandType.StoredProcedure);
    }
}
