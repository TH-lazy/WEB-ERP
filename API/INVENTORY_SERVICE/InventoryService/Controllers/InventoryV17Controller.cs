using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;
using InventoryService.Models;
using InventoryService.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace InventoryService.Services
{
    public sealed class InventoryV17AppService
    {
        private readonly InventoryV17Repository _repo;

        public InventoryV17AppService(InventoryV17Repository repo)
        {
            _repo = repo;
        }

        private static Exception MapSql(SqlException ex) => SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) ?? (Exception)ex;

        public async Task<dynamic?> ReserveBulkAsync(Guid organizationId, BulkReserveRequest req)
        {
            try { return await _repo.ReserveBulkAsync(organizationId, req); }
            catch (SqlException ex) { throw MapSql(ex); }
        }

        public async Task<dynamic?> QuickStockInAsync(Guid organizationId, QuickStockInRequest req, string actor)
        {
            try { return await _repo.QuickStockInAsync(organizationId, req, actor); }
            catch (SqlException ex) { throw MapSql(ex); }
        }

        public Task<PagedResult<dynamic>> GetRmaPagedAsync(Guid organizationId, string? status, int page, int pageSize)
        {
            var (p, ps) = PaginationGuard.ValidateAndClamp(page, pageSize, 100);
            return _repo.GetRmaPagedAsync(organizationId, status, p, ps);
        }

        public async Task<dynamic?> UpsertRmaAsync(Guid organizationId, UpsertRmaTicketRequest req, string actor)
        {
            try { return await _repo.UpsertRmaAsync(organizationId, req, actor); }
            catch (SqlException ex) { throw MapSql(ex); }
        }

        public Task<PagedResult<dynamic>> GetAssembliesPagedAsync(Guid organizationId, int page, int pageSize)
        {
            var (p, ps) = PaginationGuard.ValidateAndClamp(page, pageSize, 100);
            return _repo.GetAssembliesPagedAsync(organizationId, p, ps);
        }

        public async Task<dynamic?> CreateAssemblyAsync(Guid organizationId, CreateAssemblyOrderRequest req, string actor)
        {
            try { return await _repo.CreateAssemblyAsync(organizationId, req, actor); }
            catch (SqlException ex) { throw MapSql(ex); }
        }
    }
}

namespace InventoryService.Controllers
{
    [ApiController]
    public sealed class InventoryV17Controller : ControllerBase
    {
        private readonly InventoryService.Services.InventoryV17AppService _service;
        private readonly TenantContext _tenant;
        private readonly CurrentUserContext _current;

        public InventoryV17Controller(
            InventoryService.Services.InventoryV17AppService service,
            TenantContext tenant,
            CurrentUserContext current)
        {
            _service = service;
            _tenant = tenant;
            _current = current;
        }

        [HttpPost("api/InventoryBalance/reserve-bulk")]
        [Authorize(Policy = "inventory.stock.adjust")]
        public async Task<IActionResult> ReserveBulk([FromBody] BulkReserveRequest req)
        {
            // DEF-V17-009: Bắt buộc kiểm tra OrganizationId và Warehouse Data Scope cho từng dòng giữ chỗ
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId để giữ chỗ tồn kho.", ErrorCodes.ValidationError));

            foreach (var line in req.Lines)
            {
                if (!_current.CanAccessWarehouse(line.WarehouseRef))
                    return Forbid();
            }

            var res = await _service.ReserveBulkAsync(_tenant.OrganizationId.Value, req);
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Giữ chỗ tồn kho hàng loạt (TVP) thành công."));
        }

        [HttpPost("api/InventoryBalance/quick-stock-in")]
        [Authorize(Policy = "inventory.receipt.create")]
        [RequireFeature("MODULE_INBOUND_LITE")]
        public async Task<IActionResult> QuickStockIn([FromBody] QuickStockInRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var res = await _service.QuickStockInAsync(_tenant.OrganizationId.Value, req, User.Identity?.Name ?? "admin");
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Nhập hàng nhanh 1 bước thành công."));
        }

        [HttpGet("api/rma")]
        [Authorize(Policy = "inventory.stock.view")]
        public async Task<IActionResult> GetRmaTickets([FromQuery] string? status = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var paged = await _service.GetRmaPagedAsync(_tenant.OrganizationId.Value, status, page, pageSize);
            return Ok(ApiResponse<object>.Ok(paged));
        }

        [HttpPost("api/rma")]
        [Authorize(Policy = "inventory.stock.adjust")]
        public async Task<IActionResult> UpsertRma([FromBody] UpsertRmaTicketRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var saved = await _service.UpsertRmaAsync(_tenant.OrganizationId.Value, req, User.Identity?.Name ?? "admin");
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã lưu phiếu bảo hành RMA thành công."));
        }

        [HttpGet("api/assemblies")]
        [Authorize(Policy = "inventory.stock.view")]
        public async Task<IActionResult> GetAssemblies([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var paged = await _service.GetAssembliesPagedAsync(_tenant.OrganizationId.Value, page, pageSize);
            return Ok(ApiResponse<object>.Ok(paged));
        }

        [HttpPost("api/assemblies")]
        [Authorize(Policy = "inventory.stock.adjust")]
        public async Task<IActionResult> CreateAssembly([FromBody] CreateAssemblyOrderRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var saved = await _service.CreateAssemblyAsync(_tenant.OrganizationId.Value, req, User.Identity?.Name ?? "admin");
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã hoàn tất lệnh lắp ráp / Kitting và nhập kho thành phẩm."));
        }
    }
}
