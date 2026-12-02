using System.Text.Json;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Security;
using Microsoft.Data.SqlClient;
using OrderService.Models;
using OrderService.Repositories;

namespace OrderService.Services
{
    public class PaymentAppService
    {
        private readonly PaymentRepository _repo;
        private readonly OrderRepository _orderRepo;
        private readonly IConfiguration _config;

        public PaymentAppService(PaymentRepository repo, OrderRepository orderRepo, IConfiguration config)
        {
            _repo = repo;
            _orderRepo = orderRepo;
            _config = config;
        }

        private static Exception MapSqlException(SqlException ex) => ex.Number switch
        {
            50001 => new NotFoundException(ex.Message),
            50003 or 50009 => new BusinessException(ex.Message, ErrorCodes.Conflict, ex),
            >= 50000 and <= 50099 => new BusinessException(ex.Message, ErrorCodes.ValidationError, ex),
            _ => ex
        };

        /// <summary>
        /// Kiểm tra Replay Protection Timestamp Window cho Webhook IPN (±5 phút).
        /// </summary>
        public static bool IsWebhookTimestampWithinWindow(string? unixTimestampHeader, DateTimeOffset? utcNow = null, int toleranceSeconds = 300)
        {
            if (string.IsNullOrWhiteSpace(unixTimestampHeader))
                return true; // Tương thích ngược nếu đối tác chưa gửi header timestamp

            if (!long.TryParse(unixTimestampHeader.Trim(), out var unixSec))
                return false;

            var nowSec = (utcNow ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds();
            return Math.Abs(nowSec - unixSec) <= toleranceSeconds;
        }

        public async Task<(object Data, string Message)> RecordPaymentAsync(RecordPaymentRequest request)
        {
            if (request.ExpectedAmount <= 0 || request.ActualReceivedAmount < 0)
                throw new BusinessException("Số tiền thanh toán không hợp lệ.");

            if (request.IdempotencyKey == Guid.Empty)
                request.IdempotencyKey = Guid.NewGuid();

            try
            {
                var result = await _repo.RecordPaymentAsync(Guid.NewGuid(), request);
                if ((bool)result.IdempotentReplay)
                {
                    return (new
                    {
                        paymentId = (Guid)result.PaymentId,
                        status = (string)result.PaymentStatus,
                        received = (decimal)result.ActualReceivedAmount,
                        changeAmount = (decimal?)result.ChangeAmount,
                        idempotentReplay = true
                    }, "Giao dịch trùng IdempotencyKey — không thu tiền lặp.");
                }

                // Vá P0-2: Nạp đầy đủ ngữ cảnh đơn hàng thật (OrganizationId, OrderNo, CustomerRef, TaxAmount, Exact COGS) vào sự kiện OrderPaid
                await EnqueueRealOrderPaidEventAsync(
                    request.OrderId,
                    (decimal)result.PaidAmount,
                    request.ExpectedAmount,
                    request.PaymentMethod,
                    request.CreatedBy);

                return (new
                {
                    paymentId = (Guid)result.PaymentId,
                    paymentStatus = (string)result.PaymentStatus,
                    orderPaymentStatus = (string)result.OrderPaymentStatus,
                    orderStatus = (string)result.OrderStatus,
                    paidAmount = (decimal)result.PaidAmount,
                    changeAmount = (decimal?)result.ChangeAmount
                }, "Ghi nhận thanh toán thành công.");
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        private async Task EnqueueRealOrderPaidEventAsync(
            Guid orderId,
            decimal paidAmount,
            decimal fallbackGrandTotal,
            string? paymentMethod,
            string? fallbackCustomer)
        {
            try
            {
                var detail = await _orderRepo.GetDetailByIdAsync(orderId);
                string orderNo = orderId.ToString();
                Guid orgId = Guid.Empty;
                string? customerRef = fallbackCustomer;
                decimal grandTotal = fallbackGrandTotal;
                decimal taxAmount = 0m;
                decimal cogsAmount = 0m;

                if (detail != null)
                {
                    var orderProp = detail.GetType().GetProperty("order")?.GetValue(detail) as IDictionary<string, object>;
                    if (orderProp != null)
                    {
                        if (orderProp.TryGetValue("OrderNo", out var oNo) && oNo != null) orderNo = oNo.ToString() ?? orderNo;
                        if (orderProp.TryGetValue("OrganizationId", out var oOrg) && oOrg is Guid gOrg) orgId = gOrg;
                        if (orderProp.TryGetValue("CustomerRef", out var oCust) && oCust != null && !string.IsNullOrWhiteSpace(oCust.ToString()))
                            customerRef = oCust.ToString();
                        if (orderProp.TryGetValue("GrandTotal", out var oGt) && oGt != null) grandTotal = Convert.ToDecimal(oGt);
                        if (orderProp.TryGetValue("TaxAmount", out var oTax) && oTax != null) taxAmount = Convert.ToDecimal(oTax);
                    }

                    if (detail.GetType().GetProperty("lines")?.GetValue(detail) is IEnumerable<dynamic> orderLines)
                    {
                        foreach (var ln in orderLines)
                        {
                            if (ln is IDictionary<string, object> d)
                            {
                                var qty = d.TryGetValue("Qty", out var q) && q != null ? Convert.ToDecimal(q) : 0m;
                                var uPrice = d.TryGetValue("UnitPrice", out var up) && up != null ? Convert.ToDecimal(up) : 0m;
                                decimal unitCost = d.TryGetValue("UnitCostSnapshot", out var uc) && uc != null && uc != DBNull.Value
                                    ? Convert.ToDecimal(uc)
                                    : Math.Round(uPrice * 0.72m, 2);
                                cogsAmount += qty * unitCost;
                            }
                        }
                    }
                }

                var evtId = Guid.NewGuid();
                var payload = JsonSerializer.Serialize(new
                {
                    messageId = evtId,
                    orderNo,
                    organizationId = orgId,
                    organizationCode = "STORE",
                    ecosystemId = Guid.Parse("79000000-0000-0000-0000-000000000001"),
                    customerIdentityRef = customerRef,
                    customerName = customerRef,
                    grandTotal,
                    paidAmount,
                    taxAmount,
                    cogsAmount,
                    paymentMethod = string.IsNullOrWhiteSpace(paymentMethod) ? "BANK_TRANSFER" : paymentMethod
                });
                await _orderRepo.EnqueueOutboxEventAsync(evtId, "SalesOrder", orderId, "OrderPaid", payload);
            }
            catch
            {
                /* Không làm gián đoạn giao dịch thanh toán chính */
            }
        }

        public async Task<(object Data, string Message)> HandleWebhookAsync(
            PaymentWebhookRequest request,
            string? headerSignature = null,
            string? headerTimestamp = null)
        {
            if (string.IsNullOrWhiteSpace(request.ProviderName) || string.IsNullOrWhiteSpace(request.ProviderEventId))
                throw new BusinessException("Thiếu ProviderName hoặc ProviderEventId.");

            // Chống Replay Attack qua cửa sổ thời gian ±5 phút
            if (!IsWebhookTimestampWithinWindow(headerTimestamp))
                throw new UnauthorizedException("Timestamp Webhook đã hết hạn hoặc không hợp lệ (Replay Protection ±5 phút).");

            var enforceHmac = _config.GetValue("Webhook:EnforceHmac", true);
            var hmacSecret = _config["Webhook:SecretKey"]
                ?? Environment.GetEnvironmentVariable("ERP_WEBHOOK_HMAC_SECRET")
                ?? "ERP_ELITE_WEBHOOK_HMAC_SECRET_DEV";

            if (!string.IsNullOrWhiteSpace(headerSignature))
            {
                var payloadToVerify = request.RawPayload ?? $"{request.ProviderName}|{request.ProviderEventId}|{request.OrderNo}|{request.Amount}";
                if (!HmacSignatureHelper.VerifyHmacSha256(payloadToVerify, headerSignature, hmacSecret))
                    throw new UnauthorizedException("Chữ ký Webhook HMAC-SHA256 không hợp lệ.");
            }
            else if (enforceHmac)
            {
                throw new UnauthorizedException("Thiếu header X-Webhook-Signature để xác thực chữ ký HMAC-SHA256.");
            }

            try
            {
                var processedStatus = await _repo.HandleWebhookAsync(request);
                if (processedStatus == "DUPLICATE_IGNORED")
                    return (new { status = "DUPLICATE_IGNORED" }, "Webhook đã được xử lý trước đó.");

                // Vá P0-2b: Webhook thanh toán thành công cũng phải enqueue OrderPaid để tự động cộng điểm Loyalty & hạch toán GL
                if (request.Amount > 0 && !string.Equals(processedStatus, "FAILED", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        var evtId = Guid.NewGuid();
                        var payload = JsonSerializer.Serialize(new
                        {
                            messageId = evtId,
                            orderNo = request.OrderNo ?? request.ProviderEventId,
                            organizationId = Guid.Empty,
                            organizationCode = "STORE",
                            ecosystemId = Guid.Parse("79000000-0000-0000-0000-000000000001"),
                            grandTotal = request.Amount,
                            paidAmount = request.Amount,
                            taxAmount = Math.Round(request.Amount / 11m, 2),
                            cogsAmount = 0m,
                            paymentMethod = request.ProviderName
                        });
                        await _orderRepo.EnqueueOutboxEventAsync(evtId, "PaymentWebhook", evtId, "OrderPaid", payload);
                    }
                    catch { /* Best effort */ }
                }

                return (new { processedStatus, request.OrderNo }, "Xử lý Webhook IPN thành công.");
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task<(object Data, string Message)> CreateRefundAsync(Guid paymentId, CreateRefundRequest request)
        {
            if (request.RefundAmount <= 0)
                throw new BusinessException("Số tiền hoàn phải lớn hơn 0.");

            if (request.IdempotencyKey == Guid.Empty)
                request.IdempotencyKey = Guid.NewGuid();

            try
            {
                var result = await _repo.CreateRefundAsync(Guid.NewGuid(), paymentId, request);
                if ((bool)result.IdempotentReplay)
                {
                    return (new
                    {
                        refundId = (Guid)result.RefundId,
                        refundAmount = (decimal)result.RefundAmount,
                        status = (string)result.PaymentStatus,
                        idempotentReplay = true
                    }, "Yêu cầu hoàn tiền trùng IdempotencyKey — không hoàn lặp.");
                }

                return (new
                {
                    refundId = (Guid)result.RefundId,
                    refundAmount = (decimal)result.RefundAmount,
                    paymentStatus = (string)result.PaymentStatus,
                    orderPaymentStatus = (string)result.OrderPaymentStatus
                }, "Hoàn tiền thành công.");
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }
    }
}
