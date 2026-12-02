using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductService.Models;
using ProductService.Services;

namespace ProductService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UnitsController : ControllerBase
    {
        private readonly MasterDataService _service;
        private readonly TenantContext _tenant;

        public UnitsController(MasterDataService service, TenantContext tenant)
        {
            _service = service;
            _tenant = tenant;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAll(
            [FromQuery] Guid? organizationId = null,
            [FromQuery] string? industryCode = null,
            [FromQuery] bool includeInactive = false)
        {
            var data = await _service.GetUnitsAsync(organizationId ?? _tenant.OrganizationId, industryCode, includeInactive);
            return Ok(ApiResponse<IEnumerable<dynamic>>.Ok(data, "Lấy danh sách đơn vị tính thành công."));
        }

        [HttpPost]
        [Authorize(Policy = "product.products.create")]
        public async Task<IActionResult> Create([FromBody] CreateUnitRequest request)
        {
            var unitId = await _service.CreateUnitAsync(request);
            return Ok(ApiResponse<object>.Ok(new { unitId }, "Tạo đơn vị tính thành công."));
        }
    }
}
