using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderService.Models;
using OrderService.Services;

namespace OrderService.Controllers
{
    [ApiController]
    [Route("api/orders")]
    public class TradingGridController : ControllerBase
    {
        private readonly TradingGridAppService _service;
        private readonly TenantContext _tenant;

        public TradingGridController(TradingGridAppService service, TenantContext tenant)
        {
            _service = service;
            _tenant = tenant;
        }

        /// <summary>
        /// Tạo & Quyết toán phiếu Mua Bán Dạng Lưới 2 chiều (Bán ra + Thu đổi + Đa nguồn tiền + Đổi điểm + Công nợ AR).
        /// </summary>
        [HttpPost("trading-settle")]
        [Authorize(Policy = "order.orders.create")]
        [RequireFeature("MODULE_POS_TRADING_GRID")]
        public async Task<IActionResult> SettleTradingOrder([FromBody] TradingSettleRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu ngữ cảnh OrganizationId hợp lệ.", ErrorCodes.ValidationError));

            var actor = User.Identity?.Name ?? "pos_staff";
            var res = await _service.SettleTradingOrderAsync(_tenant.OrganizationId.Value, req, actor);
            return Ok(ApiResponse<object>.Ok(res, "Đã lưu và quyết toán phiếu giao dịch dạng lưới thành công."));
        }

        /// <summary>
        /// Danh sách nhanh các phiếu giao dịch dạng lưới gần nhất (cho Drawer F10 Danh sách).
        /// </summary>
        [HttpGet("trading-recent")]
        [Authorize(Policy = "order.orders.view")]
        public async Task<IActionResult> GetRecentTradingOrders([FromQuery] int top = 50)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));

            var rows = await _service.GetRecentTradingOrdersAsync(_tenant.OrganizationId.Value, top);
            return Ok(ApiResponse<object>.Ok(rows));
        }
    }
}
