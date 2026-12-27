using System.Data;
using Dapper;
using OrderService.Data;
using OrderService.Models;

namespace OrderService.Repositories
{
    public class PaymentRepository
    {
        private readonly OrderDbContext _db;

        public PaymentRepository(OrderDbContext db)
        {
            _db = db;
        }

        public async Task<dynamic?> GetOrderSummaryForFinancialDocAsync(Guid organizationId, Guid orderId)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_Order_GetSummaryForFinancialDoc",
                new { OrganizationId = organizationId, OrderId = orderId },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic> RecordPaymentAsync(Guid paymentId, RecordPaymentRequest request)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<dynamic>(
                "ord.usp_Payment_Record",
                new
                {
                    PaymentId = paymentId,
                    request.OrderId,
                    request.IdempotencyKey,
                    request.PaymentMethod,
                    request.ProviderName,
                    request.ProviderTxnId,
                    request.ExpectedAmount,
                    request.ActualReceivedAmount,
                    request.TenderedAmount,
                    request.GatewayFee,
                    CreatedBy = request.CreatedBy ?? "system",
                    PaymentDirection = string.IsNullOrWhiteSpace(request.PaymentDirection) ? "INBOUND" : request.PaymentDirection.Trim().ToUpperInvariant()
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<string> HandleWebhookAsync(PaymentWebhookRequest request)
        {
            using var conn = _db.CreateConnection();
            var result = await conn.QueryFirstAsync<dynamic>(
                "ord.usp_Payment_HandleWebhook",
                new
                {
                    request.ProviderName,
                    request.ProviderEventId,
                    request.ProviderTxnId,
                    request.OrderNo,
                    request.Amount,
                    request.GatewayFee,
                    request.Status,
                    RawPayload = request.RawPayload ?? "{}"
                },
                commandType: CommandType.StoredProcedure);

            return (string)result.ProcessedStatus;
        }

        public async Task<dynamic> CreateRefundAsync(Guid refundId, Guid paymentId, CreateRefundRequest request)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<dynamic>(
                "ord.usp_Payment_CreateRefund",
                new
                {
                    RefundId = refundId,
                    PaymentId = paymentId,
                    request.IdempotencyKey,
                    request.ReturnId,
                    request.RefundAmount,
                    request.ProviderRefundId,
                    request.Reason,
                    CreatedBy = request.CreatedBy ?? "system"
                },
                commandType: CommandType.StoredProcedure);
        }
    }
}
