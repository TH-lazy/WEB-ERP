using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Tenancy;
using IdentityService.Models;
using IdentityService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IdentityService.Controllers
{
    [ApiController]
    [Route("api/tenants")]
    public class TenantsPublicController : ControllerBase
    {
        private readonly SaaSAppService _service;

        public TenantsPublicController(SaaSAppService service) => _service = service;

        /// <summary>
        /// Phân giải Hybrid Storefront Tenant theo Custom Domain / Subdomain / URL Path Slug (/s/:slug).
        /// </summary>
        [HttpGet("resolve")]
        [AllowAnonymous]
        public async Task<IActionResult> Resolve([FromQuery] string? host = null, [FromQuery] string? slug = null)
        {
            var resolved = await _service.ResolveTenantAsync(host, slug);
            if (resolved == null)
                return NotFound(ApiResponse<object>.Fail("Không tìm thấy gian hàng / doanh nghiệp tương ứng.", ErrorCodes.NotFound));
            return Ok(ApiResponse<object>.Ok(resolved));
        }
    }

    [ApiController]
    [Route("api/platform/organizations")]
    public class PlatformTenantsController : ControllerBase
    {
        private readonly SaaSAppService _service;

        public PlatformTenantsController(SaaSAppService service) => _service = service;

        [HttpGet]
        [Authorize(Policy = "platform.tenants.read")]
        public async Task<IActionResult> GetPaged(
            [FromQuery] string? keyword = null,
            [FromQuery] string? industryCode = null,
            [FromQuery] string? lifecycleStatus = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            var data = await _service.GetOrganizationsPagedAsync(keyword, industryCode, lifecycleStatus, page, pageSize);
            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpPost("provision")]
        [Authorize(Policy = "platform.tenants.manage")]
        public async Task<IActionResult> Provision([FromBody] ProvisionOrganizationRequest req)
        {
            var actor = User.Identity?.Name ?? "superadmin";
            var res = await _service.ProvisionOrganizationAsync(req, actor);
            return Ok(ApiResponse<object>.Ok(res, "Đã khởi tạo doanh nghiệp, gói License và tài khoản Admin thành công."));
        }

        [HttpPatch("{orgId:guid}/status")]
        [Authorize(Policy = "platform.tenants.manage")]
        public async Task<IActionResult> UpdateStatus(Guid orgId, [FromBody] UpdateOrganizationStatusRequest req)
        {
            var updated = await _service.UpdateOrganizationStatusAsync(orgId, req);
            return Ok(ApiResponse<object>.Ok(updated ?? new { }, "Đã cập nhật trạng thái & cấu hình doanh nghiệp."));
        }
    }

    [ApiController]
    [Route("api/departments")]
    public class DepartmentsController : ControllerBase
    {
        private readonly SaaSAppService _service;
        private readonly TenantContext _tenant;

        public DepartmentsController(SaaSAppService service, TenantContext tenant)
        {
            _service = service;
            _tenant = tenant;
        }

        [HttpGet]
        [Authorize(Policy = "iam.departments.read")]
        public async Task<IActionResult> GetAll([FromQuery] Guid? organizationId = null)
        {
            var orgId = _tenant.OrganizationId ?? organizationId;
            if (!orgId.HasValue || orgId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var list = await _service.GetDepartmentsAsync(orgId.Value);
            return Ok(ApiResponse<object>.Ok(list));
        }

        [HttpPost]
        [Authorize(Policy = "iam.departments.manage")]
        public async Task<IActionResult> Create([FromBody] UpsertDepartmentRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            req.DepartmentId = null;
            var saved = await _service.UpsertDepartmentAsync(_tenant.OrganizationId.Value, req);
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã tạo bộ phận mới."));
        }

        [HttpPut("{id:guid}")]
        [Authorize(Policy = "iam.departments.manage")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpsertDepartmentRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            req.DepartmentId = id;
            var saved = await _service.UpsertDepartmentAsync(_tenant.OrganizationId.Value, req);
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã cập nhật bộ phận."));
        }

        [HttpDelete("{id:guid}")]
        [Authorize(Policy = "iam.departments.manage")]
        public async Task<IActionResult> Delete(Guid id)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var affected = await _service.DeleteDepartmentAsync(_tenant.OrganizationId.Value, id);
            return Ok(ApiResponse<object>.Ok(new { affected }, "Đã vô hiệu hóa bộ phận."));
        }

        [HttpPut("assign-user/{userId:guid}")]
        [Authorize(Policy = "iam.departments.manage")]
        public async Task<IActionResult> AssignUserOrgUnit(Guid userId, [FromBody] AssignUserOrgUnitRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var res = await _service.AssignUserOrgUnitAsync(_tenant.OrganizationId.Value, userId, req);
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã gán bộ phận & chi nhánh cho nhân viên."));
        }
    }

    [ApiController]
    [Route("api/branches")]
    public class BranchesController : ControllerBase
    {
        private readonly SaaSAppService _service;
        private readonly TenantContext _tenant;

        public BranchesController(SaaSAppService service, TenantContext tenant)
        {
            _service = service;
            _tenant = tenant;
        }

        [HttpGet]
        [Authorize(Policy = "iam.branches.read")]
        public async Task<IActionResult> GetAll([FromQuery] Guid? organizationId = null)
        {
            var orgId = _tenant.OrganizationId ?? organizationId;
            if (!orgId.HasValue || orgId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var list = await _service.GetBranchesAsync(orgId.Value);
            return Ok(ApiResponse<object>.Ok(list));
        }

        [HttpPost]
        [Authorize(Policy = "iam.branches.manage")]
        public async Task<IActionResult> Create([FromBody] UpsertBranchRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            req.BranchId = null;
            var saved = await _service.UpsertBranchAsync(_tenant.OrganizationId.Value, req);
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã tạo chi nhánh mới."));
        }

        [HttpPut("{id:guid}")]
        [Authorize(Policy = "iam.branches.manage")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpsertBranchRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            req.BranchId = id;
            var saved = await _service.UpsertBranchAsync(_tenant.OrganizationId.Value, req);
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã cập nhật chi nhánh."));
        }
    }

    [ApiController]
    [Route("api/tenant-domains")]
    public class TenantDomainsController : ControllerBase
    {
        private readonly SaaSAppService _service;
        private readonly TenantContext _tenant;

        public TenantDomainsController(SaaSAppService service, TenantContext tenant)
        {
            _service = service;
            _tenant = tenant;
        }

        [HttpGet]
        [Authorize(Policy = "iam.domains.manage")]
        public async Task<IActionResult> GetAll()
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var list = await _service.GetTenantDomainsAsync(_tenant.OrganizationId.Value);
            return Ok(ApiResponse<object>.Ok(list));
        }

        [HttpPost]
        [Authorize(Policy = "iam.domains.manage")]
        [RequireFeature("MODULE_STOREFRONT_CUSTOM_DOMAIN")]
        public async Task<IActionResult> Upsert([FromBody] UpsertTenantDomainRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var saved = await _service.UpsertTenantDomainAsync(_tenant.OrganizationId.Value, req);
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã cấu hình tên miền Storefront."));
        }
    }
}
