using System.ComponentModel.DataAnnotations;
using System.Data;
using AccountingService.Data;
using AccountingService.Repositories;
using AccountingService.Services;
using Dapper;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace AccountingService.Controllers;

public sealed class VoidJournalRequest
{
    public DateTime? VoidDate { get; set; }
    [Required, StringLength(300, MinimumLength = 3)] public string Reason { get; set; } = string.Empty;
}

public sealed class AutoClose911Request
{
    [Range(2020, 2100)] public int PeriodYear { get; set; }
    [Range(1, 12)] public int PeriodMonth { get; set; }
}

public sealed class AccountingV19Repository
{
    private readonly AccountingDbContext _db;
    public AccountingV19Repository(AccountingDbContext db) => _db = db;

    public async Task<dynamic?> VoidJournalReverseAsync(Guid orgId, Guid journalEntryId, VoidJournalRequest req, string actor)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "acc.usp_Journal_VoidReverse",
            new { OrganizationId = orgId, JournalEntryId = journalEntryId, VoidDate = req.VoidDate?.Date, req.Reason, Actor = actor },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<dynamic?> AutoClosePeriod911Async(Guid orgId, AutoClose911Request req, string actor)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "acc.usp_Period_AutoCloseTo911",
            new { OrganizationId = orgId, req.PeriodYear, req.PeriodMonth, Actor = actor },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<List<dynamic>> GetCashFlowDirectAsync(Guid? orgId, int days)
    {
        using var conn = _db.CreateConnection();
        var rows = await conn.QueryAsync<dynamic>(
            "acc.usp_Report_CashFlowDirect",
            new { OrganizationId = orgId, Days = Math.Clamp(days, 1, 3650) },
            commandType: CommandType.StoredProcedure);
        return rows.ToList();
    }
}

public sealed class AccountingV19AppService
{
    private readonly AccountingV19Repository _repo;
    public AccountingV19AppService(AccountingV19Repository repo) => _repo = repo;

    private static Exception MapSql(SqlException ex)
    {
        if (ex.Number == 50012 || ex.Number == 50009) return new ConflictException(ex.Message, ex);
        return SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) ?? (Exception)ex;
    }

    public async Task<dynamic?> VoidJournalReverseAsync(Guid orgId, Guid journalEntryId, VoidJournalRequest req, string actor)
    {
        if (string.IsNullOrWhiteSpace(req.Reason))
            throw new BusinessException("Lý do đảo bút toán là bắt buộc.");
        try { return await _repo.VoidJournalReverseAsync(orgId, journalEntryId, req, actor); }
        catch (SqlException ex) { throw MapSql(ex); }
    }

    public async Task<dynamic?> AutoClosePeriod911Async(Guid orgId, AutoClose911Request req, string actor)
    {
        try { return await _repo.AutoClosePeriod911Async(orgId, req, actor); }
        catch (SqlException ex) { throw MapSql(ex); }
    }

    public Task<List<dynamic>> GetCashFlowDirectAsync(Guid? orgId, int days) =>
        _repo.GetCashFlowDirectAsync(orgId, days);
}

public sealed class LogPpvRequest
{
    [Required] public string SourceRefNo { get; set; } = string.Empty;
    [Required] public Guid ProductVariantId { get; set; }
    public Guid? SupplierId { get; set; }
    [Range(0.0001, 10_000_000)] public decimal ReceivedQty { get; set; }
    [Range(0, 100_000_000_000)] public decimal StandardUnitCost { get; set; }
    [Range(0, 100_000_000_000)] public decimal ActualUnitCost { get; set; }
    public DateTime? EntryDate { get; set; }
}

public sealed class PayrollApprovedEventRequest
{
    public Guid MessageId { get; set; }
    public Guid OrganizationId { get; set; }
    public int PeriodYear { get; set; }
    public int PeriodMonth { get; set; }
    public decimal TotalGrossSalary { get; set; }
    public decimal TotalEmpInsurance { get; set; }
    public decimal TotalErInsurance { get; set; }
    public decimal TotalPitTax { get; set; }
    public decimal TotalNetSalary { get; set; }
    public string ExpenseAccount { get; set; } = "642";
}

public sealed class ManufacturingWipEventRequest
{
    public Guid MessageId { get; set; }
    public Guid OrganizationId { get; set; }
    [Required] public string WorkOrderNo { get; set; } = string.Empty;
    [Required] public string EventKind { get; set; } = "FG_COMPLETED";
    [Range(0.01, 100_000_000_000)] public decimal Amount { get; set; }
    public DateTime? EntryDate { get; set; }
}

[ApiController]
[Route("api/accounting")]
[Authorize]
[RequireFeature("MODULE_ACCOUNTING")]
public sealed class AccountingV19Controller : ControllerBase
{
    private readonly AccountingV19AppService _service;
    private readonly FxRevaluationAppService _fxService;
    private readonly BudgetControllingAppService _budgetService;
    private readonly BankReconciliationAppService _bankService;
    private readonly ConsolidationAppService _consolidationService;
    private readonly StandardCostPpvRepository _ppvRepo;
    private readonly AccountingV20EventsRepository _eventsRepo;
    private readonly TenantContext _tenant;

    public AccountingV19Controller(
        AccountingV19AppService service,
        FxRevaluationAppService fxService,
        BudgetControllingAppService budgetService,
        BankReconciliationAppService bankService,
        ConsolidationAppService consolidationService,
        StandardCostPpvRepository ppvRepo,
        AccountingV20EventsRepository eventsRepo,
        TenantContext tenant)
    {
        _service = service;
        _fxService = fxService;
        _budgetService = budgetService;
        _bankService = bankService;
        _consolidationService = consolidationService;
        _ppvRepo = ppvRepo;
        _eventsRepo = eventsRepo;
        _tenant = tenant;
    }

    private Guid RequireOrgId() =>
        _tenant.OrganizationId ?? throw new UnauthorizedAccessException("Thiếu ngữ cảnh OrganizationId.");

    private string CurrentActor() => User?.Identity?.Name ?? "ketoan";

    [HttpPost("journals/{journalEntryId:guid}/void")]
    [Authorize(Policy = "accounting.ledger.post")]
    public async Task<IActionResult> VoidJournal(Guid journalEntryId, [FromBody] VoidJournalRequest req)
    {
        var data = await _service.VoidJournalReverseAsync(RequireOrgId(), journalEntryId, req, CurrentActor());
        return Ok(new { data });
    }

    [HttpPost("periods/auto-close-911")]
    [Authorize(Policy = "accounting.ledger.post")]
    public async Task<IActionResult> AutoClosePeriod911([FromBody] AutoClose911Request req)
    {
        var data = await _service.AutoClosePeriod911Async(RequireOrgId(), req, CurrentActor());
        return Ok(new { data });
    }

    [HttpGet("reports/cash-flow-direct")]
    [Authorize(Policy = "accounting.ledger.view")]
    public async Task<IActionResult> GetCashFlowDirect([FromQuery] int days = 90)
    {
        var data = await _service.GetCashFlowDirectAsync(RequireOrgId(), days);
        return Ok(new { data });
    }

    [HttpGet("fx/rates")]
    [Authorize(Policy = "accounting.ledger.view")]
    public async Task<IActionResult> GetExchangeRates([FromQuery] string? currencyCode = null, [FromQuery] DateTime? asOfDate = null)
    {
        var data = await _fxService.GetExchangeRatesAsync(RequireOrgId(), currencyCode, asOfDate);
        return Ok(new { data });
    }

    [HttpPost("fx/rates")]
    [Authorize(Policy = "accounting.ledger.post")]
    public async Task<IActionResult> UpsertExchangeRate([FromBody] UpsertExchangeRateRequest req)
    {
        var data = await _fxService.UpsertExchangeRateAsync(RequireOrgId(), req, CurrentActor());
        return Ok(new { data });
    }

    [HttpPost("fx/revaluate")]
    [Authorize(Policy = "accounting.ledger.post")]
    public async Task<IActionResult> RunFxRevaluation([FromBody] RunFxRevaluationRequest req)
    {
        var data = await _fxService.RunPeriodRevaluationAsync(RequireOrgId(), req, CurrentActor());
        return Ok(new { data });
    }

    [HttpPost("controlling/budget-check")]
    [Authorize(Policy = "accounting.ledger.view")]
    public async Task<IActionResult> CheckBudget([FromBody] CheckBudgetRequest req)
    {
        var data = await _budgetService.CheckBudgetAvailabilityAsync(RequireOrgId(), req);
        return Ok(new { data });
    }

    [HttpGet("controlling/budget-vs-actual")]
    [Authorize(Policy = "accounting.ledger.view")]
    public async Task<IActionResult> GetBudgetVsActual([FromQuery] int fiscalYear = 2026)
    {
        var data = await _budgetService.GetBudgetVsActualAsync(RequireOrgId(), fiscalYear);
        return Ok(new { data });
    }

    [HttpGet("controlling/pnl-by-cost-center")]
    [Authorize(Policy = "accounting.ledger.view")]
    public async Task<IActionResult> GetPnlByCostCenter([FromQuery] int days = 90)
    {
        var data = await _budgetService.GetPnlByCostCenterAsync(RequireOrgId(), days);
        return Ok(new { data });
    }

    [HttpGet("bank-reconciliation/statements")]
    [Authorize(Policy = "accounting.ledger.view")]
    public async Task<IActionResult> GetBankStatements()
    {
        var data = await _bankService.GetStatementsAsync(RequireOrgId());
        return Ok(new { data });
    }

    [HttpPost("bank-reconciliation/import-match")]
    [Authorize(Policy = "accounting.ledger.post")]
    public async Task<IActionResult> ImportBankStatement([FromBody] ImportBankStatementRequest req)
    {
        var data = await _bankService.ImportAndAutoMatchAsync(RequireOrgId(), req, CurrentActor());
        return Ok(new { data });
    }

    [HttpGet("consolidation/trial-balance")]
    [Authorize(Policy = "accounting.ledger.view")]
    public async Task<IActionResult> GetConsolidatedTrialBalance([FromQuery] Guid? groupId = null, [FromQuery] int days = 90)
    {
        var data = await _consolidationService.GetConsolidatedTrialBalanceAsync(RequireOrgId(), groupId, days);
        return Ok(new { data });
    }

    [HttpGet("consolidation/balance-sheet")]
    [Authorize(Policy = "accounting.ledger.view")]
    public async Task<IActionResult> GetConsolidatedBalanceSheet([FromQuery] Guid? groupId = null, [FromQuery] DateTime? asOfDate = null)
    {
        var data = await _consolidationService.GetConsolidatedBalanceSheetAsync(RequireOrgId(), groupId, asOfDate);
        return Ok(new { data });
    }

    [HttpGet("standard-costing/ppv")]
    [Authorize(Policy = "accounting.ledger.view")]
    public async Task<IActionResult> GetCostVariances()
    {
        var data = await _ppvRepo.GetAllAsync(RequireOrgId());
        return Ok(new { data });
    }

    [HttpPost("standard-costing/ppv")]
    [Authorize(Policy = "accounting.ledger.post")]
    public async Task<IActionResult> LogCostVariancePpv([FromBody] LogPpvRequest req)
    {
        try
        {
            var data = await _ppvRepo.LogPpvAsync(
                RequireOrgId(), req.SourceRefNo, req.ProductVariantId, req.SupplierId,
                req.ReceivedQty, req.StandardUnitCost, req.ActualUnitCost, req.EntryDate, CurrentActor());
            return Ok(new { data });
        }
        catch (SqlException ex)
        {
            if (ex.Number == 50012) throw new ConflictException(ex.Message, ex);
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }

    [HttpPost("events/payroll-approved")]
    [Authorize(Policy = "internal.system")]
    public async Task<IActionResult> HandlePayrollApproved([FromBody] PayrollApprovedEventRequest req)
    {
        var msgId = req.MessageId == Guid.Empty ? Guid.NewGuid() : req.MessageId;
        var data = await _eventsRepo.PostPayrollAsync(
            msgId, req.OrganizationId, req.PeriodYear, req.PeriodMonth,
            req.TotalGrossSalary, req.TotalEmpInsurance, req.TotalErInsurance,
            req.TotalPitTax, req.TotalNetSalary, req.ExpenseAccount);
        return Ok(new { data });
    }

    [HttpPost("events/manufacturing-wip")]
    [Authorize(Policy = "internal.system")]
    public async Task<IActionResult> HandleManufacturingWip([FromBody] ManufacturingWipEventRequest req)
    {
        var msgId = req.MessageId == Guid.Empty ? Guid.NewGuid() : req.MessageId;
        var data = await _eventsRepo.PostManufacturingWipAsync(
            msgId, req.OrganizationId, req.WorkOrderNo, req.EventKind, req.Amount, req.EntryDate);
        return Ok(new { data });
    }
}
