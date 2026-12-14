using System.Data;
using Dapper;
using ERP.BuildingBlocks.Common;
using OrderService.Data;
using OrderService.Models;

namespace OrderService.Repositories
{
    public sealed class OrderV17Repository
    {
        private readonly OrderDbContext _db;

        public OrderV17Repository(OrderDbContext db)
        {
            _db = db;
        }

        // === PROMOTIONS ===
        public async Task<List<dynamic>> GetPromotionsAsync(Guid? organizationId, bool includeInactive = false)
        {
            using var conn = _db.CreateConnection();
            var rows = await conn.QueryAsync<dynamic>(
                "ord.usp_Promotion_GetAll",
                new { OrganizationId = organizationId, IncludeInactive = includeInactive },
                commandType: CommandType.StoredProcedure);
            return rows.ToList();
        }

        public async Task<dynamic?> UpsertPromotionAsync(Guid organizationId, UpsertPromotionRequest req, string actor)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_Promotion_Upsert",
                new
                {
                    OrganizationId = organizationId,
                    req.PromoCode,
                    req.PromoName,
                    req.DiscountType,
                    req.DiscountValue,
                    req.MaxDiscountCap,
                    req.MinOrderAmount,
                    req.MaxTotalUses,
                    req.MaxUsesPerCustomer,
                    req.ApplicableChannel,
                    req.ValidFromUtc,
                    req.ValidToUtc,
                    req.IsActive,
                    Actor = actor
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<PromotionEvaluationResult> EvaluatePromotionAsync(
            Guid organizationId, string promoCode, decimal subtotal, decimal shippingFee, string channel, string? customerRef)
        {
            using var conn = _db.CreateConnection();
            var res = await conn.QueryFirstOrDefaultAsync<PromotionEvaluationResult>(
                "ord.usp_Promotion_Evaluate",
                new
                {
                    OrganizationId = organizationId,
                    PromoCode = promoCode,
                    Subtotal = subtotal,
                    ShippingFee = shippingFee,
                    Channel = channel,
                    CustomerRef = customerRef
                },
                commandType: CommandType.StoredProcedure);
            return res ?? new PromotionEvaluationResult { IsValid = false, Message = "Mã khuyến mãi không hợp lệ." };
        }

        public async Task RecordPromotionUsageAsync(
            Guid promotionId, Guid organizationId, Guid orderId, string? customerRef, decimal discountApplied)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "ord.usp_Promotion_RecordUsage",
                new
                {
                    PromotionId = promotionId,
                    OrganizationId = organizationId,
                    OrderId = orderId,
                    CustomerRef = customerRef,
                    DiscountApplied = discountApplied
                },
                commandType: CommandType.StoredProcedure);
        }

        // === ANTI-ABUSE RISK & QUARANTINE ===
        public async Task ApplyRiskMetadataAsync(
            Guid orderId, int riskScore, string? riskFlagsJson, string? clientIpHash,
            string? deviceFingerprint, string quarantineStatus, DateTime? expiresAtUtc)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "ord.usp_Order_ApplyRiskMetadata",
                new
                {
                    OrderId = orderId,
                    RiskScore = riskScore,
                    RiskFlagsJson = riskFlagsJson,
                    ClientIpHash = clientIpHash,
                    DeviceFingerprint = deviceFingerprint,
                    QuarantineStatus = quarantineStatus,
                    ExpiresAtUtc = expiresAtUtc
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<PagedResult<dynamic>> GetQuarantinePagedAsync(Guid organizationId, int page, int pageSize)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "ord.usp_Order_GetQuarantinePaged",
                new { OrganizationId = organizationId, Page = page, PageSize = pageSize },
                commandType: CommandType.StoredProcedure);
            var items = (await multi.ReadAsync<dynamic>()).ToList();
            var total = await multi.ReadFirstOrDefaultAsync<int>();
            return new PagedResult<dynamic> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
        }

        public async Task<dynamic?> DecideQuarantineAsync(Guid orderId, Guid organizationId, string decision, string actor, string? reason)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_Order_DecideQuarantine",
                new { OrderId = orderId, OrganizationId = organizationId, Decision = decision, Actor = actor, Reason = reason },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<List<dynamic>> GetExpiredPendingWebAsync(int top = 30)
        {
            using var conn = _db.CreateSystemConnection();
            var rows = await conn.QueryAsync<dynamic>(
                "ord.usp_Order_GetExpiredPendingWeb",
                new { Top = top },
                commandType: CommandType.StoredProcedure);
            return rows.ToList();
        }

        // === OUTBOX DLQ (DEF-V17-003: Cô lập theo OrganizationId trừ Platform SuperAdmin) ===
        public async Task<List<dynamic>> GetOutboxDeadLettersAsync(Guid? organizationId, bool isPlatformAdmin, int top = 50)
        {
            using var conn = isPlatformAdmin ? _db.CreateSystemConnection() : _db.CreateConnection();
            var rows = await conn.QueryAsync<dynamic>(
                "ord.usp_Outbox_GetDeadLetters",
                new { OrganizationId = organizationId, IsPlatformAdmin = isPlatformAdmin, Top = top },
                commandType: CommandType.StoredProcedure);
            return rows.ToList();
        }

        public async Task<dynamic?> ReplayOutboxMessageAsync(long outboxMessageId, Guid? organizationId, bool isPlatformAdmin)
        {
            using var conn = isPlatformAdmin ? _db.CreateSystemConnection() : _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_Outbox_ReplayMessage",
                new { OutboxMessageId = outboxMessageId, OrganizationId = organizationId, IsPlatformAdmin = isPlatformAdmin },
                commandType: CommandType.StoredProcedure);
        }

        // === POS SHIFTS & CASH DRAWER ===
        public async Task<dynamic?> OpenPosShiftAsync(Guid organizationId, OpenPosShiftRequest req, string cashier)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_PosShift_Open",
                new
                {
                    OrganizationId = organizationId,
                    BranchCode = req.BranchCode ?? "HQ",
                    RegisterCode = req.RegisterCode ?? "POS-01",
                    CashierUsername = cashier,
                    req.OpeningCash,
                    req.OpeningNote
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<object> GetCurrentPosShiftAsync(Guid organizationId, string? cashier)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "ord.usp_PosShift_GetCurrent",
                new { OrganizationId = organizationId, CashierUsername = cashier },
                commandType: CommandType.StoredProcedure);
            var shift = await multi.ReadFirstOrDefaultAsync<dynamic>();
            var movements = (await multi.ReadAsync<dynamic>()).ToList();
            return new { shift, movements };
        }

        public async Task<dynamic?> AddCashMovementAsync(Guid shiftId, Guid organizationId, PosShiftCashMovementRequest req, string actor)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_PosShift_AddCashMovement",
                new
                {
                    ShiftId = shiftId,
                    OrganizationId = organizationId,
                    req.MovementType,
                    req.Amount,
                    req.Reason,
                    Actor = actor
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> ClosePosShiftAsync(Guid shiftId, Guid organizationId, ClosePosShiftRequest req, string actor)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_PosShift_Close",
                new
                {
                    ShiftId = shiftId,
                    OrganizationId = organizationId,
                    req.CountedCash,
                    req.ClosingNote,
                    Actor = actor
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<PagedResult<dynamic>> GetPosShiftHistoryAsync(Guid organizationId, int page, int pageSize)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "ord.usp_PosShift_GetHistory",
                new { OrganizationId = organizationId, Page = page, PageSize = pageSize },
                commandType: CommandType.StoredProcedure);
            var items = (await multi.ReadAsync<dynamic>()).ToList();
            var total = await multi.ReadFirstOrDefaultAsync<int>();
            return new PagedResult<dynamic> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
        }
    }
}
