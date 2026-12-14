using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Security;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlatformService.Models;
using PlatformService.Services;

namespace PlatformService.Controllers
{
    [ApiController]
    public sealed class StorefrontThemesController : ControllerBase
    {
        private readonly StorefrontV17AppService _service;
        private readonly TenantContext _tenant;

        public StorefrontThemesController(StorefrontV17AppService service, TenantContext tenant)
        {
            _service = service;
            _tenant = tenant;
        }

        // === SUPERADMIN: FEATURE ADD-ON OVERRIDES & THEME MARKETPLACE ===
        [HttpPost("api/platform/tenants/{organizationId:guid}/feature-overrides")]
        [Authorize(Policy = "platform.licenses.manage")]
        public async Task<IActionResult> UpsertFeatureOverride(Guid organizationId, [FromBody] TenantFeatureOverrideRequest req)
        {
            var rows = await _service.UpsertFeatureOverrideAsync(organizationId, req, User.Identity?.Name ?? "superadmin");
            return Ok(ApiResponse<object>.Ok(rows, "Đã cập nhật Feature Add-on cho doanh nghiệp."));
        }

        [HttpGet("api/platform/themes")]
        [Authorize(Policy = "platform.licenses.manage")]
        public async Task<IActionResult> AdminGetAllThemes([FromQuery] string? category = null, [FromQuery] bool includeInactive = true)
        {
            var rows = await _service.GetThemeCatalogAsync(null, category, includeInactive);
            return Ok(ApiResponse<object>.Ok(rows));
        }

        [HttpPost("api/platform/themes")]
        [Authorize(Policy = "platform.licenses.manage")]
        public async Task<IActionResult> AdminUpsertTheme([FromBody] UpsertThemeCatalogRequest req)
        {
            var saved = await _service.UpsertThemeCatalogAsync(req);
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã lưu giao diện vào Kho Theme Marketplace."));
        }

        // === TENANT ADMIN: THEME MARKETPLACE & STOREFRONT STUDIO (DRAFT / PUBLISH / ROLLBACK / HEADLESS) ===
        [HttpGet("api/themes/catalog")]
        [Authorize(Policy = "staff.only")]
        [RequireFeature("MODULE_MULTI_THEME")]
        public async Task<IActionResult> TenantGetThemes([FromQuery] string? category = null)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var rows = await _service.GetThemeCatalogAsync(_tenant.OrganizationId, category, includeInactive: false);
            return Ok(ApiResponse<object>.Ok(rows));
        }

        [HttpGet("api/storefronts/me")]
        [Authorize(Policy = "staff.only")]
        [RequireFeature("MODULE_MULTI_THEME")]
        public async Task<IActionResult> GetMyStorefront([FromQuery] string? defaultTheme = null)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var data = await _service.GetOrCreateStorefrontAsync(_tenant.OrganizationId.Value, defaultTheme);
            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpPut("api/storefronts/me")]
        [Authorize(Policy = "settings.tenant.update")]
        [RequireFeature("MODULE_MULTI_THEME")]
        public async Task<IActionResult> UpdateMyStorefront([FromBody] UpdateStorefrontSettingsRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var (data, plainApiKey) = await _service.UpdateStorefrontSettingsAsync(
                _tenant.OrganizationId.Value, req, User.Identity?.Name ?? "admin");
            return Ok(ApiResponse<object>.Ok(new { data, generatedHeadlessApiKey = plainApiKey },
                "Đã cập nhật cấu hình Storefront & Giao diện thành công."));
        }

        [HttpPost("api/storefronts/layouts/draft")]
        [Authorize(Policy = "settings.tenant.update")]
        [RequireFeature("MODULE_MULTI_THEME")]
        public async Task<IActionResult> SaveLayoutDraft([FromBody] SavePageLayoutDraftRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var saved = await _service.SavePageLayoutDraftAsync(_tenant.OrganizationId.Value, req, User.Identity?.Name ?? "admin");
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã lưu bản nháp bố cục trang Storefront."));
        }

        [HttpPost("api/storefronts/layouts/{layoutId:guid}/publish")]
        [Authorize(Policy = "settings.tenant.update")]
        [RequireFeature("MODULE_MULTI_THEME")]
        public async Task<IActionResult> PublishLayout(Guid layoutId)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var published = await _service.PublishPageLayoutAsync(_tenant.OrganizationId.Value, layoutId, User.Identity?.Name ?? "admin");
            return Ok(ApiResponse<object>.Ok(published ?? new { }, "Đã xuất bản giao diện Storefront thành công."));
        }

        // === PUBLIC STOREFRONT RESOLVE, HEADLESS API KEY & SHOWCASE INQUIRY ===
        [HttpGet("api/storefronts/public/resolve/{organizationId:guid}")]
        [AllowAnonymous]
        public async Task<IActionResult> PublicResolve(Guid organizationId)
        {
            var data = await _service.PublicResolveStorefrontAsync(organizationId);
            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpGet("api/storefronts/public/headless-resolve")]
        [AllowAnonymous]
        public async Task<IActionResult> HeadlessResolve()
        {
            if (!HttpContext.Items.TryGetValue("HeadlessStorefrontVerified", out var verified)
                || verified is not true
                || !_tenant.OrganizationId.HasValue
                || _tenant.OrganizationId.Value == Guid.Empty)
            {
                return Unauthorized(ApiResponse<object>.Fail("Yêu cầu header X-Storefront-Api-Key hợp lệ để gọi Headless Storefront API.", ErrorCodes.Unauthorized));
            }
            var data = await _service.PublicResolveStorefrontAsync(_tenant.OrganizationId.Value);
            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpPost("api/inquiries/public")]
        [AllowAnonymous]
        public async Task<IActionResult> CreatePublicInquiry([FromBody] CreateStorefrontInquiryRequest req)
        {
            var orgId = _tenant.OrganizationId ?? req.OrganizationId ?? Guid.Empty;
            if (orgId == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId cửa hàng nhận báo giá.", ErrorCodes.ValidationError));
            var ip = ClientIpResolver.Resolve(HttpContext);
            var created = await _service.CreateInquiryAsync(orgId, req, ip);
            return Ok(ApiResponse<object>.Ok(created ?? new { }, "Đã gửi yêu cầu báo giá / tư vấn thành công. Cửa hàng sẽ liên hệ lại sớm nhất."));
        }

        [HttpGet("api/inquiries")]
        [Authorize(Policy = "staff.only")]
        public async Task<IActionResult> GetMyInquiries([FromQuery] string? status = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var paged = await _service.GetInquiriesPagedAsync(_tenant.OrganizationId.Value, status, page, pageSize);
            return Ok(ApiResponse<object>.Ok(paged));
        }
    }
}
