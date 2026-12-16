using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Integrations;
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
        public string OrderNo { get; set; } = string.Empty;
        public decimal AmountVnd { get; set; }
        public string ReturnUrl { get; set; } = "http://localhost:5173/account";
        public string? OrderInfo { get; set; }
    }

    [ApiController]
    [Route("api/[controller]")]
    public class PaymentsController : ControllerBase
    {
        private readonly PaymentAppService _service;
        private readonly IConfiguration _config;

        public PaymentsController(PaymentAppService service, IConfiguration config)
        {
            _service = service;
            _config = config;
        }

        /// <summary>
        /// V18.0 (GAP-P07): Khởi tạo đường dẫn thanh toán cổng VNPay / MoMo / VietQR (đọc khóa từ Env/User Secrets).
        /// </summary>
        [HttpPost("gateway/create-url")]
        [Authorize]
        public IActionResult CreateGatewayUrl([FromBody] CreateGatewayUrlRequest req)
        {
            var provider = (req.Provider ?? "VNPAY").Trim().ToUpperInvariant();
            var isSandbox = !bool.TryParse(_config["PaymentGateway:LiveMode"], out var live) || !live;
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1";
            var initReq = new PaymentCheckoutInitRequest(provider, req.OrderNo, req.AmountVnd, req.ReturnUrl, ip, req.OrderInfo ?? $"Thanh toan {req.OrderNo}");

            PaymentCheckoutInitResult result = provider switch
            {
                "MOMO" => new MoMoConnector().CreatePaymentRequest(
                    initReq,
                    _config["PaymentGateway:MoMo:PartnerCode"] ?? "MOMO_SANDBOX",
                    _config["PaymentGateway:MoMo:SecretKey"] ?? "SANDBOX_SECRET",
                    isSandbox),
                "VIETQR" => VietQrWebhookReconciler.CreateVietQrRequest(
                    initReq,
                    _config["PaymentGateway:VietQR:BankBin"] ?? "970436",
                    _config["PaymentGateway:VietQR:AccountNo"] ?? "0011001932418",
                    _config["PaymentGateway:VietQR:AccountName"] ?? "ERP ELITE",
                    isSandbox),
                _ => new VnPayConnector().CreatePaymentRequest(
                    initReq,
                    _config["PaymentGateway:VnPay:TmnCode"] ?? "VNPAY_SANDBOX",
                    _config["PaymentGateway:VnPay:HashSecret"] ?? "SANDBOX_SECRET",
                    isSandbox)
            };

            return Ok(ApiResponse<PaymentCheckoutInitResult>.Ok(result, $"Đã tạo liên kết thanh toán {provider}."));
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
