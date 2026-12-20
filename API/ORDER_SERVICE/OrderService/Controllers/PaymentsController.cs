using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Integrations;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderService.Integrations;
using OrderService.Models;
using OrderService.Services;

namespace OrderService.Controllers
{
    public sealed class CreateGatewayUrlRequest
    {
        public string Provider { get; set; } = "VNPAY"; // VNPAY | MOMO | VIETQR
        public Guid OrderId { get; set; }
        public string? OrderNo { get; set; }
        public decimal AmountVnd { get; set; } // Ignored server-side when OrderId is resolved (Zero Client Trust)
        public string ReturnUrl { get; set; } = "http://localhost:5173/account";
        public string? OrderInfo { get; set; }
    }

    [ApiController]
    [Route("api/[controller]")]
    public class PaymentsController : ControllerBase
    {
        private readonly PaymentAppService _service;
        private readonly IConfiguration _config;
        private readonly TenantContext _tenant;
        private readonly IWebHostEnvironment _env;

        public PaymentsController(
            PaymentAppService service,
            IConfiguration config,
            TenantContext tenant,
            IWebHostEnvironment env)
        {
            _service = service;
            _config = config;
            _tenant = tenant;
            _env = env;
        }

        /// <summary>
        /// V18.0 (GAP-P07) & DEF-V20-004: Khởi tạo đường dẫn thanh toán cổng VNPay / MoMo / VietQR.
        /// Zero-Client-Trust: Đọc OrderNo & RemainingAmount trực tiếp từ ord.SalesOrders theo OrganizationId,
        /// và Fail-Closed khi thiếu khóa bí mật trong môi trường Production / LiveMode.
        /// </summary>
        [HttpPost("gateway/create-url")]
        [Authorize]
        public async Task<IActionResult> CreateGatewayUrl([FromBody] CreateGatewayUrlRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu ngữ cảnh doanh nghiệp (OrganizationId)."));
            if (req.OrderId == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Bắt buộc cung cấp OrderId hợp lệ để khởi tạo thanh toán."));

            var orderSummary = await _service.GetAuthoritativeOrderSummaryAsync(_tenant.OrganizationId.Value, req.OrderId);
            if (orderSummary == null)
                return NotFound(ApiResponse<object>.Fail("Không tìm thấy đơn hàng thuộc doanh nghiệp hiện tại.", ErrorCodes.NotFound));

            string orderNo = (string)orderSummary.OrderNo;
            decimal remainingAmount = Convert.ToDecimal(orderSummary.RemainingAmount);
            if (remainingAmount <= 0m)
                return BadRequest(ApiResponse<object>.Fail($"Đơn hàng {orderNo} đã thanh toán đủ, không thể khởi tạo cổng thanh toán thêm."));

            var provider = (req.Provider ?? "VNPAY").Trim().ToUpperInvariant();
            var isLive = bool.TryParse(_config["PaymentGateway:LiveMode"], out var live) && live;
            var isSandbox = !isLive;
            var allowDevFallback = isSandbox && (_env.IsDevelopment() || _env.IsEnvironment("Testing"));

            string ResolveRequiredSecret(string configKey, string envKey)
            {
                var value = _config[configKey] ?? Environment.GetEnvironmentVariable(envKey);
                if (!string.IsNullOrWhiteSpace(value)) return value.Trim();
                if (!allowDevFallback)
                    throw new ServiceUnavailableException($"Thiếu cấu hình khóa bảo mật cổng thanh toán ({configKey}) ở chế độ Production/Live (Fail-Closed).");
                return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                    System.Text.Encoding.UTF8.GetBytes($"{Environment.MachineName}|{configKey}|dev-sandbox-only")));
            }

            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
            var initReq = new PaymentCheckoutInitRequest(provider, orderNo, remainingAmount, req.ReturnUrl, ip, req.OrderInfo ?? $"Thanh toan {orderNo}");

            PaymentCheckoutInitResult result = provider switch
            {
                "MOMO" => new MoMoConnector().CreatePaymentRequest(
                    initReq,
                    _config["PaymentGateway:MoMo:PartnerCode"] ?? (allowDevFallback ? "MOMO_SANDBOX" : throw new ServiceUnavailableException("Thiếu PaymentGateway:MoMo:PartnerCode.")),
                    ResolveRequiredSecret("PaymentGateway:MoMo:SecretKey", "ERP_MOMO_SECRET_KEY"),
                    isSandbox),
                "VIETQR" => VietQrWebhookReconciler.CreateVietQrRequest(
                    initReq,
                    _config["PaymentGateway:VietQR:BankBin"] ?? (allowDevFallback ? "970436" : throw new ServiceUnavailableException("Thiếu PaymentGateway:VietQR:BankBin.")),
                    _config["PaymentGateway:VietQR:AccountNo"] ?? (allowDevFallback ? "0011001932418" : throw new ServiceUnavailableException("Thiếu PaymentGateway:VietQR:AccountNo.")),
                    _config["PaymentGateway:VietQR:AccountName"] ?? "ERP ELITE",
                    isSandbox),
                _ => new VnPayConnector().CreatePaymentRequest(
                    initReq,
                    _config["PaymentGateway:VnPay:TmnCode"] ?? (allowDevFallback ? "VNPAY_SANDBOX" : throw new ServiceUnavailableException("Thiếu PaymentGateway:VnPay:TmnCode.")),
                    ResolveRequiredSecret("PaymentGateway:VnPay:HashSecret", "ERP_VNPAY_HASH_SECRET"),
                    isSandbox)
            };

            return Ok(ApiResponse<PaymentCheckoutInitResult>.Ok(result, $"Đã tạo liên kết thanh toán {provider} cho đơn {orderNo} ({remainingAmount:N0} VND)."));
        }

        [HttpPost("webhooks/{provider}")]
        [AllowAnonymous]
        public async Task<IActionResult> HandleProviderWebhook(string provider, [FromBody] PaymentWebhookRequest request)
        {
            request.ProviderName = provider.Trim().ToUpperInvariant();
            var sig = Request.Headers["X-Webhook-Signature"].FirstOrDefault();
            var ts = Request.Headers["X-Webhook-Timestamp"].FirstOrDefault();
            var (data, message) = await _service.HandleWebhookAsync(request, sig, ts);
            return Ok(ApiResponse<object>.Ok(data, message));
        }

        /// <summary>
        /// Ghi nhận thanh toán: hỗ trợ Split Payment (nhiều phương thức), Cash Tendered/Change, phát hiện Under/Overpayment & Idempotency chống Double Charge
        /// </summary>
        [HttpPost]
        [Authorize(Policy = "order.orders.update")]
        public async Task<IActionResult> RecordPayment([FromBody] RecordPaymentRequest request)
        {
            var (data, message) = await _service.RecordPaymentAsync(request);
            return Ok(ApiResponse<object>.Ok(data, message));
        }

        /// <summary>
        /// Webhook IPN từ cổng thanh toán (VNPay/MoMo/VietQR/Stripe): xác thực bằng chữ ký HMAC-SHA256
        /// </summary>
        [HttpPost("webhook")]
        [AllowAnonymous]
        public async Task<IActionResult> HandleWebhook([FromBody] PaymentWebhookRequest request)
        {
            var sig = Request.Headers["X-Webhook-Signature"].FirstOrDefault();
            var ts = Request.Headers["X-Webhook-Timestamp"].FirstOrDefault();
            var (data, message) = await _service.HandleWebhookAsync(request, sig, ts);
            return Ok(ApiResponse<object>.Ok(data, message));
        }

        /// <summary>
        /// Hoàn tiền một phần hoặc nhiều lần (Partial / Multi Refund): kiểm soát chặt tổng hoàn <= ActualReceivedAmount
        /// </summary>
        [HttpPost("{paymentId:guid}/refunds")]
        [Authorize(Policy = "order.orders.cancel")]
        public async Task<IActionResult> CreateRefund(Guid paymentId, [FromBody] CreateRefundRequest request)
        {
            var (data, message) = await _service.CreateRefundAsync(paymentId, request);
            return Ok(ApiResponse<object>.Ok(data, message));
        }
    }
}
