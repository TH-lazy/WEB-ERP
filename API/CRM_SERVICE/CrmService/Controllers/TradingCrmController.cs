using System.Data;
using CrmService.Data;
using Dapper;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Security;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace CrmService.Controllers
{
    public class InternalLoyaltyRedeemRequest
    {
        public Guid CustomerId { get; set; }
        public int PointsToRedeem { get; set; }
        public string RefOrderNo { get; set; } = string.Empty;
        public Guid IdempotencyKey { get; set; }
        public decimal VndPerPoint { get; set; } = 1000m;
    }

    public class InternalLoyaltyRollbackRequest
    {
        public Guid IdempotencyKey { get; set; }
    }

    public class InternalCreateDebtRequest
    {
        public Guid CustomerId { get; set; }
        public Guid OrganizationId { get; set; }
        public string RefOrderNo { get; set; } = string.Empty;
        public decimal DebtAmount { get; set; }
        public int DueDays { get; set; } = 30;
        public Guid IdempotencyKey { get; set; }
    }

    [ApiController]
    [Route("api/customers")]
    public class TradingCrmController : ControllerBase
    {
        private readonly CrmDbContext _db;
        private readonly TenantContext _tenant;
        private readonly IConfiguration _config;

        public TradingCrmController(CrmDbContext db, TenantContext tenant, IConfiguration config)
        {
            _db = db;
            _tenant = tenant;
            _config = config;
        }

        [HttpGet("{customerId:guid}/trading-summary")]
        [Authorize(Policy = "crm.customers.view")]
        public async Task<IActionResult> GetTradingSummary(Guid customerId)
        {
            var orgId = _tenant.OrganizationId ?? Guid.Empty;
            using var conn = _db.CreateConnection();
            var data = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "crm.usp_Customer_GetTradingSummary",
                new { CustomerId = customerId, OrganizationId = orgId },
                commandType: CommandType.StoredProcedure);

            if (data == null)
                return NotFound(ApiResponse<object>.Fail("Không tìm thấy thông tin khách hàng.", ErrorCodes.NotFound));

            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpPost("internal/loyalty/redeem")]
        [AllowAnonymous]
        public async Task<IActionResult> RedeemLoyaltyInternal([FromBody] InternalLoyaltyRedeemRequest req)
        {
            if (!InternalServiceKeyGuard.IsValid(Request, _config))
                return Unauthorized(ApiResponse<object>.Fail("Thiếu hoặc sai X-Internal-Service-Key.", ErrorCodes.Unauthorized));

            try
            {
                using var conn = _db.CreateSystemConnection();
                var res = await conn.QueryFirstOrDefaultAsync<dynamic>(
                    "crm.usp_Loyalty_RedeemAtomic",
                    new
                    {
                        req.CustomerId,
                        req.PointsToRedeem,
                        req.RefOrderNo,
                        req.IdempotencyKey,
                        req.VndPerPoint
                    },
                    commandType: CommandType.StoredProcedure);
                return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã đổi điểm thưởng thành công."));
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        [HttpPost("internal/loyalty/rollback")]
        [AllowAnonymous]
        public async Task<IActionResult> RollbackLoyaltyInternal([FromBody] InternalLoyaltyRollbackRequest req)
        {
            if (!InternalServiceKeyGuard.IsValid(Request, _config))
                return Unauthorized(ApiResponse<object>.Fail("Thiếu hoặc sai X-Internal-Service-Key.", ErrorCodes.Unauthorized));

            using var conn = _db.CreateSystemConnection();
            await conn.ExecuteAsync(
                "crm.usp_Loyalty_RollbackRedeem",
                new { req.IdempotencyKey },
                commandType: CommandType.StoredProcedure);
            return Ok(ApiResponse<object>.Ok(new { rolledBack = true }));
        }

        [HttpPost("internal/debts/from-order")]
        [AllowAnonymous]
        public async Task<IActionResult> CreateDebtFromOrderInternal([FromBody] InternalCreateDebtRequest req)
        {
            if (!InternalServiceKeyGuard.IsValid(Request, _config))
                return Unauthorized(ApiResponse<object>.Fail("Thiếu hoặc sai X-Internal-Service-Key.", ErrorCodes.Unauthorized));

            try
            {
                using var conn = _db.CreateSystemConnection();
                var res = await conn.QueryFirstOrDefaultAsync<dynamic>(
                    "crm.usp_CustomerDebt_CreateFromOrder",
                    new
                    {
                        req.CustomerId,
                        req.OrganizationId,
                        req.RefOrderNo,
                        req.DebtAmount,
                        req.DueDays,
                        req.IdempotencyKey
                    },
                    commandType: CommandType.StoredProcedure);
                return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã ghi nhận công nợ AR từ phiếu giao dịch."));
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }
    }
}
