using System.ComponentModel.DataAnnotations;
using System.Data;
using AccountingService.Data;
using Dapper;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace AccountingService.Models
{
    public sealed class SetAccountingPeriodStatusRequest
    {
        [Range(2020, 2100)] public int PeriodYear { get; set; }
        [Range(1, 12)] public int PeriodMonth { get; set; }
        [Required] public string Status { get; set; } = "CLOSED"; // OPEN | CLOSED | LOCKED
        public string? Notes { get; set; }
    }

    public sealed class CreateCashVoucherRequest
    {
        [Required] public string VoucherType { get; set; } = "PAYMENT"; // RECEIPT | PAYMENT
        public DateTime? VoucherDate { get; set; }
        public string PaymentChannel { get; set; } = "CASH"; // CASH | BANK
        [Required] public string CounterAccountCode { get; set; } = "642";
        public string CategoryCode { get; set; } = "OPERATING_EXPENSE";
        [Range(1, 100_000_000_000)] public decimal Amount { get; set; }
        public string? CounterpartyName { get; set; }
        [Required, StringLength(500, MinimumLength = 2)] public string Description { get; set; } = string.Empty;
    }

    public sealed class AdvancePaymentEventRequest
    {
        public Guid MessageId { get; set; } = Guid.NewGuid();
        public Guid OrganizationId { get; set; }
        public string OrderNo { get; set; } = string.Empty;
        public decimal PaidAmount { get; set; }
        public string PaymentMethod { get; set; } = "BANK_TRANSFER";
    }
}

namespace AccountingService.Repositories
{
    public sealed class AccountingV17Repository
    {
        private readonly AccountingDbContext _db;
        public AccountingV17Repository(AccountingDbContext db) => _db = db;

        public async Task<List<dynamic>> GetPeriodsAsync(Guid organizationId)
        {
            using var conn = _db.CreateConnection();
            var rows = await conn.QueryAsync<dynamic>(
                "acc.usp_Period_GetAll",
                new { OrganizationId = organizationId },
                commandType: CommandType.StoredProcedure);
            return rows.ToList();
        }

        public async Task<dynamic?> SetPeriodStatusAsync(Guid organizationId, Models.SetAccountingPeriodStatusRequest req, string actor)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "acc.usp_Period_SetStatus",
                new { OrganizationId = organizationId, req.PeriodYear, req.PeriodMonth, req.Status, Actor = actor, req.Notes },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> CreateCashVoucherAsync(Guid organizationId, Models.CreateCashVoucherRequest req, string actor)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "acc.usp_CashVoucher_Create",
                new
                {
                    OrganizationId = organizationId,
                    req.VoucherType,
                    VoucherDate = req.VoucherDate?.Date,
                    req.PaymentChannel,
                    req.CounterAccountCode,
                    req.CategoryCode,
                    req.Amount,
                    req.CounterpartyName,
                    req.Description,
                    CreatedBy = actor
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<PagedResult<dynamic>> GetCashVouchersPagedAsync(Guid organizationId, string? voucherType, int page, int pageSize)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "acc.usp_CashVoucher_GetPaged",
                new { OrganizationId = organizationId, VoucherType = voucherType, Page = page, PageSize = pageSize },
                commandType: CommandType.StoredProcedure);
            var items = (await multi.ReadAsync<dynamic>()).ToList();
            var total = await multi.ReadFirstOrDefaultAsync<int>();
            return new PagedResult<dynamic> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
        }

        public async Task<List<dynamic>> GetBalanceSheetAsync(Guid? organizationId, DateTime? asOfDate)
        {
            using var conn = _db.CreateConnection();
            var rows = await conn.QueryAsync<dynamic>(
                "acc.usp_Report_BalanceSheet",
                new { OrganizationId = organizationId, AsOfDate = asOfDate?.Date },
                commandType: CommandType.StoredProcedure);
            return rows.ToList();
        }

        public async Task<dynamic?> HandleAdvancePaymentEventAsync(Models.AdvancePaymentEventRequest req)
        {
            using var conn = _db.CreateSystemBypassConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "acc.usp_Event_PostAdvancePayment",
                new { req.MessageId, req.OrganizationId, req.OrderNo, req.PaidAmount, req.PaymentMethod },
                commandType: CommandType.StoredProcedure);
        }
    }
}

namespace AccountingService.Services
{
    public sealed class AccountingV17AppService
    {
        private readonly Repositories.AccountingV17Repository _repo;
        public AccountingV17AppService(Repositories.AccountingV17Repository repo) => _repo = repo;

        private static Exception MapSql(SqlException ex)
        {
            if (ex.Number == 50012) return new ConflictException(ex.Message, ex);
            return SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) ?? (Exception)ex;
        }

        public Task<List<dynamic>> GetPeriodsAsync(Guid organizationId) => _repo.GetPeriodsAsync(organizationId);

        public async Task<dynamic?> SetPeriodStatusAsync(Guid organizationId, Models.SetAccountingPeriodStatusRequest req, string actor)
        {
            try { return await _repo.SetPeriodStatusAsync(organizationId, req, actor); }
            catch (SqlException ex) { throw MapSql(ex); }
        }

        public async Task<dynamic?> CreateCashVoucherAsync(Guid organizationId, Models.CreateCashVoucherRequest req, string actor)
        {
            try { return await _repo.CreateCashVoucherAsync(organizationId, req, actor); }
            catch (SqlException ex) { throw MapSql(ex); }
        }

        public Task<PagedResult<dynamic>> GetCashVouchersPagedAsync(Guid organizationId, string? voucherType, int page, int pageSize)
        {
            var (p, ps) = PaginationGuard.ValidateAndClamp(page, pageSize, 100);
            return _repo.GetCashVouchersPagedAsync(organizationId, voucherType, p, ps);
        }

        public Task<List<dynamic>> GetBalanceSheetAsync(Guid? organizationId, DateTime? asOfDate)
            => _repo.GetBalanceSheetAsync(organizationId, asOfDate);

        public async Task<dynamic?> HandleAdvancePaymentEventAsync(Models.AdvancePaymentEventRequest req)
        {
            try { return await _repo.HandleAdvancePaymentEventAsync(req); }
            catch (SqlException ex) { throw MapSql(ex); }
        }
    }
}

namespace AccountingService.Controllers
{
    [ApiController]
    [Route("api/accounting")]
    public sealed class AccountingV17Controller : ControllerBase
    {
        private readonly Services.AccountingV17AppService _service;
        private readonly TenantContext _tenant;

        public AccountingV17Controller(Services.AccountingV17AppService service, TenantContext tenant)
        {
            _service = service;
            _tenant = tenant;
        }

        [HttpGet("periods")]
        [Authorize(Policy = "accounting.ledger.view")]
        [RequireFeature("MODULE_ACCOUNTING")]
        public async Task<IActionResult> GetPeriods()
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var rows = await _service.GetPeriodsAsync(_tenant.OrganizationId.Value);
            return Ok(ApiResponse<object>.Ok(rows));
        }

        [HttpPost("periods")]
        [Authorize(Policy = "accounting.ledger.post")]
        [RequireFeature("MODULE_ACCOUNTING")]
        public async Task<IActionResult> SetPeriodStatus([FromBody] Models.SetAccountingPeriodStatusRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var saved = await _service.SetPeriodStatusAsync(_tenant.OrganizationId.Value, req, User.Identity?.Name ?? "ketoan");
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, $"Đã cập nhật kỳ kế toán {req.PeriodMonth:00}/{req.PeriodYear} -> {req.Status}."));
        }

        [HttpGet("cash-vouchers")]
        [Authorize(Policy = "accounting.ledger.view")]
        [RequireFeature("MODULE_ACCOUNTING")]
        public async Task<IActionResult> GetCashVouchers([FromQuery] string? voucherType = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var paged = await _service.GetCashVouchersPagedAsync(_tenant.OrganizationId.Value, voucherType, page, pageSize);
            return Ok(ApiResponse<object>.Ok(paged));
        }

        [HttpPost("cash-vouchers")]
        [Authorize(Policy = "accounting.ledger.post")]
        [RequireFeature("MODULE_ACCOUNTING")]
        public async Task<IActionResult> CreateCashVoucher([FromBody] Models.CreateCashVoucherRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var saved = await _service.CreateCashVoucherAsync(_tenant.OrganizationId.Value, req, User.Identity?.Name ?? "ketoan");
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã lập phiếu thu/chi và tự động ghi sổ cái kép."));
        }

        [HttpGet("reports/balance-sheet")]
        [Authorize(Policy = "accounting.reports.view")]
        [RequireFeature("MODULE_ACCOUNTING")]
        public async Task<IActionResult> GetBalanceSheet([FromQuery] DateTime? asOfDate = null)
        {
            // DEF-V17-002: Bắt buộc có OrganizationId để cô lập dữ liệu tài chính theo Tenant
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId để xem Bảng Cân đối Kế toán.", ErrorCodes.ValidationError));
            var rows = await _service.GetBalanceSheetAsync(_tenant.OrganizationId.Value, asOfDate);
            return Ok(ApiResponse<object>.Ok(rows));
        }

        [HttpPost("events/advance-payment")]
        [Authorize(Policy = "internal.system")]
        public async Task<IActionResult> OnAdvancePayment([FromBody] Models.AdvancePaymentEventRequest req)
        {
            if (req.OrganizationId == Guid.Empty && _tenant.OrganizationId.HasValue)
                req.OrganizationId = _tenant.OrganizationId.Value;
            var res = await _service.HandleAdvancePaymentEventAsync(req);
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã hạch toán tiền ứng trước khách hàng Nợ 111/112 · Có 1311 (VAS 14)."));
        }
    }
}
