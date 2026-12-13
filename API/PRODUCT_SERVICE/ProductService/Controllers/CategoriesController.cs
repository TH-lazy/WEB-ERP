using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductService.Models;
using ProductService.Services;

namespace ProductService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CategoriesController : ControllerBase
    {
        private readonly MasterDataService _service;
        private readonly TenantContext _tenant;
        private readonly CurrentUserContext _current;

        public CategoriesController(MasterDataService service, TenantContext tenant, CurrentUserContext current)
        {
            _service = service;
            _tenant = tenant;
            _current = current;
        }

        private Guid? ResolveEffectiveOrganization(Guid? organizationId)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, organizationId, null, requireOrganization: false);
            var effectiveOrg = scope.OrganizationId == Guid.Empty ? (Guid?)null : scope.OrganizationId;
            if (effectiveOrg.HasValue && !_tenant.OrganizationId.HasValue)
            {
                _tenant.OrganizationId = effectiveOrg;
            }
            return effectiveOrg;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAll(
            [FromQuery] Guid? organizationId = null,
            [FromQuery] string? industryCode = null,
            [FromQuery] bool includeInactive = false)
        {
            var effectiveOrg = ResolveEffectiveOrganization(organizationId);
            if (!effectiveOrg.HasValue && !_tenant.IsSystemBypass)
            {
                return Ok(ApiResponse<List<CategoryDto>>.Ok(new(), "Lấy danh mục thành công."));
            }

            var data = await _service.GetCategoriesAsync(effectiveOrg, industryCode, includeInactive);
            return Ok(ApiResponse<List<CategoryDto>>.Ok(data, "Lấy danh mục thành công."));
        }

        [HttpGet("tree")]
        [AllowAnonymous]
        public async Task<IActionResult> GetTree(
            [FromQuery] Guid? organizationId = null,
            [FromQuery] string? industryCode = null,
            [FromQuery] bool includeInactive = false)
        {
            var effectiveOrg = ResolveEffectiveOrganization(organizationId);
            if (!effectiveOrg.HasValue && !_tenant.IsSystemBypass)
            {
                return Ok(ApiResponse<List<CategoryTreeNode>>.Ok(new(), "Lấy cây danh mục thành công."));
            }

            var data = await _service.GetCategoryTreeAsync(effectiveOrg, industryCode, includeInactive);
            return Ok(ApiResponse<List<CategoryTreeNode>>.Ok(data, "Lấy cây danh mục thành công."));
        }

        [HttpPost]
        [Authorize(Policy = "product.products.create")]
        public async Task<IActionResult> Create([FromBody] CreateCategoryRequest request)
        {
            var (categoryId, categoryCode) = await _service.CreateCategoryAsync(request, _tenant.OrganizationId);
            return Ok(ApiResponse<object>.Ok(new { categoryId, categoryCode }, $"Tạo danh mục mới ({categoryCode}) thành công."));
        }

        [HttpPut("{categoryId:guid}")]
        [Authorize(Policy = "product.products.update")]
        public async Task<IActionResult> Update(Guid categoryId, [FromBody] UpdateCategoryRequest request)
        {
            await _service.UpdateCategoryAsync(categoryId, request, _tenant.OrganizationId);
            return Ok(ApiResponse<object>.Ok(new { categoryId }, "Cập nhật danh mục thành công."));
        }

        [HttpPost("merge")]
        [Authorize(Policy = "product.products.update")]
        public async Task<IActionResult> Merge([FromBody] MergeCategoryRequest request)
        {
            var movedCount = await _service.MergeCategoriesAsync(_tenant.OrganizationId, request);
            return Ok(ApiResponse<object>.Ok(
                new { movedProductCount = movedCount, request.SourceCategoryId, request.TargetCategoryId },
                $"Đã gom nhóm thành công và chuyển {movedCount} sản phẩm sang danh mục đích."));
        }
    }
}
