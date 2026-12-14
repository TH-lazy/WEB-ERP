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

        public OrderV17AppService(OrderV17Repository repo)
        {
            _repo = repo;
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
            try { return await _repo.DecideQuarantineAsync(orderId, organizationId, decision, actor, reason); }
            catch (SqlException ex) { throw MapSql(ex); }
        }

        public Task<List<dynamic>> GetOutboxDeadLettersAsync(int top = 50) => _repo.GetOutboxDeadLettersAsync(Math.Clamp(top, 1, 200));

        public async Task<dynamic?> ReplayOutboxMessageAsync(long outboxMessageId)
        {
            try { return await _repo.ReplayOutboxMessageAsync(outboxMessageId); }
            catch (SqlException ex) { throw MapSql(ex); }
        }

        public async Task<dynamic?> OpenPosShiftAsync(Guid organizationId, OpenPosShiftRequest req, string cashier)
        {
            try { return await _repo.OpenPosShiftAsync(organizationId, req, cashier); }
            catch (SqlException ex) { throw MapSql(ex); }
        }

        public Task<object> GetCurrentPosShiftAsync(Guid organizationId, string? cashier)
            => _repo.GetCurrentPosShiftAsync(organizationId, cashier);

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
