using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;
using InventoryService.Models;
using InventoryService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InventoryService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class InventoryBalanceController : ControllerBase
    {
        private readonly InventoryBalanceService _service;
        private readonly TenantContext _tenant;
        private readonly CurrentUserContext _current;

        public InventoryBalanceController(InventoryBalanceService service, TenantContext tenant, CurrentUserContext current)
        {
            _service = service;
            _tenant = tenant;
            _current = current;
        }

        [HttpGet]
        [Authorize(Policy = "inventory.stock.view")]
        public async Task<IActionResult> GetAll([FromQuery] Guid? organizationId = null)
        {
            var effectiveOrg = _tenant.OrganizationId ?? organizationId;
            var data = await _service.GetAllAsync(effectiveOrg);

            // Vá P1-2: Fail-Closed Data Scope mức WAREHOUSE trực tiếp tại Backend (nếu chưa gán kho -> trả rỗng, tuyệt đối không fail-open!)
            if (string.Equals(_current.GetModuleScope("INVENTORY"), "WAREHOUSE", StringComparison.OrdinalIgnoreCase))
            {
                if (_current.AllowedWarehouses.Count == 0)
                    return Ok(ApiResponse<IEnumerable<InventoryBalance>>.Ok(Array.Empty<InventoryBalance>(), "Tài khoản chưa được phân công kho hàng nào."));
                var allowed = new HashSet<string>(_current.AllowedWarehouses, StringComparer.OrdinalIgnoreCase);
                data = data.Where(x => !string.IsNullOrEmpty(x.WarehouseRef) && allowed.Contains(x.WarehouseRef)).ToList();
            }

            return Ok(ApiResponse<IEnumerable<InventoryBalance>>.Ok(data, "Lấy danh sách tồn kho thành công."));
        }

        [HttpGet("paged")]
        [Authorize(Policy = "inventory.stock.view")]
        public async Task<IActionResult> GetPaged(
            [FromQuery] Guid? organizationId = null,
            [FromQuery] string? search = null,
            [FromQuery] string? warehouseRef = null,
            [FromQuery] bool lowStockOnly = false,
            [FromQuery] decimal lowThreshold = 10,
            [FromQuery] string sortBy = "sku_asc",
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            if (string.Equals(_current.GetModuleScope("INVENTORY"), "WAREHOUSE", StringComparison.OrdinalIgnoreCase))
            {
                if (!_current.CanAccessWarehouse(warehouseRef))
                    return Forbid();
                warehouseRef ??= _current.AllowedWarehouses[0];
            }

            var paged = await _service.GetPagedAsync(_tenant.OrganizationId ?? organizationId, search, warehouseRef, lowStockOnly, lowThreshold, sortBy, page, pageSize);
            return Ok(ApiResponse<PagedResult<InventoryBalance>>.Ok(paged, "Lấy danh sách tồn kho phân trang thành công."));
        }

        [HttpGet("warehouses")]
        [Authorize(Policy = "inventory.stock.view")]
        public async Task<IActionResult> GetWarehouses([FromQuery] Guid? organizationId = null, [FromQuery] bool includeInactive = false)
        {
            var data = await _service.GetWarehousesAsync(_tenant.OrganizationId ?? organizationId, includeInactive);
            return Ok(ApiResponse<IEnumerable<dynamic>>.Ok(data, "Lấy danh sách kho hàng thành công."));
        }

        [HttpGet("documents")]
        [Authorize(Policy = "inventory.stock.view")]
        public async Task<IActionResult> GetDocuments([FromQuery] int top = 50)
        {
            var data = await _service.GetRecentDocumentsAsync(top);
            return Ok(ApiResponse<IEnumerable<dynamic>>.Ok(data, "Lấy danh sách chứng từ kho thành công."));
        }

        [HttpGet("documents/paged")]
        [Authorize(Policy = "inventory.stock.view")]
        public async Task<IActionResult> GetDocumentsPaged(
            [FromQuery] Guid? organizationId = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            var paged = await _service.GetDocumentsPagedAsync(_tenant.OrganizationId ?? organizationId, page, pageSize);
            return Ok(ApiResponse<PagedResult<dynamic>>.Ok(paged, "Lấy danh sách chứng từ kho phân trang thành công."));
        }

        [HttpGet("warehouse/{warehouseRef}")]
        [Authorize(Policy = "inventory.stock.view")]
        public async Task<IActionResult> GetByWarehouse(string warehouseRef)
        {
            if (!_current.CanAccessWarehouse(warehouseRef))
            {
                return Forbid();
            }

            var data = await _service.GetByWarehouseAsync(warehouseRef);
            return Ok(ApiResponse<IEnumerable<InventoryBalance>>.Ok(data, "Lấy tồn kho theo kho thành công."));
        }

        [HttpGet("warehouse/{warehouseRef}/variant/{variantRef:guid}")]
        [AllowAnonymous] // Hỗ trợ PDP Storefront xem tình trạng tồn kho theo chi nhánh
        public async Task<IActionResult> GetByWarehouseAndVariant(string warehouseRef, Guid variantRef)
        {
            var data = await _service.GetByWarehouseAndVariantAsync(warehouseRef, variantRef);
            return Ok(ApiResponse<InventoryBalance>.Ok(data, "Lấy tồn kho chi tiết thành công."));
        }

        [HttpPost("reserve")]
        [Authorize] // Được gọi bởi Saga OrderService (cả POS Staff & Customer Checkout)
        public async Task<IActionResult> Reserve([FromBody] ReserveRequest request)
        {
            if (_tenant.OrganizationId.HasValue && _tenant.OrganizationId.Value != Guid.Empty && !request.OrganizationId.HasValue)
                request.OrganizationId = _tenant.OrganizationId.Value;
            await _service.ReserveAsync(request);
            return Ok(ApiResponse<object?>.Ok(null, "Reserve thành công."));
        }

        [HttpPost("reservations/commit")]
        [Authorize]
        public async Task<IActionResult> CommitReservationLease([FromBody] CommitReservationLeaseRequest request)
        {
            if (_tenant.OrganizationId.HasValue && _tenant.OrganizationId.Value != Guid.Empty && request.OrganizationId == Guid.Empty)
                request.OrganizationId = _tenant.OrganizationId.Value;
            var committed = await _service.CommitReservationLeaseAsync(request);
            return Ok(ApiResponse<object>.Ok(new { committed }, "Chốt lease giữ chỗ tồn kho thành công."));
        }

        [HttpPost("release")]
        [Authorize] // Được gọi bởi Saga Compensating Release / OrderExpirationWorker
        public async Task<IActionResult> Release([FromBody] ReleaseRequest request)
        {
            await _service.ReleaseAsync(request);
            return Ok(ApiResponse<object?>.Ok(null, "Release thành công."));
        }

        [HttpPost("issue")]
        [Authorize(Policy = "inventory.stock.issue")]
        public async Task<IActionResult> Issue([FromBody] IssueRequest request)
        {
            var result = await _service.IssueAsync(request);
            return Ok(ApiResponse<IssueCostResponse>.Ok(result, "Xuất kho & phân bổ giá vốn thực tế thành công."));
        }

        [HttpPost("receipt-po")]
        [Authorize(Policy = "inventory.stock.receipt")]
        public async Task<IActionResult> CreateReceiptPo([FromBody] ReceiptPoRequest request)
        {
            if (_tenant.OrganizationId.HasValue && _tenant.OrganizationId.Value != Guid.Empty)
                request.OrganizationId = _tenant.OrganizationId.Value;

            var result = await _service.CreateReceiptPoAsync(request);
            return Ok(ApiResponse<ReceiptPoResponse>.Ok(result, "Tạo phiếu nhập kho theo PO thành công."));
        }

        [HttpPost("restock")]
        [Authorize(Policy = "inventory.stock.receipt")]
        public async Task<IActionResult> ReturnRestock([FromBody] ReturnRestockRequest request)
        {
            var data = await _service.ReturnRestockAsync(request);
            return Ok(ApiResponse<object?>.Ok(data, "Nhập hoàn tồn kho (Return/Compensating) thành công."));
        }

        [HttpPost("buyback-receive")]
        [Authorize]
        public async Task<IActionResult> BuybackReceive([FromBody] BuybackReceiveRequest request)
        {
            if (_tenant.OrganizationId.HasValue && _tenant.OrganizationId.Value != Guid.Empty)
                request.OrganizationId = _tenant.OrganizationId.Value;

            var data = await _service.BuybackReceiveAsync(request);
            return Ok(ApiResponse<object?>.Ok(data, "Nhập kho hàng thu mua / thu đổi theo BuyPrice thành công."));
        }

        [HttpPost("warehouses")]
        [Authorize(Policy = "inventory.stock.adjust")]
        public async Task<IActionResult> UpsertWarehouse([FromBody] UpsertWarehouseRequest request)
        {
            if (_tenant.OrganizationId.HasValue && _tenant.OrganizationId.Value != Guid.Empty)
                request.OrganizationId = _tenant.OrganizationId.Value;
            var data = await _service.UpsertWarehouseAsync(request);
            return Ok(ApiResponse<object>.Ok(data, "Lưu thông tin kho hàng thành công."));
        }

        [HttpGet("transfers")]
        [Authorize(Policy = "inventory.stock.view")]
        public async Task<IActionResult> GetTransfers([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            var paged = await _service.GetTransfersPagedAsync(_tenant.OrganizationId, page, pageSize);
            return Ok(ApiResponse<PagedResult<dynamic>>.Ok(paged, "Lấy danh sách phiếu điều chuyển kho thành công."));
        }

        [HttpPost("transfers")]
        [Authorize(Policy = "inventory.stock.transfer")]
        public async Task<IActionResult> CreateTransferOut([FromBody] CreateStockTransferRequest request)
        {
            if (_tenant.OrganizationId.HasValue && _tenant.OrganizationId.Value != Guid.Empty)
                request.OrganizationId = _tenant.OrganizationId.Value;
            var data = await _service.CreateTransferOutAsync(request);
            return Ok(ApiResponse<object>.Ok(data, "Tạo phiếu xuất điều chuyển kho (IN_TRANSIT) thành công."));
        }

        [HttpPost("transfers/{transferId:guid}/complete")]
        [Authorize(Policy = "inventory.stock.transfer")]
        public async Task<IActionResult> CompleteTransferIn(Guid transferId)
        {
            var data = await _service.CompleteTransferInAsync(transferId);
            return Ok(ApiResponse<object>.Ok(data, "Xác nhận nhập kho điều chuyển (COMPLETED) thành công."));
        }

        [HttpGet("adjustments")]
        [Authorize(Policy = "inventory.stock.view")]
        public async Task<IActionResult> GetAdjustments([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            var paged = await _service.GetAdjustmentsPagedAsync(_tenant.OrganizationId, page, pageSize);
            return Ok(ApiResponse<PagedResult<dynamic>>.Ok(paged, "Lấy danh sách phiếu kiểm kê điều chỉnh thành công."));
        }

        [HttpPost("adjustments")]
        [Authorize(Policy = "inventory.stock.adjust")]
        public async Task<IActionResult> CreateAdjustment([FromBody] CreateStockAdjustmentRequest request)
        {
            if (_tenant.OrganizationId.HasValue && _tenant.OrganizationId.Value != Guid.Empty)
                request.OrganizationId = _tenant.OrganizationId.Value;
            var data = await _service.CreateAdjustmentAsync(request);
            return Ok(ApiResponse<object>.Ok(data, "Ghi nhận & cân bằng tồn kho kiểm kê thành công."));
        }

        [HttpGet("serials")]
        [AllowAnonymous]
        public async Task<IActionResult> GetSerials([FromQuery] string? search = null, [FromQuery] string? status = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            // Vá P0-3c: Khách vãng lai chỉ được tra cứu bảo hành theo mã IMEI/Serial cụ thể (>= 6 ký tự), chống dump toàn bộ IMEI
            var isStaffWithView = _current.IsAuthenticated && !_current.IsCustomer && _current.HasPermission("inventory.stock.view");
            if (!isStaffWithView)
            {
                if (string.IsNullOrWhiteSpace(search) || search.Trim().Length < 6)
                    return BadRequest(ApiResponse<object>.Fail("Vui lòng nhập mã IMEI/Serial hợp lệ (tối thiểu 6 ký tự) để tra cứu bảo hành điện tử.", ErrorCodes.ValidationError));
                pageSize = Math.Min(pageSize, 5);
                page = 1;
            }
            var paged = await _service.GetSerialsPagedAsync(_tenant.OrganizationId, search, status, page, pageSize);
            return Ok(ApiResponse<PagedResult<dynamic>>.Ok(paged, "Lấy danh sách IMEI/Serial & Bảo hành điện tử thành công."));
        }

        [HttpPost("serials")]
        [Authorize(Policy = "inventory.stock.receipt")]
        public async Task<IActionResult> RegisterSerial([FromBody] RegisterSerialRequest request)
        {
            if (_tenant.OrganizationId.HasValue && _tenant.OrganizationId.Value != Guid.Empty)
                request.OrganizationId = _tenant.OrganizationId.Value;
            var data = await _service.RegisterSerialAsync(request);
            return Ok(ApiResponse<object>.Ok(data, "Đăng ký mã IMEI/Serial nhập kho thành công."));
        }

        [HttpPost("serials/assign")]
        [Authorize(Policy = "inventory.stock.issue")]
        public async Task<IActionResult> AssignSerial([FromBody] AssignSerialRequest request)
        {
            var data = await _service.AssignSerialAsync(request);
            return Ok(ApiResponse<object>.Ok(data, "Gán IMEI/Serial cho đơn hàng & kích hoạt bảo hành thành công."));
        }

        [HttpGet("lots/fefo")]
        [Authorize(Policy = "inventory.stock.view")]
        public async Task<IActionResult> GetFefoLots([FromQuery] Guid? variantRef = null, [FromQuery] int daysToExpire = 3650)
        {
            var data = await _service.GetFefoLotsAsync(_tenant.OrganizationId, variantRef, daysToExpire);
            return Ok(ApiResponse<IEnumerable<dynamic>>.Ok(data, "Lấy danh sách lô hàng theo thứ tự FEFO thành công."));
        }

        [HttpPost("lots/allocate-fefo")]
        [Authorize(Policy = "inventory.stock.issue")]
        public async Task<IActionResult> AllocateFefo([FromBody] AllocateFefoRequest request)
        {
            var data = await _service.AllocateFefoAsync(request);
            return Ok(ApiResponse<IEnumerable<dynamic>>.Ok(data, "Xuất kho phân bổ lô FEFO thành công."));
        }

        [HttpGet("reports/valuation")]
        [Authorize(Policy = "inventory.stock.view")]
        public async Task<IActionResult> GetValuationReport()
        {
            var data = await _service.GetInventoryValuationReportAsync(_tenant.OrganizationId);
            return Ok(ApiResponse<object>.Ok(data, "Lấy báo cáo định giá tồn kho thành công."));
        }

        [HttpGet("reports/dashboard-summary")]
        [Authorize(Policy = "report.analytics.view")]
        public async Task<IActionResult> GetDashboardSummary(
            [FromQuery] string? warehouseRef = null,
            [FromQuery] decimal lowThreshold = 10)
        {
            if (string.Equals(_current.GetModuleScope("INVENTORY"), "WAREHOUSE", StringComparison.OrdinalIgnoreCase))
            {
                if (!_current.CanAccessWarehouse(warehouseRef)) return Forbid();
                warehouseRef ??= _current.AllowedWarehouses.FirstOrDefault();
            }
            var data = await _service.GetDashboardInventorySummaryAsync(_tenant.OrganizationId, warehouseRef, lowThreshold);
            return Ok(ApiResponse<object>.Ok(data, "Lấy tổng hợp tồn kho Dashboard Server-Side thành công."));
        }

        [HttpGet("cost-layers")]
        [Authorize(Policy = "pricing.cost.view")]
        public async Task<IActionResult> GetCostLayers(
            [FromQuery] string? warehouseRef = null,
            [FromQuery] Guid? variantRef = null,
            [FromQuery] string? search = null,
            [FromQuery] bool onlyOpen = true,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            var paged = await _service.GetCostLayersPagedAsync(_tenant.OrganizationId, warehouseRef, variantRef, search, onlyOpen, page, pageSize);
            return Ok(ApiResponse<PagedResult<dynamic>>.Ok(paged, "Lấy danh sách lớp giá vốn (Cost Layers) thành công."));
        }

        [HttpGet("cost-summary")]
        [Authorize(Policy = "pricing.cost.view")]
        public async Task<IActionResult> GetCostSummary(
            [FromQuery] string? warehouseRef = null,
            [FromQuery] Guid? variantRef = null)
        {
            var data = await _service.GetCostSummaryAsync(_tenant.OrganizationId, warehouseRef, variantRef);
            return Ok(ApiResponse<IEnumerable<dynamic>>.Ok(data, "Lấy tổng hợp giá vốn đa phương pháp thành công."));
        }

        [HttpGet("avg-cost")]
        [Authorize(Policy = "inventory.stock.view")]
        public async Task<IActionResult> GetAvgCost([FromQuery] string warehouseRef, [FromQuery] Guid variantRef)
        {
            if (_current.IsCustomer) return Forbid();
            var avgCost = await _service.GetAvgCostAsync(warehouseRef, variantRef);
            return Ok(ApiResponse<object>.Ok(new { warehouseRef, variantRef, avgCost }, "Lấy giá vốn MWAC hiện hành thành công."));
        }

        [HttpPost("catalog-sync")]
        [Authorize(Policy = "internal.system")]
        public async Task<IActionResult> SyncCatalogSnapshot([FromBody] CatalogSnapshotSyncRequest request)
        {
            var data = await _service.UpsertCatalogSnapshotAsync(request);
            return Ok(ApiResponse<object>.Ok(data, "Đồng bộ CatalogVariantSnapshot sang Inventory thành công."));
        }

        // =====================================================================
        // VỊ TRÍ LƯU KHO (STORAGE LOCATIONS / BIN MANAGEMENT — INTERNAL ONLY)
        // =====================================================================
        [HttpGet("locations")]
        [Authorize(Policy = "inventory.stock.view")]
        public async Task<IActionResult> GetStorageLocations(
            [FromQuery] Guid? warehouseId = null,
            [FromQuery] bool includeInactive = false)
        {
            var data = await _service.GetStorageLocationsAsync(_tenant.OrganizationId, warehouseId, includeInactive);
            if (string.Equals(_current.GetModuleScope("INVENTORY"), "WAREHOUSE", StringComparison.OrdinalIgnoreCase))
            {
                if (_current.AllowedWarehouses.Count == 0)
                    return Ok(ApiResponse<IEnumerable<StorageLocationDto>>.Ok(Array.Empty<StorageLocationDto>(), "Tài khoản chưa được phân công kho hàng nào."));
                var allowed = new HashSet<string>(_current.AllowedWarehouses, StringComparer.OrdinalIgnoreCase);
                data = data.Where(x => allowed.Contains(x.WarehouseCode)).ToList();
            }
            return Ok(ApiResponse<List<StorageLocationDto>>.Ok(data, "Lấy sơ đồ vị trí kệ lưu kho thành công."));
        }

        [HttpPost("locations")]
        [Authorize(Policy = "inventory.stock.adjust")]
        public async Task<IActionResult> UpsertStorageLocation([FromBody] UpsertStorageLocationRequest request)
        {
            var orgId = _tenant.OrganizationId ?? Guid.Empty;
            if (string.Equals(_current.GetModuleScope("INVENTORY"), "WAREHOUSE", StringComparison.OrdinalIgnoreCase))
            {
                var whCode = await _service.GetWarehouseCodeAsync(request.WarehouseId, _tenant.OrganizationId);
                if (string.IsNullOrEmpty(whCode) || !_current.CanAccessWarehouse(whCode))
                    return Forbid();
            }
            var data = await _service.UpsertStorageLocationAsync(orgId, request, _current.Username);
            return Ok(ApiResponse<StorageLocationDto>.Ok(data, "Lưu vị trí kệ lưu kho thành công."));
        }

        [HttpGet("product/{productRef:guid}/locations")]
        [Authorize(Policy = "inventory.stock.view")]
        public async Task<IActionResult> GetProductLocations(Guid productRef)
        {
            var data = await _service.GetProductLocationsAsync(_tenant.OrganizationId, productRef, null);
            if (string.Equals(_current.GetModuleScope("INVENTORY"), "WAREHOUSE", StringComparison.OrdinalIgnoreCase))
            {
                if (_current.AllowedWarehouses.Count == 0)
                    return Ok(ApiResponse<IEnumerable<ProductWarehouseLocationDto>>.Ok(Array.Empty<ProductWarehouseLocationDto>(), "Tài khoản chưa được phân công kho hàng nào."));
                var allowed = new HashSet<string>(_current.AllowedWarehouses, StringComparer.OrdinalIgnoreCase);
                data = data.Where(x => allowed.Contains(x.WarehouseCode)).ToList();
            }
            return Ok(ApiResponse<List<ProductWarehouseLocationDto>>.Ok(data, "Lấy vị trí lưu kho theo sản phẩm thành công."));
        }

        [HttpGet("variant/{variantRef:guid}/locations")]
        [Authorize(Policy = "inventory.stock.view")]
        public async Task<IActionResult> GetVariantLocations(Guid variantRef)
        {
            var data = await _service.GetProductLocationsAsync(_tenant.OrganizationId, null, variantRef);
            if (string.Equals(_current.GetModuleScope("INVENTORY"), "WAREHOUSE", StringComparison.OrdinalIgnoreCase))
            {
                if (_current.AllowedWarehouses.Count == 0)
                    return Ok(ApiResponse<IEnumerable<ProductWarehouseLocationDto>>.Ok(Array.Empty<ProductWarehouseLocationDto>(), "Tài khoản chưa được phân công kho hàng nào."));
                var allowed = new HashSet<string>(_current.AllowedWarehouses, StringComparer.OrdinalIgnoreCase);
                data = data.Where(x => allowed.Contains(x.WarehouseCode)).ToList();
            }
            return Ok(ApiResponse<List<ProductWarehouseLocationDto>>.Ok(data, "Lấy vị trí lưu kho theo biến thể SKU thành công."));
        }

        [HttpPost("locations/assign")]
        [Authorize(Policy = "inventory.stock.adjust")]
        public async Task<IActionResult> AssignStockLocation([FromBody] AssignStockLocationRequest request)
        {
            var orgId = _tenant.OrganizationId ?? Guid.Empty;
            if (string.Equals(_current.GetModuleScope("INVENTORY"), "WAREHOUSE", StringComparison.OrdinalIgnoreCase))
            {
                var whCode = await _service.GetWarehouseCodeAsync(request.WarehouseId, _tenant.OrganizationId);
                if (string.IsNullOrEmpty(whCode) || !_current.CanAccessWarehouse(whCode))
                    return Forbid();
            }
            var result = await _service.AssignStockLocationAsync(orgId, request, _current.Username);
            return Ok(ApiResponse<AssignStockLocationResult>.Ok(result, "Cập nhật vị trí kệ lưu kho cho SKU thành công."));
        }
    }
}
