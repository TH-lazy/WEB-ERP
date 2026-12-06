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
    [Route("api/settings/terminology")]
    public class TerminologyController : ControllerBase
    {
        private readonly SettingsAppService _service;
        private readonly TenantContext _tenant;
        private readonly CurrentUserContext _current;

        public TerminologyController(SettingsAppService service, TenantContext tenant, CurrentUserContext current)
        {
            _service = service;
            _tenant = tenant;
            _current = current;
        }

        [HttpGet("effective")]
        [AllowAnonymous]
        public async Task<IActionResult> GetEffective(
            [FromQuery] string? industryCode = null,
            [FromQuery] Guid? organizationId = null)
        {
            var effOrgId = _current.OrganizationId ?? _tenant.OrganizationId ?? organizationId;
            var items = await _service.GetEffectiveTerminologyAsync(effOrgId, industryCode);
            var dictionary = items.ToDictionary(x => x.TermKey, x => x.EffectiveText, StringComparer.OrdinalIgnoreCase);

            return Ok(ApiResponse<object>.Ok(new
            {
                organizationId = effOrgId,
                industryCode = string.IsNullOrWhiteSpace(industryCode) ? null : industryCode.Trim().ToUpperInvariant(),
                dictionary,
                items
            }, "Lấy từ điển thuật ngữ hiệu lực thành công."));
        }

        [HttpGet("manage")]
        [Authorize(Policy = "settings.system.view")]
        public async Task<IActionResult> GetManageList(
            [FromQuery] string? industryCode = null,
            [FromQuery] string? moduleCode = null)
        {
            var orgId = _current.OrganizationId ?? _tenant.OrganizationId ?? Guid.Empty;
            var items = await _service.GetManageTerminologyAsync(orgId, industryCode, moduleCode);
            return Ok(ApiResponse<List<TerminologyItemDto>>.Ok(items, "Lấy danh sách quản trị thuật ngữ thành công."));
        }

        [HttpPut("tenant")]
        [Authorize(Policy = "settings.tenant.update")]
        public async Task<IActionResult> UpsertTenant([FromBody] UpsertTerminologyRequest req)
        {
            var orgId = _current.OrganizationId ?? _tenant.OrganizationId ?? Guid.Empty;
            var count = await _service.UpsertTerminologyBatchAsync(orgId, _current.Username ?? "admin", req);
            return Ok(ApiResponse<object>.Ok(new { updatedCount = count }, "Đã lưu tùy biến thuật ngữ cửa hàng."));
        }

        [HttpPost("reset")]
        [Authorize(Policy = "settings.tenant.update")]
        public async Task<IActionResult> ResetTenant([FromBody] ResetTerminologyRequest? req = null)
        {
            var orgId = _current.OrganizationId ?? _tenant.OrganizationId ?? Guid.Empty;
            var count = await _service.ResetTenantTerminologyAsync(orgId, req?.ModuleCode);
            return Ok(ApiResponse<object>.Ok(new { resetCount = count }, "Đã khôi phục thuật ngữ về mặc định theo ngành."));
        }
    }
}
