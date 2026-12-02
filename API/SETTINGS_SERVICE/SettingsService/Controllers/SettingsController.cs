using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SettingsService.Models;
using SettingsService.Services;

namespace SettingsService.Controllers
{
    [ApiController]
    [Route("api/settings")]
    public class SettingsController : ControllerBase
    {
        private readonly SettingsAppService _svc;
        private readonly TenantContext _tenant;
        private readonly CurrentUserContext _current;

        public SettingsController(SettingsAppService svc, TenantContext tenant, CurrentUserContext current)
        {
            _svc = svc;
            _tenant = tenant;
            _current = current;
        }

        [HttpGet("definitions")]
        [Authorize(Policy = "settings.system.view")]
        public async Task<IActionResult> GetDefinitions()
        {
            var data = await _svc.GetDefinitionsAsync();
            return Ok(ApiResponse<SettingDefinitionsResponse>.Ok(data, "Lấy danh mục cấu hình thành công."));
        }

        [HttpGet("effective")]
        [AllowAnonymous] // Cho phép Storefront & Admin đọc cấu hình hiệu lực của Organization hiện hành
        public async Task<IActionResult> GetEffective([FromQuery] string? branchCode = null)
        {
            var data = await _svc.GetEffectiveAsync(_tenant.OrganizationId, branchCode, _current.UserId);
            return Ok(ApiResponse<List<EffectiveSettingDto>>.Ok(data, "Lấy cấu hình hiệu lực (User > Branch > Tenant > System > Default) thành công."));
        }

        [HttpGet("system")]
        [Authorize(Policy = "settings.system.view")]
        public async Task<IActionResult> GetSystem()
        {
            var data = await _svc.GetEffectiveAsync(null, null, null);
            return Ok(ApiResponse<List<EffectiveSettingDto>>.Ok(data, "Lấy thiết lập hệ thống thành công."));
        }

        [HttpPut("system")]
        [Authorize(Policy = "settings.system.update")]
        public async Task<IActionResult> UpdateSystem([FromBody] UpsertSettingsRequest req)
        {
            var count = await _svc.UpsertScopeSettingsAsync("SYSTEM", null, null, null, _current.Username, req);
            return Ok(ApiResponse<object>.Ok(new { updated = count }, "Cập nhật thiết lập hệ thống thành công."));
        }

        [HttpGet("tenant")]
        [Authorize(Policy = "settings.system.view")]
        public async Task<IActionResult> GetTenant()
        {
            var data = await _svc.GetEffectiveAsync(_tenant.OrganizationId, null, null);
            return Ok(ApiResponse<List<EffectiveSettingDto>>.Ok(data, "Lấy thiết lập doanh nghiệp thành công."));
        }

        [HttpPut("tenant")]
        [Authorize(Policy = "settings.tenant.update")]
        public async Task<IActionResult> UpdateTenant([FromBody] UpsertSettingsRequest req)
        {
            var orgId = _tenant.OrganizationId ?? Guid.Parse("60000000-0000-0000-0000-000000000001");
            var count = await _svc.UpsertScopeSettingsAsync("TENANT", orgId, null, null, _current.Username, req);
            return Ok(ApiResponse<object>.Ok(new { updated = count }, "Cập nhật thiết lập doanh nghiệp thành công."));
        }

        [HttpGet("branch/{branchCode}")]
        [Authorize(Policy = "settings.system.view")]
        public async Task<IActionResult> GetBranch(string branchCode)
        {
            var data = await _svc.GetEffectiveAsync(_tenant.OrganizationId, branchCode, null);
            return Ok(ApiResponse<List<EffectiveSettingDto>>.Ok(data, "Lấy thiết lập chi nhánh thành công."));
        }

        [HttpPut("branch/{branchCode}")]
        [Authorize(Policy = "settings.tenant.update")]
        public async Task<IActionResult> UpdateBranch(string branchCode, [FromBody] UpsertSettingsRequest req)
        {
            var orgId = _tenant.OrganizationId ?? Guid.Parse("60000000-0000-0000-0000-000000000001");
            var count = await _svc.UpsertScopeSettingsAsync("BRANCH", orgId, branchCode, null, _current.Username, req);
            return Ok(ApiResponse<object>.Ok(new { updated = count }, "Cập nhật thiết lập chi nhánh thành công."));
        }

        [HttpGet("preferences")]
        [Authorize]
        public async Task<IActionResult> GetUserPreferences()
        {
            var data = await _svc.GetEffectiveAsync(_tenant.OrganizationId, null, _current.UserId);
            return Ok(ApiResponse<List<EffectiveSettingDto>>.Ok(data.Where(x => x.IsUserOverridable).ToList(), "Lấy thiết lập cá nhân thành công."));
        }

        [HttpPut("preferences")]
        [Authorize]
        public async Task<IActionResult> UpdateUserPreferences([FromBody] UpsertSettingsRequest req)
        {
            if (!_current.UserId.HasValue)
                return Unauthorized(ApiResponse<object>.Fail("Yêu cầu đăng nhập để lưu thiết lập cá nhân."));
            var count = await _svc.UpsertScopeSettingsAsync("USER", _tenant.OrganizationId, null, _current.UserId, _current.Username, req);
            return Ok(ApiResponse<object>.Ok(new { updated = count }, "Cập nhật thiết lập cá nhân thành công."));
        }

        [HttpGet("history")]
        [Authorize(Policy = "settings.system.view")]
        public async Task<IActionResult> GetHistory([FromQuery] int page = 1, [FromQuery] int pageSize = 30)
        {
            var data = await _svc.GetHistoryPagedAsync(_tenant.OrganizationId, page, pageSize);
            return Ok(ApiResponse<PagedResult<SettingAuditLogDto>>.Ok(data, "Lấy lịch sử thay đổi thiết lập thành công."));
        }
    }

    [ApiController]
    [Route("api/features")]
    public class FeaturesController : ControllerBase
    {
        private readonly SettingsAppService _svc;
        private readonly TenantContext _tenant;
        private readonly CurrentUserContext _current;

        public FeaturesController(SettingsAppService svc, TenantContext tenant, CurrentUserContext current)
        {
            _svc = svc;
            _tenant = tenant;
            _current = current;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAll()
        {
            var data = await _svc.GetFeatureFlagsAsync(_tenant.OrganizationId);
            return Ok(ApiResponse<List<FeatureFlagDto>>.Ok(data, "Lấy danh sách tính năng theo doanh nghiệp thành công."));
        }

        [HttpPut("{featureKey}")]
        [Authorize(Policy = "settings.features.manage")]
        public async Task<IActionResult> Toggle(string featureKey, [FromBody] ToggleFeatureRequest req)
        {
            var orgId = _tenant.OrganizationId ?? Guid.Parse("60000000-0000-0000-0000-000000000001");
            await _svc.SetTenantFeatureAsync(orgId, featureKey, req.IsEnabled, _current.Username);
            return Ok(ApiResponse<object>.Ok(new { featureKey, req.IsEnabled }, "Cập nhật trạng thái tính năng thành công."));
        }
    }
}
