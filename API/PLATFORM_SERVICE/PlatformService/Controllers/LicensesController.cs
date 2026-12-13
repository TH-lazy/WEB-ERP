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
    public class LicensesController : ControllerBase
    {
        private readonly PlatformAppService _service;
        private readonly TenantContext _tenant;
        private readonly IConfiguration _config;

        public LicensesController(PlatformAppService service, TenantContext tenant, IConfiguration config)
        {
            _service = service;
            _tenant = tenant;
            _config = config;
        }

        // === PLATFORM SUPERADMIN ENDPOINTS ===
        [HttpGet("api/platform/licenses")]
        [Authorize(Policy = "platform.licenses.manage")]
        public async Task<IActionResult> GetAllLicenses(
            [FromQuery] string? status = null,
            [FromQuery] int? expiringWithinDays = null)
        {
            var data = await _service.GetAllLicensesAsync(status, expiringWithinDays);
            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpGet("api/platform/entitlements")]
        [Authorize(Policy = "platform.licenses.manage")]
        public async Task<IActionResult> GetPlanEntitlements()
        {
            var data = await _service.GetPlanEntitlementsAsync();
            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpPost("api/platform/licenses/issue")]
        [Authorize(Policy = "platform.licenses.manage")]
        public async Task<IActionResult> IssueOrUpdate([FromBody] IssueLicenseRequest req)
        {
            var actor = User.Identity?.Name ?? "superadmin";
            var saved = await _service.IssueOrUpdateLicenseAsync(req, actor);
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã cấp phát / cập nhật gói License thành công."));
        }

        [HttpGet("api/platform/plans")]
        [Authorize(Policy = "platform.licenses.manage")]
        public async Task<IActionResult> GetPlatformPlans([FromQuery] bool includeInactive = true)
        {
            var data = await _service.GetPlansCatalogAsync(includeInactive);
            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpPost("api/platform/plans")]
        [Authorize(Policy = "platform.licenses.manage")]
        public async Task<IActionResult> UpsertPlan([FromBody] UpsertPlanRequest req)
        {
            var actor = User.Identity?.Name ?? "superadmin";
            var saved = await _service.UpsertPlanAsync(req, actor);
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã lưu cấu hình gói dịch vụ."));
        }

        [HttpPut("api/platform/entitlements")]
        [Authorize(Policy = "platform.licenses.manage")]
        public async Task<IActionResult> UpsertEntitlement([FromBody] UpsertPlanEntitlementRequest req)
        {
            var actor = User.Identity?.Name ?? "superadmin";
            var saved = await _service.UpsertPlanEntitlementAsync(req, actor);
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã cập nhật quyền lợi tính năng của gói."));
        }

        [HttpGet("api/platform/plan-requests")]
        [Authorize(Policy = "platform.licenses.manage")]
        public async Task<IActionResult> GetPlanChangeRequests([FromQuery] string? status = null)
        {
            var list = await _service.GetPlanChangeRequestsAsync(status);
            return Ok(ApiResponse<object>.Ok(list));
        }

        [HttpPost("api/platform/plan-requests/{requestId:guid}/review")]
        [Authorize(Policy = "platform.licenses.manage")]
        public async Task<IActionResult> ReviewPlanChangeRequest(Guid requestId, [FromBody] ReviewPlanChangeRequest req)
        {
            var actor = User.Identity?.Name ?? "superadmin";
            var saved = await _service.ReviewPlanChangeRequestAsync(requestId, req, actor);
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã xử lý yêu cầu nâng cấp / gia hạn gói."));
        }

        [HttpGet("api/platform/audit-logs")]
        [Authorize(Policy = "platform.licenses.manage")]
        public async Task<IActionResult> GetPlatformAuditLogs([FromQuery] int page = 1, [FromQuery] int pageSize = 30)
        {
            var paged = await _service.GetPlatformAuditPagedAsync(page, pageSize);
            return Ok(ApiResponse<object>.Ok(paged));
        }

        [HttpPost("api/platform/licenses/sweep")]
        [Authorize(Policy = "platform.licenses.manage")]
        public async Task<IActionResult> TriggerLifecycleSweep()
        {
            var res = await _service.RunDailyLifecycleSweepAsync();
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã đồng bộ trạng thái vòng đời gói License."));
        }

        [HttpPost("api/subscriptions/request-change")]
        [Authorize]
        public async Task<IActionResult> TenantRequestPlanChange([FromBody] CreatePlanChangeRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var actor = User.Identity?.Name ?? "org-admin";
            var orgCode = User.FindFirst("org_code")?.Value ?? req.OrganizationCode ?? "ORG";
            var saved = await _service.CreatePlanChangeRequestAsync(_tenant.OrganizationId.Value, orgCode, req, actor);
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã gửi yêu cầu nâng cấp / gia hạn tới quản trị nền tảng."));
        }

        // === TENANT SELF-INSPECT ENDPOINT (dùng bởi Admin UI & Sidebar gating) ===
        [HttpGet("api/licenses/me")]
        [Authorize]
        public async Task<IActionResult> GetMyLicense([FromQuery] Guid? organizationId = null)
        {
            var orgId = _tenant.OrganizationId ?? organizationId;
            if (!orgId.HasValue || orgId.Value == Guid.Empty)
            {
                if (_tenant.IsPlatformAdmin)
                {
                    return Ok(ApiResponse<object>.Ok(new
                    {
                        isPlatformAdmin = true,
                        planCode = "PLATFORM_SUPERADMIN",
                        effectiveStatus = "ACTIVE",
                        features = new Dictionary<string, bool>()
                    }));
                }
                return BadRequest(ApiResponse<object>.Fail("Thiếu ngữ cảnh OrganizationId.", ErrorCodes.ValidationError));
            }

            var eff = await _service.GetEffectiveLicenseAsync(orgId.Value);
            return Ok(ApiResponse<object>.Ok(eff ?? (object)new { organizationId = orgId.Value, planCode = "STARTER", effectiveStatus = "ACTIVE" }));
        }

        // === INTERNAL S2S ENDPOINTS (bảo vệ bằng X-Internal-Service-Key) ===
        [HttpGet("api/internal/licenses/{orgId:guid}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetInternalEffectiveLicense(Guid orgId)
        {
            if (!InternalServiceKeyGuard.IsValid(Request, _config))
                return Unauthorized(ApiResponse<object>.Fail("Thiếu hoặc sai X-Internal-Service-Key.", ErrorCodes.Unauthorized));

            var eff = await _service.GetEffectiveLicenseAsync(orgId);
            if (eff == null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy License.", ErrorCodes.NotFound));
            return Ok(ApiResponse<EffectiveLicenseDto>.Ok(eff));
        }

        [HttpPost("api/internal/licenses/issue")]
        [AllowAnonymous]
        public async Task<IActionResult> InternalIssueLicense([FromBody] IssueLicenseRequest req)
        {
            if (!InternalServiceKeyGuard.IsValid(Request, _config))
                return Unauthorized(ApiResponse<object>.Fail("Thiếu hoặc sai X-Internal-Service-Key.", ErrorCodes.Unauthorized));

            var saved = await _service.IssueOrUpdateLicenseAsync(req, "onboarding-saga");
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã cấp License nội bộ."));
        }

        [HttpPost("api/internal/quota/check")]
        [AllowAnonymous]
        public async Task<IActionResult> InternalCheckQuota([FromBody] QuotaCheckRequest req)
        {
            if (!InternalServiceKeyGuard.IsValid(Request, _config))
                return Unauthorized(ApiResponse<object>.Fail("Thiếu hoặc sai X-Internal-Service-Key.", ErrorCodes.Unauthorized));

            var result = await _service.CheckOrConsumeQuotaAsync(req);
            return Ok(ApiResponse<object>.Ok(result ?? new { }));
        }
    }
}
