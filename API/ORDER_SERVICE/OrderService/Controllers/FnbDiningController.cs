using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderService.Models;
using OrderService.Services;

namespace OrderService.Controllers
{
    /// <summary>
    /// HTTP Adapter mỏng (chuẩn 4 tầng Rules.md) cho V15.0 F&B FloorPlan, OpenTab, Split/Merge, KDS & Public QR Menu.
    /// </summary>
    [ApiController]
    public class FnbDiningController : ControllerBase
    {
        private readonly FnbDiningAppService _service;
        private readonly TenantContext _tenant;

        public FnbDiningController(FnbDiningAppService service, TenantContext tenant)
        {
            _service = service;
            _tenant = tenant;
        }

        private Guid RequireOrganizationId()
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                throw new ERP.BuildingBlocks.Exceptions.BusinessException("Thiếu ngữ cảnh OrganizationId hợp lệ.");
            return _tenant.OrganizationId.Value;
        }

        // === FLOOR PLAN & TABLE MANAGEMENT ===
        [HttpGet("api/fnb/floor-status")]
        [Authorize(Policy = "order.orders.view")]
        [RequireFeature("MODULE_FNB_TABLE_KDS")]
        public async Task<IActionResult> GetFloorStatus([FromQuery] string? branchCode = null)
        {
            var data = await _service.GetFloorStatusAsync(RequireOrganizationId(), branchCode);
            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpPost("api/fnb/zones")]
        [Authorize(Policy = "order.orders.create")]
        [RequireFeature("MODULE_FNB_TABLE_KDS")]
        public async Task<IActionResult> UpsertZone([FromBody] UpsertDiningZoneRequest req)
        {
            var saved = await _service.UpsertZoneAsync(RequireOrganizationId(), req);
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã lưu khu vực bàn."));
        }

        [HttpPost("api/fnb/tables")]
        [Authorize(Policy = "order.orders.create")]
        [RequireFeature("MODULE_FNB_TABLE_KDS")]
        public async Task<IActionResult> UpsertTable([FromBody] UpsertDiningTableRequest req)
        {
            var saved = await _service.UpsertTableAsync(RequireOrganizationId(), req);
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã lưu bàn phục vụ và sinh mã QR bàn."));
        }

        // === OPEN TAB, ROUNDS, VOID, TRANSFER, MERGE, SPLIT BILL, PRE-CHECK, CHECKOUT ===
        [HttpPost("api/fnb/tables/{tableId:guid}/open-tab")]
        [Authorize(Policy = "order.orders.create")]
        [RequireFeature("MODULE_FNB_TABLE_KDS")]
        public async Task<IActionResult> OpenTab(Guid tableId, [FromBody] OpenTabRequest req)
        {
            var tab = await _service.OpenTabAsync(RequireOrganizationId(), tableId, req, User.Identity?.Name ?? "waiter");
            return Ok(ApiResponse<object>.Ok(tab ?? new { }, "Đã mở bàn thành công."));
        }

        [HttpPost("api/fnb/orders/{orderId:guid}/rounds")]
        [Authorize(Policy = "order.orders.create")]
        [RequireFeature("MODULE_FNB_TABLE_KDS")]
        public async Task<IActionResult> AddRound(Guid orderId, [FromBody] AddRoundRequest req)
        {
            var res = await _service.AddRoundAsync(RequireOrganizationId(), orderId, req, User.Identity?.Name ?? "waiter");
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã thêm đợt món và đẩy phiếu báo xuống Bếp/Bar (KDS)."));
        }

        [HttpPost("api/fnb/orders/{orderId:guid}/lines/{lineId:guid}/void")]
        [Authorize(Policy = "order.orders.cancel")]
        [RequireFeature("MODULE_FNB_TABLE_KDS")]
        public async Task<IActionResult> VoidLine(Guid orderId, Guid lineId, [FromBody] VoidFnbLineRequest req)
        {
            var res = await _service.VoidLineAsync(RequireOrganizationId(), orderId, lineId, req, User.Identity?.Name ?? "manager");
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã hủy món theo lý do duyệt."));
        }

        [HttpPost("api/fnb/tables/transfer")]
        [Authorize(Policy = "order.orders.create")]
        [RequireFeature("MODULE_FNB_TABLE_KDS")]
        public async Task<IActionResult> TransferTable([FromBody] TablePairRequest req)
        {
            var res = await _service.TransferTableAsync(RequireOrganizationId(), req);
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã chuyển bàn thành công."));
        }

        [HttpPost("api/fnb/tables/merge")]
        [Authorize(Policy = "order.orders.create")]
        [RequireFeature("MODULE_FNB_TABLE_KDS")]
        public async Task<IActionResult> MergeTables([FromBody] TablePairRequest req)
        {
            var res = await _service.MergeTablesAsync(RequireOrganizationId(), req);
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã gộp bàn thành công."));
        }

        [HttpPost("api/fnb/orders/{orderId:guid}/split-bill")]
        [Authorize(Policy = "order.orders.create")]
        [RequireFeature("MODULE_FNB_TABLE_KDS")]
        public async Task<IActionResult> SplitBill(Guid orderId, [FromBody] SplitBillRequest req)
        {
            var res = await _service.SplitBillAsync(RequireOrganizationId(), orderId, req, User.Identity?.Name ?? "cashier");
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã tách bill phụ thành công."));
        }

        [HttpPost("api/fnb/orders/{orderId:guid}/pre-check")]
        [Authorize(Policy = "order.orders.view")]
        [RequireFeature("MODULE_FNB_TABLE_KDS")]
        public async Task<IActionResult> PreCheckBill(Guid orderId)
        {
            var res = await _service.PreCheckBillAsync(RequireOrganizationId(), orderId);
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã ghi nhận in Tạm tính."));
        }

        [HttpPost("api/fnb/orders/{orderId:guid}/checkout")]
        [Authorize(Policy = "order.orders.create")]
        [RequireFeature("MODULE_FNB_TABLE_KDS")]
        public async Task<IActionResult> CheckoutAndClose(Guid orderId, [FromBody] FnbCheckoutRequest req)
        {
            var res = await _service.CheckoutAndCloseAsync(RequireOrganizationId(), orderId, req, User.Identity?.Name ?? "cashier");
            return Ok(ApiResponse<object>.Ok(res, "Đã thanh toán, hạch toán sổ cái và kích hoạt trừ kho NVL theo định mức."));
        }

        // === KDS (KITCHEN DISPLAY SYSTEM) ===
        [HttpGet("api/kds/tickets")]
        [Authorize(Policy = "order.orders.view")]
        [RequireFeature("MODULE_FNB_TABLE_KDS")]
        public async Task<IActionResult> GetActiveKdsTickets([FromQuery] string? station = null)
        {
            var data = await _service.GetActiveKdsTicketsAsync(RequireOrganizationId(), station);
            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpPatch("api/kds/tickets/{ticketId:guid}/status")]
        [Authorize(Policy = "order.orders.create")]
        [RequireFeature("MODULE_FNB_TABLE_KDS")]
        public async Task<IActionResult> UpdateKdsTicketStatus(Guid ticketId, [FromBody] UpdateKdsStatusRequest req)
        {
            var updated = await _service.UpdateKdsTicketStatusAsync(RequireOrganizationId(), ticketId, req);
            return Ok(ApiResponse<object>.Ok(updated ?? new { }, "Đã cập nhật trạng thái phiếu bếp KDS."));
        }

        // === PUBLIC QR MENU AT TABLE (Anonymous Guest Self-Order locked by 128-bit QrToken & Server Catalog Pricing) ===
        [HttpGet("api/public/qr-menu/{qrToken}")]
        [AllowAnonymous]
        public async Task<IActionResult> ResolveQrTable(string qrToken)
        {
            var table = await _service.ResolveQrTableAsync(qrToken);
            if (table == null)
                return NotFound(ApiResponse<object>.Fail("Mã QR bàn không hợp lệ hoặc bàn đã ngừng phục vụ.", ErrorCodes.NotFound));

            return Ok(ApiResponse<object>.Ok(table));
        }

        [HttpPost("api/public/qr-menu/{qrToken}/orders")]
        [AllowAnonymous]
        public async Task<IActionResult> SubmitQrTableOrder(string qrToken, [FromBody] AddRoundRequest req)
        {
            var res = await _service.SubmitQrTableOrderAsync(qrToken, req);
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã gửi món xuống Bếp/Bar thành công! Chúc quý khách ngon miệng."));
        }
    }
}
