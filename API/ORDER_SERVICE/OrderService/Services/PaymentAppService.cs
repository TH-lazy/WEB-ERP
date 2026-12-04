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
        private readonly OrderAppService? _orderService;
        private readonly IConfiguration _config;

        public PaymentAppService(
            PaymentRepository repo,
            OrderRepository orderRepo,
            IConfiguration config,
            OrderAppService? orderService = null)
        {
            _repo = repo;
            _orderRepo = orderRepo;
            _config = config;
            _orderService = orderService;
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

                // V7.0: Với đơn bán tại quầy (POS), tự động xuất kho (Auto-Issue) trừ QtyOnHand & chốt Exact COGS TRƯỚC KHI hạch toán GL!
                bool autoIssuedPos = await TryAutoIssuePosOrderAsync(request.OrderId, request.CreatedBy);

                await EnqueueRealOrderPaidEventAsync(
                    request.OrderId,
                    (decimal)result.PaidAmount,
                    request.ExpectedAmount,
                    request.PaymentMethod,
                    request.CreatedBy,
                    autoIssuedPos);

                return (new
                {
                    paymentId = (Guid)result.PaymentId,
                    paymentStatus = (string)result.PaymentStatus,
                    orderPaymentStatus = (string)result.OrderPaymentStatus,
                    orderStatus = autoIssuedPos ? "SHIPPED" : (string)result.OrderStatus,
                    paidAmount = (decimal)result.PaidAmount,
                    changeAmount = (decimal?)result.ChangeAmount,
                    autoIssuedPos
                }, "Ghi nhận thanh toán thành công.");
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        private async Task<bool> TryAutoIssuePosOrderAsync(Guid orderId, string? actor)
        {
            if (_orderService == null) return false;
            try
            {
                var (order, lines) = await _orderRepo.GetForShipAsync(orderId);
                if (order == null || lines.Count == 0) return false;

                var orderDict = order as IDictionary<string, object>;
                string channel = orderDict != null && orderDict.TryGetValue("Channel", out var chVal) && chVal != null
                    ? chVal.ToString() ?? "" : "";
                if (!string.Equals(channel, "POS", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(channel, "FORMULA", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                var unshippedLines = new List<ShipOrderLineRequest>();
                foreach (var ln in lines)
                {
                    var d = ln as IDictionary<string, object>;
                    string lineType = d != null && d.TryGetValue("LineType", out var ltVal) && ltVal != null ? ltVal.ToString() ?? "SALE" : "SALE";
                    if (string.Equals(lineType, "BUYBACK", StringComparison.OrdinalIgnoreCase)) continue;
                    decimal qty = Convert.ToDecimal(ln.Qty);
                    decimal shipped = Convert.ToDecimal(ln.ShippedQty);
                    decimal cancelled = Convert.ToDecimal(ln.CancelledQty);
                    decimal rem = qty - shipped - cancelled;
                    if (rem > 0m)
                    {
                        unshippedLines.Add(new ShipOrderLineRequest
                        {
                            OrderLineId = (Guid)ln.OrderLineId,
                            ShipQty = rem
                        });
                    }
                }

                if (unshippedLines.Count == 0) return false;

                string whRef = orderDict != null && orderDict.TryGetValue("WarehouseRef", out var wVal) && wVal != null
                    ? wVal.ToString() ?? "HCM-MAIN" : "HCM-MAIN";

                await _orderService.ShipAsync(orderId, new ShipOrderRequest
                {
                    WarehouseRef = whRef,
                    CarrierCode = "SELF_PICKUP",
                    Actor = string.IsNullOrWhiteSpace(actor) ? "pos-auto-issue" : actor,
                    Lines = unshippedLines
                }, emitAccountingShippedEvent: false);

                return true;
            }
            catch
            {
                return false;
            }
        }

        private async Task EnqueueRealOrderPaidEventAsync(
            Guid orderId,
            decimal paidAmount,
            decimal fallbackGrandTotal,
            string? paymentMethod,
            string? fallbackCustomer,
            bool autoIssuedPos)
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
                bool hasShippedLines = autoIssuedPos;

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
                                var lineType = d.TryGetValue("LineType", out var lt) && lt != null ? lt.ToString() : "SALE";
                                if (string.Equals(lineType, "BUYBACK", StringComparison.OrdinalIgnoreCase)) continue;
                                var qty = d.TryGetValue("Qty", out var q) && q != null ? Convert.ToDecimal(q) : 0m;
                                var shippedQty = d.TryGetValue("ShippedQty", out var sq) && sq != null ? Convert.ToDecimal(sq) : 0m;
                                if (shippedQty > 0m) hasShippedLines = true;

                                // V7.0: Xóa bỏ fallback giả 0.72 — chỉ hạch toán giá vốn thật (UnitCostSnapshot)
                                if (d.TryGetValue("UnitCostSnapshot", out var uc) && uc != null && uc != DBNull.Value)
                                {
                                    cogsAmount += Math.Round(qty * Convert.ToDecimal(uc), 2, MidpointRounding.AwayFromZero);
                                }
                            }
                        }
                    }
                }

                // Chỉ gộp hạch toán TK 632/156 vào OrderPaid khi đơn đã xuất kho (POS Auto-Issue); đơn WEB giao sau sẽ hạch toán COGS tại OrderShipped!
                bool includeCogs = hasShippedLines && cogsAmount > 0m;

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
                    cogsAmount = includeCogs ? cogsAmount : 0m,
                    includeCogs,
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

                // V7.0: Tra cứu đúng OrderId & OrganizationId thật từ OrderNo thay vì hardcode Guid.Empty
                if (request.Amount > 0 && !string.Equals(processedStatus, "FAILED", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        dynamic? ord = !string.IsNullOrWhiteSpace(request.OrderNo)
                            ? await _orderRepo.GetByOrderNoAsync(request.OrderNo.Trim())
                            : null;
                        if (ord != null)
                        {
                            await EnqueueRealOrderPaidEventAsync(
                                (Guid)ord.OrderId,
                                request.Amount,
                                (decimal)ord.GrandTotal,
                                request.ProviderName,
                                (string?)ord.CustomerRef,
                                autoIssuedPos: false);
                        }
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
