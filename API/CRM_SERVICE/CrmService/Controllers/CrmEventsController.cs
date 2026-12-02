using CrmService.Models;
using CrmService.Services;
using ERP.BuildingBlocks.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CrmService.Controllers
{
    /// <summary>
    /// V5.1 Idempotent Event Consumers (msg.InboxMessages):
    /// Nhận sự kiện OrderPaid / OrderReturned từ OutboxRelayWorker hoặc RabbitMQ Bridge
    /// để tự động tích điểm, mở công nợ B2B hoặc thu hồi điểm (Loyalty Clawback).
    /// </summary>
    [ApiController]
    [Route("api/events")]
    public class CrmEventsController : ControllerBase
    {
        private readonly CrmAppService _service;

        public CrmEventsController(CrmAppService service) => _service = service;

        [HttpPost("order-paid")]
        [Authorize(Policy = "internal.system")]
        public async Task<IActionResult> HandleOrderPaid([FromBody] OrderPaidEventRequest request)
        {
            var result = await _service.HandleOrderPaidEventAsync(request);
            return Ok(ApiResponse<object>.Ok(result, "Đã xử lý sự kiện OrderPaid (Idempotent Inbox)."));
        }

        [HttpPost("order-returned")]
        [Authorize(Policy = "internal.system")]
        public async Task<IActionResult> HandleOrderReturned([FromBody] OrderReturnedEventRequest request)
        {
            var result = await _service.HandleOrderReturnedEventAsync(request);
            return Ok(ApiResponse<object>.Ok(result, "Đã xử lý sự kiện OrderReturned & Loyalty Clawback (Idempotent Inbox)."));
        }
    }
}
