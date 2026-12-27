using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PurchaseService.Models;
using PurchaseService.Services;

namespace PurchaseService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SuppliersController : ControllerBase
    {
        private readonly PurchaseAppService _service;
        private readonly ThreeWayMatchingAppService _threeWay;
        private readonly TenantContext _tenant;

        public SuppliersController(PurchaseAppService service, ThreeWayMatchingAppService threeWay, TenantContext tenant)
        {
            _service = service;
            _threeWay = threeWay;
            _tenant = tenant;
        }

        [HttpGet("categories")]
        [Authorize(Policy = "purchase.suppliers.view")]
        public async Task<IActionResult> GetCategories([FromQuery] bool includeInactive = false)
        {
            var data = await _service.GetSupplierCategoriesAsync(includeInactive);
            return Ok(ApiResponse<IEnumerable<dynamic>>.Ok(data, "Lấy danh mục nhà cung cấp thành công."));
        }

        [HttpPost("categories")]
        [Authorize(Policy = "purchase.suppliers.manage")]
        public async Task<IActionResult> CreateCategory([FromBody] CreateSupplierCategoryRequest request)
        {
            var categoryId = await _service.CreateSupplierCategoryAsync(request);
            return Ok(ApiResponse<object>.Ok(new { categoryId }, "Tạo danh mục nhà cung cấp thành công."));
        }

        [HttpPut("categories/{categoryId:guid}")]
        [Authorize(Policy = "purchase.suppliers.manage")]
        public async Task<IActionResult> UpdateCategory(Guid categoryId, [FromBody] UpdateSupplierCategoryRequest request)
        {
            await _service.UpdateSupplierCategoryAsync(categoryId, request);
            return Ok(ApiResponse<object>.Ok(new { categoryId }, "Cập nhật danh mục nhà cung cấp thành công."));
        }

        [HttpGet]
        [Authorize(Policy = "purchase.suppliers.view")]
        public async Task<IActionResult> GetAll([FromQuery] string? search = null, [FromQuery] Guid? categoryId = null, [FromQuery] Guid? organizationId = null, [FromQuery] string? cooperationStatus = null)
        {
            // Vá P1-4: Ưu tiên tuyệt đối _tenant.OrganizationId từ JWT, chống giả mạo query ?organizationId=
            var data = await _service.GetSuppliersAsync(search, categoryId, _tenant.OrganizationId ?? organizationId, cooperationStatus);
            return Ok(ApiResponse<IEnumerable<dynamic>>.Ok(data, "Lấy danh sách nhà cung cấp thành công."));
        }

        [HttpPost]
        [Authorize(Policy = "purchase.suppliers.manage")]
        public async Task<IActionResult> Create([FromBody] CreateSupplierRequest request)
        {
            var (supplierId, supplierCode) = await _service.CreateSupplierAsync(request, _tenant.OrganizationId);
            return Ok(ApiResponse<object>.Ok(new { supplierId, supplierCode }, $"Tạo nhà cung cấp ({supplierCode}) thành công."));
        }

        [HttpPut("{supplierId:guid}")]
        [Authorize(Policy = "purchase.suppliers.manage")]
        public async Task<IActionResult> Update(Guid supplierId, [FromBody] UpdateSupplierRequest request)
        {
            await _service.UpdateSupplierAsync(supplierId, request);
            return Ok(ApiResponse<object>.Ok(new { supplierId }, "Cập nhật nhà cung cấp thành công."));
        }

        [HttpGet("debts")]
        [Authorize(Policy = "purchase.ap.view")]
        public async Task<IActionResult> GetDebts([FromQuery] string? status = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            var paged = await _service.GetSupplierDebtsPagedAsync(_tenant.OrganizationId, status, page, pageSize);
            return Ok(ApiResponse<PagedResult<dynamic>>.Ok(paged, "Lấy danh sách công nợ phải trả NCC (AP) thành công."));
        }

        [HttpPost("debts/{supplierDebtId:guid}/pay")]
        [Authorize(Policy = "purchase.ap.pay")]
        public async Task<IActionResult> PayDebt(Guid supplierDebtId, [FromBody] PaySupplierDebtRequest request)
        {
            var res = await _service.PaySupplierDebtAsync(supplierDebtId, request);
            return Ok(ApiResponse<object>.Ok(res, "Thanh toán công nợ phải trả NCC thành công."));
        }

        [HttpGet("vendor-invoices")]
        [Authorize(Policy = "purchase.ap.view")]
        public async Task<IActionResult> GetVendorInvoices([FromQuery] string? matchStatus = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 25)
        {
            var orgId = _tenant.OrganizationId ?? throw new UnauthorizedAccessException("Thiếu OrganizationId.");
            var paged = await _threeWay.GetVendorInvoicesPagedAsync(orgId, matchStatus, page, pageSize);
            return Ok(ApiResponse<PagedResult<dynamic>>.Ok(paged, "Lấy danh sách hóa đơn NCC (3-Way Matching) thành công."));
        }

        [HttpPost("vendor-invoices")]
        [Authorize(Policy = "purchase.orders.create")]
        public async Task<IActionResult> CreateVendorInvoice([FromBody] CreateVendorInvoiceRequest request)
        {
            var orgId = _tenant.OrganizationId ?? throw new UnauthorizedAccessException("Thiếu OrganizationId.");
            var res = await _threeWay.CreateAndMatchVendorInvoiceAsync(orgId, request, User.Identity?.Name ?? "buyer");
            return Ok(ApiResponse<object>.Ok(res, "Đã thực hiện đối chiếu 3 chiều PO - GRN - Hóa đơn NCC."));
        }

        [HttpPost("vendor-invoices/{vendorInvoiceId:guid}/approve-variance")]
        [Authorize(Policy = "purchase.ap.pay")]
        public async Task<IActionResult> ApproveVendorInvoiceVariance(Guid vendorInvoiceId, [FromBody] ApproveVendorInvoiceVarianceRequest? request)
        {
            var orgId = _tenant.OrganizationId ?? throw new UnauthorizedAccessException("Thiếu OrganizationId.");
            var res = await _threeWay.ApproveVarianceAsync(orgId, vendorInvoiceId, User.Identity?.Name ?? "manager", request?.ApprovalNote);
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã phê duyệt chênh lệch 3-Way Matching và mở công nợ AP."));
        }

        [HttpGet("reports/ap-aging")]
        [Authorize(Policy = "purchase.ap.view")]
        public async Task<IActionResult> GetApAging([FromQuery] DateTime? asOfDate = null)
        {
            var orgId = _tenant.OrganizationId ?? throw new UnauthorizedAccessException("Thiếu OrganizationId.");
            var rows = await _threeWay.GetApAgingReportAsync(orgId, asOfDate);
            return Ok(ApiResponse<object>.Ok(rows, "Lấy báo cáo tuổi nợ phải trả AP thành công."));
        }
    }

    [ApiController]
    [Route("api/[controller]")]
    public class PurchaseOrdersController : ControllerBase
    {
        private readonly PurchaseAppService _service;
        private readonly TenantContext _tenant;

        public PurchaseOrdersController(PurchaseAppService service, TenantContext tenant)
        {
            _service = service;
            _tenant = tenant;
        }

        [HttpGet]
        [Authorize(Policy = "purchase.orders.view")]
        public async Task<IActionResult> GetPaged(
            [FromQuery] string? search = null,
            [FromQuery] string? status = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 50)
        {
            var paged = await _service.GetPurchaseOrdersPagedAsync(search, status, page, pageSize);
            return Ok(ApiResponse<PagedResult<dynamic>>.Ok(paged, "Lấy danh sách đơn mua hàng (PO) thành công."));
        }

        [HttpPost]
        [Authorize(Policy = "purchase.orders.create")]
        public async Task<IActionResult> Create([FromBody] CreatePurchaseOrderRequest request)
        {
            var created = await _service.CreatePurchaseOrderAsync(request);
            return Ok(ApiResponse<object>.Ok(created, "Tạo đơn mua hàng (PO) thành công."));
        }

        [HttpGet("{poId:guid}")]
        [Authorize(Policy = "purchase.orders.view")]
        public async Task<IActionResult> GetById(Guid poId)
        {
            var detail = await _service.GetPurchaseOrderByIdAsync(poId);
            if (!IsPoWithinTenant(detail)) return Forbid();
            return Ok(ApiResponse<object>.Ok(detail, "Lấy chi tiết đơn mua hàng (PO) thành công."));
        }

        [HttpPatch("{poId:guid}/status")]
        [Authorize(Policy = "purchase.orders.approve")]
        public async Task<IActionResult> UpdateStatus(Guid poId, [FromBody] UpdatePoStatusRequest request)
        {
            var detail = await _service.GetPurchaseOrderByIdAsync(poId);
            if (!IsPoWithinTenant(detail)) return Forbid();
            await _service.UpdatePoStatusAsync(poId, request.PoStatus);
            return Ok(ApiResponse<object>.Ok(new { poId, status = request.PoStatus }, "Cập nhật trạng thái PO thành công."));
        }

        private bool IsPoWithinTenant(object? detail)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty || detail == null)
                return true;
            var prop = detail.GetType().GetProperty("po") ?? detail.GetType().GetProperty("header");
            var header = (prop?.GetValue(detail) ?? detail) as IDictionary<string, object>;
            if (header != null && header.TryGetValue("OrganizationId", out var oVal) && oVal is Guid poOrg && poOrg != Guid.Empty)
                return poOrg == _tenant.OrganizationId.Value;
            return true;
        }

        [HttpPost("record-receipt")]
        [Authorize(Policy = "purchase.orders.approve")]
        public async Task<IActionResult> RecordReceipt([FromBody] RecordPoReceiptRequest request)
        {
            var result = await _service.RecordPoReceiptAsync(request);
            return Ok(ApiResponse<object>.Ok(result, "Cập nhật số lượng đã nhập kho (GRN -> PO) thành công."));
        }
    }
}
