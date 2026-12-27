using System.Text.Json;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Security;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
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
        private readonly ILogger<PaymentAppService>? _logger;

        public PaymentAppService(
            PaymentRepository repo,
            OrderRepository orderRepo,
            IConfiguration config,
            OrderAppService? orderService = null,
            ILogger<PaymentAppService>? logger = null)
        {
            _repo = repo;
            _orderRepo = orderRepo;
            _config = config;
            _orderService = orderService;
            _logger = logger;
        }

        /// <summary>
        /// V8.0 (IMP-UX-003): Chuẩn hóa danh sách kênh bán tại quầy được phép kích hoạt Auto-Issue POS.
        /// Bổ sung POS_FORMULA (FormulaPosPage) bên cạnh POS và FORMULA.
        /// </summary>
        public static bool IsPosAutoIssueChannel(string? channel) =>
            string.Equals(channel, "POS", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(channel, "FORMULA", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(channel, "POS_FORMULA", StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// V8.0 (Split Payment Idempotency): Chỉ kích hoạt Auto-Issue POS một lần duy nhất khi đơn đã thanh toán đủ (PAID / OVERPAID),
        /// tránh xuất kho sớm khi mới thanh toán chặng 1 của Split Payment (PARTIAL_PAID).
        /// </summary>
        public static bool ShouldTriggerPosAutoIssue(string? channel, string? orderPaymentStatus) =>
            IsPosAutoIssueChannel(channel) &&
            (string.Equals(orderPaymentStatus, "PAID", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(orderPaymentStatus, "OVERPAID", StringComparison.OrdinalIgnoreCase));

        /// <summary>
        /// DEF-V8-001 (Split Payment GL Idempotency & Outbound Payout Guard):
        /// - OUTBOUND payout (cửa hàng chi tiền trả khách khi thu mua/thu đổi) TUYỆT ĐỐI KHÔNG phát sự kiện thu doanh thu OrderPaid.
        /// - INBOUND Split Payment chỉ phát sự kiện OrderPaid ĐÚNG 1 LẦN DUY NHẤT khi đơn đạt PAID hoặc OVERPAID (bỏ qua PARTIAL_PAID chặng 1).
        /// </summary>
        public static bool ShouldEnqueueOrderPaidEvent(string? orderPaymentStatus, string? paymentDirection)
        {
            if (string.Equals(paymentDirection, "OUTBOUND", StringComparison.OrdinalIgnoreCase))
                return false;

            return string.Equals(orderPaymentStatus, "PAID", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(orderPaymentStatus, "OVERPAID", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// DEF-V7-004: Chỉ gộp COGS vào OrderPaid khi chính giao dịch thanh toán này vừa thực hiện Auto-Issue POS
        /// (emitAccountingShippedEvent = false). Với đơn PARTIAL_SHIPPED hoặc đơn đã xuất kho trước đó,
        /// sự kiện OrderShipped đã ghi nhận COGS riêng -> TUYỆT ĐỐI đặt IncludeCogs = false để tránh ghi đúp TK 632/156!
        /// </summary>
        public static (bool IncludeCogs, decimal CogsAmount) ComputeOrderPaidCogsPolicy(bool autoIssuedPos, decimal autoIssuedCogs)
        {
            if (autoIssuedPos && autoIssuedCogs > 0m)
                return (true, Math.Round(autoIssuedCogs, 2, MidpointRounding.AwayFromZero));

            return (false, 0m);
        }

        /// <summary>
        /// OBS-V7-003: Trích xuất mã IMEI/Serial từ PricingParametersJson để POS Auto-Issue truyền sang SPECIFIC_ID.
        /// </summary>
        public static string? ExtractSerialNoFromPricingParameters(string? pricingParametersJson)
        {
            if (string.IsNullOrWhiteSpace(pricingParametersJson)) return null;
            try
            {
                using var doc = JsonDocument.Parse(pricingParametersJson);
                if (doc.RootElement.ValueKind != JsonValueKind.Object) return null;
                if (doc.RootElement.TryGetProperty("serialNo", out var s1) && s1.ValueKind == JsonValueKind.String)
                {
                    var val = s1.GetString()?.Trim();
                    return string.IsNullOrWhiteSpace(val) ? null : val;
                }
                if (doc.RootElement.TryGetProperty("SerialNo", out var s2) && s2.ValueKind == JsonValueKind.String)
                {
                    var val = s2.GetString()?.Trim();
                    return string.IsNullOrWhiteSpace(val) ? null : val;
                }
            }
            catch { /* Ignore malformed json */ }
            return null;
        }

        private static AppException? TryMapSqlException(SqlException ex)
        {
            if (ex.Number == 50009) return new ConflictException(ex.Message, ex);
            return SqlErrorMapper.TryMap(ex.Number, ex.Message, ex);
        }

        private static Exception MapSqlException(SqlException ex) =>
            TryMapSqlException(ex) ?? (Exception)ex;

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

        public Task<dynamic?> GetAuthoritativeOrderSummaryAsync(Guid organizationId, Guid orderId)
            => _repo.GetOrderSummaryForFinancialDocAsync(organizationId, orderId);

        public async Task<(object Data, string Message)> RecordPaymentAsync(RecordPaymentRequest request)
        {
            if (request.ExpectedAmount <= 0 || request.ActualReceivedAmount < 0)
                throw new BusinessException("Số tiền thanh toán không hợp lệ.");

            if (request.IdempotencyKey == Guid.Empty)
                request.IdempotencyKey = Guid.NewGuid();

            // DEF-V10-001 (Defense-in-Depth): Chặn ghi nhận thanh toán đơn PENDING_CONFIRMATION trước khi gọi SP
            var existingOrder = await _orderRepo.GetForCancelAsync(request.OrderId);
            if (existingOrder != null)
            {
                string currentOrderStatus = existingOrder.OrderStatus;
                if (!OrderDomainRules.CanRecordPaymentForOrderStatus(currentOrderStatus))
                {
                    throw new ConflictException(
                        "Đơn hàng đang ở trạng thái chờ xác nhận (PENDING_CONFIRMATION). Vui lòng xác nhận đơn và giữ chỗ tồn kho trước khi ghi nhận thanh toán.");
                }
            }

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

                string orderPayStatus = (string)result.OrderPaymentStatus;
                string resolvedDirection = ((IDictionary<string, object>)result).TryGetValue("PaymentDirection", out var pdVal) && pdVal != null
                    ? pdVal.ToString() ?? "INBOUND"
                    : (string.IsNullOrWhiteSpace(request.PaymentDirection) ? "INBOUND" : request.PaymentDirection.Trim().ToUpperInvariant());

                // V7.0 + V8.0: Chỉ kích hoạt Auto-Issue POS khi đơn đã thanh toán đủ (PAID/OVERPAID — tương thích Split Payment) & kênh thuộc POS/FORMULA/POS_FORMULA
                var (autoIssuedPos, autoIssuedCogs, autoIssueWarning) =
                    (string.Equals(orderPayStatus, "PAID", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(orderPayStatus, "OVERPAID", StringComparison.OrdinalIgnoreCase))
                        ? await TryAutoIssuePosOrderAsync(request.OrderId, request.CreatedBy)
                        : (false, 0m, (string?)null);

                // DEF-V8-001: Chỉ phát sự kiện kế toán OrderPaid đúng 1 lần khi INBOUND đạt PAID/OVERPAID (không hạch toán đúp Split Payment và không đẩy OUTBOUND payout vào doanh thu 511)
                bool orderPaidEventEnqueued = false;
                if (ShouldEnqueueOrderPaidEvent(orderPayStatus, resolvedDirection))
                {
                    orderPaidEventEnqueued = await EnqueueRealOrderPaidEventAsync(
                        request.OrderId,
                        (decimal)result.PaidAmount,
                        request.ExpectedAmount,
                        request.PaymentMethod,
                        request.CreatedBy,
                        autoIssuedPos,
                        autoIssuedCogs);
                }

                return (new
                {
                    paymentId = (Guid)result.PaymentId,
                    paymentStatus = (string)result.PaymentStatus,
                    paymentDirection = resolvedDirection,
                    orderPaymentStatus = orderPayStatus,
                    orderStatus = autoIssuedPos ? "SHIPPED" : (string)result.OrderStatus,
                    paidAmount = (decimal)result.PaidAmount,
                    changeAmount = (decimal?)result.ChangeAmount,
                    autoIssuedPos,
                    autoIssuedCogs,
                    autoIssueWarning,
                    orderPaidEventEnqueued
                }, string.IsNullOrEmpty(autoIssueWarning)
                    ? "Ghi nhận thanh toán thành công."
                    : $"Ghi nhận thanh toán thành công (Cảnh báo xuất kho POS: {autoIssueWarning}).");
            }
            catch (SqlException ex)
            {
                if (TryMapSqlException(ex) is { } mapped) throw mapped;
                throw;
            }
        }

        private async Task<(bool AutoIssued, decimal AutoIssuedCogs, string? ErrorMessage)> TryAutoIssuePosOrderAsync(Guid orderId, string? actor)
        {
            if (_orderService == null) return (false, 0m, null);
            try
            {
                var (order, lines) = await _orderRepo.GetForShipAsync(orderId);
                if (order == null || lines.Count == 0) return (false, 0m, null);

                var orderDict = order as IDictionary<string, object>;
                string channel = orderDict != null && orderDict.TryGetValue("Channel", out var chVal) && chVal != null
                    ? chVal.ToString() ?? "" : "";
                if (!IsPosAutoIssueChannel(channel))
                {
                    return (false, 0m, null);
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
                        string? lineSerialNo = ExtractSerialNoFromPricingParameters(
                            d != null && d.TryGetValue("PricingParametersJson", out var ppVal) ? ppVal?.ToString() : null);
                        unshippedLines.Add(new ShipOrderLineRequest
                        {
                            OrderLineId = (Guid)ln.OrderLineId,
                            ShipQty = rem,
                            SerialNo = lineSerialNo
                        });
                    }
                }

                if (unshippedLines.Count == 0) return (false, 0m, null);

                string whRef = orderDict != null && orderDict.TryGetValue("WarehouseRef", out var wVal) && wVal != null
                    ? wVal.ToString() ?? "HCM-MAIN" : "HCM-MAIN";

                var shipResult = await _orderService.ShipAsync(orderId, new ShipOrderRequest
                {
                    WarehouseRef = whRef,
                    CarrierCode = "SELF_PICKUP",
                    Actor = string.IsNullOrWhiteSpace(actor) ? "pos-auto-issue" : actor,
                    Lines = unshippedLines
                }, emitAccountingShippedEvent: false);

                decimal issuedCogs = 0m;
                var totalCogsProp = shipResult?.GetType().GetProperty("totalCogs")?.GetValue(shipResult);
                if (totalCogsProp != null) issuedCogs = Convert.ToDecimal(totalCogsProp);

                return (true, issuedCogs, null);
            }
            catch (Exception ex)
            {
                // DEF-V7-003: Không nuốt im lỗi Auto-Issue POS — ghi log Error và enqueue cảnh báo bù trừ vào Outbox
                _logger?.LogError(ex, "POS Auto-Issue thất bại cho đơn hàng {OrderId}: {Message}", orderId, ex.Message);
                try
                {
                    var evtId = Guid.NewGuid();
                    var payload = JsonSerializer.Serialize(new
                    {
                        messageId = evtId,
                        orderId,
                        actor,
                        error = ex.Message,
                        occurredAtUtc = DateTime.UtcNow
                    });
                    await _orderRepo.EnqueueOutboxEventAsync(evtId, "SalesOrder", orderId, "PosAutoIssueFailed", payload);
                }
                catch (Exception outboxEx)
                {
                    _logger?.LogError(outboxEx, "Không thể ghi Outbox PosAutoIssueFailed cho đơn {OrderId}", orderId);
                }
                return (false, 0m, ex.Message);
            }
        }

        /// <summary>
        /// DEF-V17-006 (VAS 14): Quyết định rạch ròi loại sự kiện hạch toán kế toán để TUYỆT ĐỐI không ghi trùng 200% Tiền & Doanh thu:
        /// - Trước giao hàng (không Auto-Issue POS và trạng thái chưa SHIPPED/COMPLETED) => chỉ phát "AdvancePaymentReceived" (Nợ 111/112 · Có 1311).
        ///   Doanh thu 511/3331 sẽ được kết chuyển khi xuất giao hàng (OrderShipped: Nợ 1311 / Có 511 + Có 3331).
        /// - Đã giao hàng hoặc POS giao ngay => phát "OrderPaid" (Nợ 111/112 / Có 511 + Có 3331).
        /// </summary>
        public static string ResolveVas14AccountingEventName(bool autoIssuedPos, string? orderStatus)
        {
            var isPreDeliveryAdvance = !autoIssuedPos
                && !string.Equals(orderStatus, "SHIPPED", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(orderStatus, "COMPLETED", StringComparison.OrdinalIgnoreCase);
            return isPreDeliveryAdvance ? "AdvancePaymentReceived" : "OrderPaid";
        }

        private async Task<bool> EnqueueRealOrderPaidEventAsync(
            Guid orderId,
            decimal paidAmount,
            decimal fallbackGrandTotal,
            string? paymentMethod,
            string? fallbackCustomer,
            bool autoIssuedPos,
            decimal autoIssuedCogs = 0m)
        {
            try
            {
                var detail = await _orderRepo.GetDetailByIdAsync(orderId);
                string orderNo = orderId.ToString();
                Guid orgId = Guid.Empty;
                string? customerRef = fallbackCustomer;
                decimal grandTotal = fallbackGrandTotal;
                decimal taxAmount = 0m;

                Guid? ecoId = null;
                string? orderStatusVal = null;
                if (detail != null)
                {
                    var orderProp = detail.GetType().GetProperty("order")?.GetValue(detail) as IDictionary<string, object>;
                    if (orderProp != null)
                    {
                        if (orderProp.TryGetValue("OrderNo", out var oNo) && oNo != null) orderNo = oNo.ToString() ?? orderNo;
                        if (orderProp.TryGetValue("OrganizationId", out var oOrg) && oOrg is Guid gOrg) orgId = gOrg;
                        if (orderProp.TryGetValue("EcosystemId", out var oEco) && oEco is Guid gEco && gEco != Guid.Empty) ecoId = gEco;
                        if (orderProp.TryGetValue("OrderStatus", out var oSt) && oSt != null) orderStatusVal = oSt.ToString();
                        if (orderProp.TryGetValue("CustomerRef", out var oCust) && oCust != null && !string.IsNullOrWhiteSpace(oCust.ToString()))
                            customerRef = oCust.ToString();
                        if (orderProp.TryGetValue("GrandTotal", out var oGt) && oGt != null) grandTotal = Convert.ToDecimal(oGt);
                        if (orderProp.TryGetValue("TaxAmount", out var oTax) && oTax != null) taxAmount = Convert.ToDecimal(oTax);
                    }
                }

                // DEF-V7-004: Tuyệt đối chỉ gộp COGS vào OrderPaid khi chính phiên thanh toán này vừa Auto-Issue POS
                var (includeCogs, cogsAmount) = ComputeOrderPaidCogsPolicy(autoIssuedPos, autoIssuedCogs);

                // DEF-V17-006 (VAS 14): Tách luồng rạch ròi — KHÔNG phát đồng thời cả AdvancePaymentReceived lẫn OrderPaid!
                var accountingEventName = ResolveVas14AccountingEventName(autoIssuedPos, orderStatusVal);
                if (string.Equals(accountingEventName, "AdvancePaymentReceived", StringComparison.Ordinal))
                {
                    if (paidAmount > 0m)
                    {
                        var advEvtId = Guid.NewGuid();
                        var advPayload = JsonSerializer.Serialize(new
                        {
                            messageId = advEvtId,
                            organizationId = orgId,
                            orderNo,
                            paidAmount,
                            grandTotal,
                            taxAmount,
                            customerIdentityRef = customerRef,
                            paymentMethod = string.IsNullOrWhiteSpace(paymentMethod) ? "BANK_TRANSFER" : paymentMethod
                        });
                        await _orderRepo.EnqueueOutboxEventAsync(advEvtId, "SalesOrder", orderId, "AdvancePaymentReceived", advPayload);
                    }
                    return true;
                }

                var evtId = Guid.NewGuid();
                var payload = JsonSerializer.Serialize(new
                {
                    messageId = evtId,
                    orderNo,
                    organizationId = orgId,
                    organizationCode = "STORE",
                    ecosystemId = ecoId ?? Guid.Parse("79000000-0000-0000-0000-000000000001"),
                    customerIdentityRef = customerRef,
                    customerName = customerRef,
                    grandTotal,
                    paidAmount,
                    taxAmount,
                    cogsAmount,
                    includeCogs,
                    paymentMethod = string.IsNullOrWhiteSpace(paymentMethod) ? "BANK_TRANSFER" : paymentMethod
                });
                await _orderRepo.EnqueueOutboxEventAsync(evtId, "SalesOrder", orderId, "OrderPaid", payload);
                return true;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Không thể enqueue sự kiện OrderPaid cho đơn {OrderId}", orderId);
                return false;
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
                ?? Environment.GetEnvironmentVariable("ERP_WEBHOOK_HMAC_SECRET");

            if (string.IsNullOrWhiteSpace(hmacSecret))
            {
                var envName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production";
                if (!string.Equals(envName, "Development", StringComparison.OrdinalIgnoreCase))
                    throw new UnauthorizedException("Webhook HMAC secret chưa được cấu hình (Webhook:SecretKey / ERP_WEBHOOK_HMAC_SECRET).");

                hmacSecret = Convert.ToHexString(
                    System.Security.Cryptography.SHA256.HashData(
                        System.Text.Encoding.UTF8.GetBytes($"{Environment.MachineName}|webhook-hmac|erp-elite-local-dev-only")));
            }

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

                // DEF-V10-001: Không đẩy OrderPaid nếu webhook bị từ chối do đơn đang PENDING_CONFIRMATION hoặc FAILED
                if (string.Equals(processedStatus, "REJECTED_PENDING_CONFIRMATION", StringComparison.OrdinalIgnoreCase))
                {
                    throw new ConflictException(
                        $"Đơn hàng {request.OrderNo} đang ở trạng thái chờ xác nhận (PENDING_CONFIRMATION). Webhook thanh toán đã được ghi log đối soát và tạm từ chối hạch toán.");
                }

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
                    catch (Exception ex)
                    {
                        _logger?.LogError(ex, "Không thể tra cứu hoặc enqueue OrderPaid cho Webhook đơn {OrderNo}", request.OrderNo);
                    }
                }

                return (new { processedStatus, request.OrderNo }, "Xử lý Webhook IPN thành công.");
            }
            catch (SqlException ex)
            {
                if (TryMapSqlException(ex) is { } mapped) throw mapped;
                throw;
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
