using ERP.BuildingBlocks.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderService.Models;
using OrderService.Services;

namespace OrderService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PaymentsController : ControllerBase
    {
        private readonly PaymentAppService _service;

        public PaymentsController(PaymentAppService service)
        {
            _service = service;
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
