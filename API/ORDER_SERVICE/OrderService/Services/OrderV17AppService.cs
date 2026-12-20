using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using Microsoft.Data.SqlClient;
using OrderService.Models;
using OrderService.Repositories;

namespace OrderService.Services
{
    public sealed class OrderV17AppService
    {
        private readonly OrderV17Repository _repo;
        private readonly OrderAppService? _orderService;

        public OrderV17AppService(OrderV17Repository repo, OrderAppService? orderService = null)
        {
            _repo = repo;
            _orderService = orderService;
        }

        private static Exception MapSql(SqlException ex) => SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) ?? (Exception)ex;

        public Task<List<dynamic>> GetPromotionsAsync(Guid? organizationId, bool includeInactive = false)
            => _repo.GetPromotionsAsync(organizationId, includeInactive);

        public async Task<dynamic?> UpsertPromotionAsync(Guid organizationId, UpsertPromotionRequest req, string actor)
        {
            try { return await _repo.UpsertPromotionAsync(organizationId, req, actor); }
            catch (SqlException ex) { throw MapSql(ex); }
        }

        public Task<PromotionEvaluationResult> EvaluatePromotionAsync(
            Guid organizationId, string promoCode, decimal subtotal, decimal shippingFee, string channel, string? customerRef)
            => _repo.EvaluatePromotionAsync(organizationId, promoCode, subtotal, shippingFee, channel, customerRef);

        public Task<PagedResult<dynamic>> GetQuarantinePagedAsync(Guid organizationId, int page, int pageSize)
        {
            var (p, ps) = PaginationGuard.ValidateAndClamp(page, pageSize, 100);
            return _repo.GetQuarantinePagedAsync(organizationId, p, ps);
        }

        public async Task<dynamic?> DecideQuarantineAsync(Guid orderId, Guid organizationId, string decision, string actor, string? reason)
        {
            try
            {
                var res = await _repo.DecideQuarantineAsync(orderId, organizationId, decision, actor, reason);
                // DEF-V17-010: Nếu từ chối (REJECTED) một đơn đã giữ chỗ tồn kho (RESERVED/CONFIRMED), gọi CancelAsync chuẩn để nhả kho!
                if (string.Equals(decision, "REJECTED", StringComparison.OrdinalIgnoreCase)
                    && _orderService != null
                    && res is IDictionary<string, object> dict)
                {
                    var prevStatus = dict.TryGetValue("PreviousOrderStatus", out var ps) ? ps?.ToString() : null;
                    var currStatus = dict.TryGetValue("OrderStatus", out var cs) ? cs?.ToString() : null;
                    if (!string.Equals(currStatus, "CANCELLED", StringComparison.OrdinalIgnoreCase)
                        && OrderDomainRules.RequiresInventoryReleaseOnCancel(prevStatus ?? currStatus))
                    {
                        await _orderService.CancelAsync(orderId, new CancelOrderRequest
                        {
                            Reason = string.IsNullOrWhiteSpace(reason) ? "Từ chối đơn hàng nghi vấn (Quarantine REJECTED) — nhả tồn kho" : reason,
                            Actor = actor
                        });
                    }
                }
                return res;
            }
            catch (SqlException ex) { throw MapSql(ex); }
        }

        public async Task<List<dynamic>> GetOutboxDeadLettersAsync(Guid? organizationId, bool isPlatformAdmin, int top = 50)
        {
            if (!isPlatformAdmin && (!organizationId.HasValue || organizationId.Value == Guid.Empty))
                throw new ForbiddenException("Thiếu OrganizationId để truy cập Outbox DLQ.");
            try { return await _repo.GetOutboxDeadLettersAsync(organizationId, isPlatformAdmin, Math.Clamp(top, 1, 200)); }
            catch (SqlException ex) { throw MapSql(ex); }
        }

        public async Task<dynamic?> ReplayOutboxMessageAsync(long outboxMessageId, Guid? organizationId, bool isPlatformAdmin)
        {
            if (!isPlatformAdmin && (!organizationId.HasValue || organizationId.Value == Guid.Empty))
                throw new ForbiddenException("Thiếu OrganizationId để replay Outbox DLQ.");
            try { return await _repo.ReplayOutboxMessageAsync(outboxMessageId, organizationId, isPlatformAdmin); }
            catch (SqlException ex) { throw MapSql(ex); }
        }

        public async Task<dynamic?> OpenPosShiftAsync(Guid organizationId, OpenPosShiftRequest req, string cashier)
        {
            try { return await _repo.OpenPosShiftAsync(organizationId, req, cashier); }
            catch (SqlException ex) { throw MapSql(ex); }
        }

        public async Task<object> GetCurrentPosShiftAsync(Guid organizationId, string? cashier, bool maskExpectedForBlindCount = true)
        {
            var raw = await _repo.GetCurrentPosShiftAsync(organizationId, cashier);
            if (!maskExpectedForBlindCount) return raw;

            // DEF-V17-012: Ẩn ExpectedCash ở phía Server trong khi ca đang OPEN để đảm bảo đếm tiền mù (Blind Cash Count) thực sự
            var shiftProp = raw.GetType().GetProperty("shift")?.GetValue(raw);
            var movProp = raw.GetType().GetProperty("movements")?.GetValue(raw);
            if (shiftProp is IDictionary<string, object> shiftDict)
            {
                var status = shiftDict.TryGetValue("Status", out var st) ? st?.ToString() : null;
                if (string.Equals(status, "OPEN", StringComparison.OrdinalIgnoreCase))
                {
                    var sanitized = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                    foreach (var kv in shiftDict) sanitized[kv.Key] = kv.Value;
                    sanitized["ExpectedCash"] = null;
                    sanitized["TotalCashSales"] = null;
                    sanitized["BlindCountMasked"] = true;
                    return new { shift = sanitized, movements = movProp };
                }
            }
            return raw;
        }

        public async Task<dynamic?> AddCashMovementAsync(Guid shiftId, Guid organizationId, PosShiftCashMovementRequest req, string actor)
        {
            try { return await _repo.AddCashMovementAsync(shiftId, organizationId, req, actor); }
            catch (SqlException ex) { throw MapSql(ex); }
        }

        public async Task<dynamic?> ClosePosShiftAsync(Guid shiftId, Guid organizationId, ClosePosShiftRequest req, string actor)
        {
            try { return await _repo.ClosePosShiftAsync(shiftId, organizationId, req, actor); }
            catch (SqlException ex) { throw MapSql(ex); }
        }

        public Task<PagedResult<dynamic>> GetPosShiftHistoryAsync(Guid organizationId, int page, int pageSize)
        {
            var (p, ps) = PaginationGuard.ValidateAndClamp(page, pageSize, 100);
            return _repo.GetPosShiftHistoryAsync(organizationId, p, ps);
        }
    }
}
