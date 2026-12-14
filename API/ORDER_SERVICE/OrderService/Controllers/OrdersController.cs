using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderService.Models;
using OrderService.Services;

namespace OrderService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private readonly OrderAppService _service;
        private readonly TenantContext _tenant;
        private readonly CurrentUserContext _current;

        public OrdersController(OrderAppService service, TenantContext tenant, CurrentUserContext current)
        {
            _service = service;
            _tenant = tenant;
            _current = current;
        }

        [HttpGet]
        [Authorize(Policy = "order.orders.view")]
        public async Task<IActionResult> GetAll([FromQuery] Guid? organizationId = null, [FromQuery] int top = 100)
        {
            var effectiveOrg = _tenant.OrganizationId ?? organizationId;
            var orders = await _service.GetAllAsync(effectiveOrg, top);
            return Ok(ApiResponse<IEnumerable<dynamic>>.Ok(orders, "Lấy danh sách đơn hàng thành công."));
        }

        /// <summary>
        /// Phân trang đơn hàng hỗ trợ cả Offset Pagination và Keyset Cursor Pagination (cursorCreatedAtUtc + cursorOrderId)
        /// </summary>
        [HttpGet("paged")]
        [Authorize(Policy = "order.orders.view")]
        public async Task<IActionResult> GetPaged(
            [FromQuery] Guid? organizationId = null,
            [FromQuery] string? search = null,
            [FromQuery] string? orderStatus = null,
            [FromQuery] string? channel = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] DateTime? cursorCreatedAtUtc = null,
            [FromQuery] Guid? cursorOrderId = null)
        {
            var paged = await _service.GetPagedAsync(_tenant.OrganizationId ?? organizationId, search, orderStatus, channel, page, pageSize, cursorCreatedAtUtc, cursorOrderId);
            return Ok(ApiResponse<OrderPagedResult>.Ok(paged, "Lấy danh sách đơn hàng phân trang thành công."));
        }

        /// <summary>
        /// Customer Self-Service (ERP-SPEC-004): Danh sách đơn hàng thật của chính khách đang đăng nhập (Fail-Closed, Zero-IDOR).
        /// </summary>
        [HttpGet("my-orders")]
        [Authorize]
        public async Task<IActionResult> GetMyOrders([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty || string.IsNullOrWhiteSpace(_current.Username))
                return Forbid();

            var paged = await _service.GetMyOrdersPagedAsync(_tenant.OrganizationId.Value, _current.Username, page, pageSize);
            return Ok(ApiResponse<PagedResult<dynamic>>.Ok(paged, "Lấy danh sách đơn hàng của bạn thành công."));
        }

        /// <summary>
        /// Customer Self-Service (ERP-SPEC-004): Chi tiết 1 đơn hàng của chính khách (chặn IDOR — trả 404 nếu không thuộc sở hữu).
        /// </summary>
        [HttpGet("my-orders/{orderId:guid}")]
        [Authorize]
        public async Task<IActionResult> GetMyOrderById(Guid orderId)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty || string.IsNullOrWhiteSpace(_current.Username))
                return Forbid();

            var detail = await _service.GetMyOrderByIdAsync(orderId, _tenant.OrganizationId.Value, _current.Username);
            return Ok(ApiResponse<object>.Ok(detail, "Lấy chi tiết đơn hàng thành công."));
        }

        /// <summary>
        /// Customer Self-Service (ERP-SPEC-004): Khách tự hủy yêu cầu đặt hàng khi đơn vẫn đang ở trạng thái PENDING_CONFIRMATION.
        /// </summary>
        [HttpPost("my-orders/{orderId:guid}/cancel")]
        [Authorize]
        public async Task<IActionResult> CancelMyOrder(Guid orderId, [FromBody] CancelOrderRequest? request = null)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty || string.IsNullOrWhiteSpace(_current.Username))
                return Forbid();

            var data = await _service.CancelMyOrderAsync(orderId, _tenant.OrganizationId.Value, _current.Username, request?.Reason);
            return Ok(ApiResponse<object>.Ok(data, "Đã hủy yêu cầu đặt hàng thành công."));
        }

        [HttpGet("{orderId:guid}")]
        [Authorize(Policy = "order.orders.view")]
        public async Task<IActionResult> GetById(Guid orderId)
        {
            var detail = await _service.GetByIdAsync(orderId);
            if (!IsOrderWithinCurrentTenant(detail))
                return Forbid();
            return Ok(ApiResponse<object>.Ok(detail, "Lấy chi tiết đơn hàng V2 thành công."));
        }

        private bool IsOrderWithinCurrentTenant(object? detail)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty || detail == null)
                return true;
            var prop = detail.GetType().GetProperty("order");
            var header = prop?.GetValue(detail) as IDictionary<string, object>;
            if (header != null && header.TryGetValue("OrganizationId", out var orgVal) && orgVal is Guid orderOrgId && orderOrgId != Guid.Empty)
                return orderOrgId == _tenant.OrganizationId.Value;
            return true;
        }

        private async Task<bool> EnsureOrderWithinCurrentTenantAsync(Guid orderId)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty || _current.IsSystem)
                return true;
            var detail = await _service.GetByIdAsync(orderId);
            return IsOrderWithinCurrentTenant(detail);
        }

        /// <summary>
        /// Tạo đơn hàng V2: hỗ trợ cả Staff POS (yêu cầu quyền order.orders.create) và Khách hàng Storefront đã đăng nhập.
        /// </summary>
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Create([FromBody] CreateOrderRequest request)
        {
            if (string.Equals(_current.AccountType, "STAFF", StringComparison.OrdinalIgnoreCase)
                && !_current.HasPermission("order.orders.create"))
            {
                return Forbid();
            }

            // Ép buộc OrganizationId & kiểm soát phạm vi Chi nhánh từ CatalogScopeGuard
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, request.OrganizationId == Guid.Empty ? null : request.OrganizationId, request.BranchCode,
                requireOrganization: true, moduleCode: "ORDER");
            request.OrganizationId = scope.OrganizationId;
            request.BranchCode = scope.BranchCode;

            // Khách hàng Storefront không được mạo danh CustomerRef người khác, không được giả mạo kênh POS để khóa kho, và không tự bơm chiết khấu âm
            if (_current.IsCustomer)
            {
                if (!string.IsNullOrWhiteSpace(_current.Username))
                    request.CustomerRef = _current.Username;
                request.Channel = "WEB";
                if (request.OrderDiscountAmount < 0)
                    return BadRequest(ApiResponse<object>.Fail("Chiết khấu đơn hàng không hợp lệ.", ErrorCodes.ValidationError));
            }

            var hasBelowCostOverride = _current.HasPermission("pricing.below_cost.override")
                || _current.Roles.Any(r => string.Equals(r, "ADMIN", StringComparison.OrdinalIgnoreCase) || string.Equals(r, "ORG_ADMIN", StringComparison.OrdinalIgnoreCase));
            var canViewCost = _current.HasPermission("pricing.cost.view") || hasBelowCostOverride;

            var clientIp = Request.Headers["CF-Connecting-IP"].FirstOrDefault()
                ?? Request.Headers["X-Forwarded-For"].FirstOrDefault()?.Split(',')[0].Trim()
                ?? HttpContext.Connection.RemoteIpAddress?.ToString();
            var deviceFp = Request.Headers["X-Device-Id"].FirstOrDefault()
                ?? Request.Headers.UserAgent.FirstOrDefault();

            var (data, message) = await _service.CreateAsync(
                request, hasBelowCostOverride, canViewCost,
                isCustomerRequest: _current.IsCustomer,
                clientIp: clientIp,
                deviceFingerprint: deviceFp);
            return Ok(ApiResponse<object>.Ok(data, message));
        }

        /// <summary>
        /// Admin Xác nhận đơn Web (PENDING_CONFIRMATION -> CONFIRMED) kèm Saga giữ chỗ tồn kho tại kho đã chọn.
        /// </summary>
        [HttpPost("{orderId:guid}/confirm")]
        [Authorize(Policy = "order.orders.update")]
        public async Task<IActionResult> Confirm(Guid orderId, [FromBody] ConfirmOrderRequest request)
        {
            if (!await EnsureOrderWithinCurrentTenantAsync(orderId)) return Forbid();
            var actor = !string.IsNullOrWhiteSpace(_current.Username) ? _current.Username : (request.Actor ?? "admin");
            var data = await _service.ConfirmAsync(orderId, request, actor);
            return Ok(ApiResponse<object>.Ok(data, "Xác nhận đơn hàng và giữ chỗ tồn kho thành công."));
        }

        /// <summary>
        /// Admin Chốt hoàn tất đơn hàng (SHIPPED -> COMPLETED, hoặc đơn CONFIRMED đã thanh toán đủ).
        /// </summary>
        [HttpPost("{orderId:guid}/complete")]
        [Authorize(Policy = "order.orders.update")]
        public async Task<IActionResult> Complete(Guid orderId, [FromBody] CompleteOrderRequest? request = null)
        {
            if (!await EnsureOrderWithinCurrentTenantAsync(orderId)) return Forbid();
            var actor = !string.IsNullOrWhiteSpace(_current.Username) ? _current.Username : (request?.Actor ?? "admin");
            var data = await _service.CompleteAsync(orderId, request ?? new CompleteOrderRequest(), actor);
            return Ok(ApiResponse<object>.Ok(data, "Hoàn tất đơn hàng thành công."));
        }

        /// <summary>
        /// Hủy đơn hàng có kiểm tra State Machine + Optimistic Lock (RowVersion) + Object-Level Tenant Check
        /// </summary>
        [HttpPost("{orderId:guid}/cancel")]
        [Authorize(Policy = "order.orders.cancel")]
        public async Task<IActionResult> Cancel(Guid orderId, [FromBody] CancelOrderRequest request)
        {
            if (!await EnsureOrderWithinCurrentTenantAsync(orderId)) return Forbid();
            var data = await _service.CancelAsync(orderId, request);
            return Ok(ApiResponse<object>.Ok(data, "Hủy đơn hàng và nhả tồn kho giữ chỗ thành công."));
        }

        /// <summary>
        /// Xuất giao hàng hỗ trợ Split Shipment (giao nhiều đợt / nhiều kho) + Object-Level Tenant Check
        /// </summary>
        [HttpPost("{orderId:guid}/ship")]
        [Authorize(Policy = "order.orders.update")]
        public async Task<IActionResult> Ship(Guid orderId, [FromBody] ShipOrderRequest request)
        {
            if (!await EnsureOrderWithinCurrentTenantAsync(orderId)) return Forbid();
            var data = await _service.ShipAsync(orderId, request);
            return Ok(ApiResponse<object>.Ok(data, "Xuất kho & tạo vận đơn thành công."));
        }

        /// <summary>
        /// Trả hàng theo từng dòng (Partial Line Return) + Object-Level Tenant Check
        /// </summary>
        [HttpPost("{orderId:guid}/returns")]
        [Authorize(Policy = "order.returns.manage")]
        public async Task<IActionResult> CreateReturn(Guid orderId, [FromBody] CreateReturnRequest request)
        {
            if (!await EnsureOrderWithinCurrentTenantAsync(orderId)) return Forbid();
            var data = await _service.CreateReturnAsync(orderId, request);
            return Ok(ApiResponse<object>.Ok(data, "Tạo phiếu trả hàng & nhập hoàn tồn kho thành công."));
        }

        [HttpGet("deliveries")]
        [Authorize(Policy = "order.orders.view")]
        public async Task<IActionResult> GetDeliveries([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            var paged = await _service.GetDeliveriesPagedAsync(_tenant.OrganizationId, page, pageSize);
            return Ok(ApiResponse<PagedResult<dynamic>>.Ok(paged, "Lấy danh sách phiếu giao hàng (DO) thành công."));
        }

        [HttpGet("invoices")]
        [Authorize(Policy = "order.orders.view")]
        public async Task<IActionResult> GetInvoices([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            var paged = await _service.GetInvoicesPagedAsync(_tenant.OrganizationId, page, pageSize);
            return Ok(ApiResponse<PagedResult<dynamic>>.Ok(paged, "Lấy danh sách hóa đơn GTGT thành công."));
        }

        [HttpPost("{orderId:guid}/invoice")]
        [Authorize(Policy = "order.orders.update")]
        public async Task<IActionResult> IssueInvoice(Guid orderId, [FromQuery] string? buyerTaxCode = null)
        {
            if (!await EnsureOrderWithinCurrentTenantAsync(orderId)) return Forbid();
            var data = await _service.IssueInvoiceForOrderAsync(orderId, buyerTaxCode);
            return Ok(ApiResponse<object>.Ok(data, "Phát hành hóa đơn điện tử GTGT thành công."));
        }

        [HttpGet("reports/sales")]
        [Authorize(Policy = "report.analytics.view")]
        public async Task<IActionResult> GetSalesReport([FromQuery] int days = 30)
        {
            var data = await _service.GetSalesReportAsync(_tenant.OrganizationId, days);
            return Ok(ApiResponse<object>.Ok(data, "Lấy báo cáo doanh thu & lãi gộp thành công."));
        }

        [HttpGet("reports/dashboard-overview")]
        [Authorize(Policy = "report.analytics.view")]
        public async Task<IActionResult> GetDashboardOverview(
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null,
            [FromQuery] string? warehouseRef = null,
            [FromQuery] string? channel = null)
        {
            var data = await _service.GetDashboardOverviewAsync(_tenant.OrganizationId, fromDate, toDate, warehouseRef, channel);
            return Ok(ApiResponse<object>.Ok(data, "Lấy tổng hợp điều hành doanh thu & biên lợi nhuận thành công."));
        }

        [HttpGet("reports/daily-closing")]
        [Authorize(Policy = "report.closing.view")]
        public async Task<IActionResult> GetDailyClosing([FromQuery] DateTime? date = null)
        {
            var data = await _service.GetDailyClosingReportAsync(_tenant.OrganizationId, date);
            return Ok(ApiResponse<object>.Ok(data, "Lấy báo cáo kết ca ngày thành công."));
        }
    }
}
