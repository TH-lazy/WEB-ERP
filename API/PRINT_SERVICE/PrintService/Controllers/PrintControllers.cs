using System.Security.Claims;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PrintService.Models;
using PrintService.Services;

namespace PrintService.Controllers
{
    [ApiController]
    [Route("api/print")]
    public class PrintManagementController : ControllerBase
    {
        private readonly PrintAppService _service;
        private readonly TenantContext _tenant;
        private readonly IAuthorizationService _authz;

        public PrintManagementController(PrintAppService service, TenantContext tenant, IAuthorizationService authz)
        {
            _service = service;
            _tenant = tenant;
            _authz = authz;
        }

        private Guid RequireOrgId()
        {
            if (_tenant.OrganizationId.HasValue && _tenant.OrganizationId.Value != Guid.Empty)
                return _tenant.OrganizationId.Value;

            var claimOrg = User.FindFirstValue("org_id");
            if (Guid.TryParse(claimOrg, out var parsed) && parsed != Guid.Empty)
                return parsed;

            throw new BusinessException("Thiếu ngữ cảnh doanh nghiệp (OrganizationId) hợp lệ.");
        }

        private async Task<bool> HasPolicyAsync(string policyName)
            => (await _authz.AuthorizeAsync(User, policyName)).Succeeded;

        private sealed record ActorInfo(
            Guid? UserId,
            string Username,
            string? RoleCode,
            bool HasUnlimitedReprint,
            bool CanViewCost,
            bool CanManageTenantTemplates,
            bool CanPublishTenantTemplates,
            bool CanCustomizePersonal,
            bool CanApproveReprint);

        // DEF-V11-007: Khong fallback "admin", dung IAuthorizationService (ton trong cache iam:perm:{userId})
        private async Task<ActorInfo> ResolveActorAsync()
        {
            var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            Guid? userId = Guid.TryParse(rawId, out var g) ? g : null;
            var username = User.Identity?.Name ?? User.FindFirstValue("unique_name");
            if (string.IsNullOrWhiteSpace(username))
                throw new UnauthorizedException("Token không chứa danh tính người dùng hợp lệ.");

            var role = User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role");

            var hasUnlimited = await HasPolicyAsync("print.document.reprint_unlimited");
            var canViewCost = await HasPolicyAsync("product.products.view_cost");
            var canManageTenant = await HasPolicyAsync("print.template.update") || await HasPolicyAsync("print.template.create");
            var canPublishTenant = await HasPolicyAsync("print.template.publish");
            var canPersonal = await HasPolicyAsync("print.template.customize_personal");
            var canApprove = await HasPolicyAsync("print.reprint.approve");

            return new ActorInfo(userId, username, role, hasUnlimited, canViewCost, canManageTenant, canPublishTenant, canPersonal, canApprove);
        }

        [HttpGet("datasets")]
        [Authorize(Policy = "print.template.view")]
        public async Task<IActionResult> GetDatasets(
            [FromQuery] string? documentType = null,
            [FromQuery] string? templateKind = null)
        {
            var data = await _service.GetDatasetsAsync(documentType, templateKind);
            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpGet("templates")]
        [Authorize(Policy = "print.template.view")]
        public async Task<IActionResult> GetTemplates(
            [FromQuery] string? documentType = null,
            [FromQuery] string? templateKind = null,
            [FromQuery] string? industryCode = null,
            [FromQuery] bool onlyPublished = false)
        {
            var orgId = RequireOrgId();
            var actor = await ResolveActorAsync();
            var data = await _service.GetEffectiveTemplatesAsync(
                orgId, documentType, templateKind, industryCode, actor.UserId, onlyPublished, actor.CanManageTenantTemplates);
            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpGet("templates/{templateId:guid}")]
        [Authorize(Policy = "print.template.view")]
        public async Task<IActionResult> GetTemplateById(Guid templateId)
        {
            var orgId = RequireOrgId();
            var actor = await ResolveActorAsync();
            var data = await _service.GetTemplateByIdAsync(orgId, templateId, actor.UserId, actor.CanManageTenantTemplates);
            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpPost("templates/{sourceTemplateId:guid}/clone")]
        [Authorize(Policy = "staff.only")]
        [RequireFeature("MODULE_PRINT_DESIGNER")]
        public async Task<IActionResult> CloneTemplate(Guid sourceTemplateId, [FromBody] CloneTemplateRequest req)
        {
            var orgId = RequireOrgId();
            var actor = await ResolveActorAsync();
            var scope = string.IsNullOrWhiteSpace(req.ScopeLevel) ? "TENANT" : req.ScopeLevel.Trim().ToUpperInvariant();

            if (scope == "USER")
            {
                if (!actor.CanCustomizePersonal && !actor.CanManageTenantTemplates)
                    return Forbid();
                if (!actor.UserId.HasValue)
                    throw new BusinessException("Không xác định được UserId để tạo mẫu in cá nhân.");
            }
            else
            {
                if (!await HasPolicyAsync("print.template.create"))
                    return Forbid();
            }

            var ownerId = scope == "USER" ? actor.UserId : null;
            var data = await _service.CloneTemplateAsync(orgId, sourceTemplateId, req, ownerId, actor.Username);
            return Ok(ApiResponse<object>.Ok(data, "Đã nhân bản mẫu in thành bản nháp (DRAFT). Vui lòng tùy chỉnh và Xuất bản trước khi dùng in chính thức."));
        }

        [HttpPost("templates/{templateId:guid}/drafts")]
        [Authorize(Policy = "staff.only")]
        [RequireFeature("MODULE_PRINT_DESIGNER")]
        public async Task<IActionResult> CreateDraftVersion(Guid templateId, [FromBody] CreateDraftVersionRequest? req)
        {
            var orgId = RequireOrgId();
            var actor = await ResolveActorAsync();
            if (!actor.CanManageTenantTemplates && !actor.CanCustomizePersonal)
                return Forbid();

            var data = await _service.CreateDraftVersionAsync(
                orgId, templateId, req?.ChangeSummary, actor.UserId, actor.CanManageTenantTemplates, actor.Username);
            return Ok(ApiResponse<object>.Ok(data, "Đã tạo phiên bản nháp mới."));
        }

        [HttpPut("templates/{templateId:guid}/versions/{versionId:guid}")]
        [Authorize(Policy = "staff.only")]
        [RequireFeature("MODULE_PRINT_DESIGNER")]
        public async Task<IActionResult> SaveDraftVersion(
            Guid templateId, Guid versionId, [FromBody] SaveDraftVersionRequest req)
        {
            var orgId = RequireOrgId();
            var actor = await ResolveActorAsync();
            if (!actor.CanManageTenantTemplates && !actor.CanCustomizePersonal)
                return Forbid();

            var data = await _service.SaveDraftVersionAsync(
                orgId, templateId, versionId, req, actor.UserId, actor.CanManageTenantTemplates, actor.Username);
            return Ok(ApiResponse<object>.Ok(data, "Đã lưu bản nháp mẫu in."));
        }

        [HttpPost("templates/{templateId:guid}/versions/{versionId:guid}/publish")]
        [Authorize(Policy = "staff.only")]
        [RequireFeature("MODULE_PRINT_DESIGNER")]
        public async Task<IActionResult> PublishVersion(
            Guid templateId, Guid versionId, [FromBody] PublishVersionRequest? req)
        {
            var orgId = RequireOrgId();
            var actor = await ResolveActorAsync();
            if (!actor.CanPublishTenantTemplates && !actor.CanCustomizePersonal)
                return Forbid();

            var data = await _service.PublishVersionAsync(
                orgId, templateId, versionId, req?.SetAsDefault ?? false, actor.UserId, actor.CanPublishTenantTemplates, actor.Username);
            return Ok(ApiResponse<object>.Ok(data, "Đã xuất bản chính thức phiên bản mẫu in."));
        }

        [HttpGet("resolve")]
        [Authorize(Policy = "print.document.preview")]
        public async Task<IActionResult> ResolveTemplate(
            [FromQuery] string documentType = "SALES_ORDER",
            [FromQuery] string? industryCode = null,
            [FromQuery] string? workstationCode = null,
            [FromQuery] string? branchCode = null,
            [FromQuery] string? warehouseRef = null)
        {
            var orgId = RequireOrgId();
            var actor = await ResolveActorAsync();
            var effectiveBranch = branchCode ?? Request.Headers["X-Branch-Code"].FirstOrDefault();
            var data = await _service.ResolveForActorAsync(
                orgId, actor.UserId, actor.RoleCode, documentType, industryCode, workstationCode, effectiveBranch, warehouseRef);
            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpGet("preferences/me")]
        [Authorize(Policy = "print.document.preview")]
        public async Task<IActionResult> GetMyPreferences()
        {
            var orgId = RequireOrgId();
            var actor = await ResolveActorAsync();
            if (!actor.UserId.HasValue)
                throw new BusinessException("Không xác định được UserId hiện tại.");
            var data = await _service.GetUserPreferencesAsync(orgId, actor.UserId.Value);
            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpPut("preferences/me/{documentType}")]
        [Authorize(Policy = "print.document.preview")]
        public async Task<IActionResult> UpsertMyPreference(string documentType, [FromBody] UpsertUserPreferenceRequest req)
        {
            var orgId = RequireOrgId();
            var actor = await ResolveActorAsync();
            if (!actor.UserId.HasValue)
                throw new BusinessException("Không xác định được UserId hiện tại.");
            var data = await _service.UpsertUserPreferenceAsync(orgId, actor.UserId.Value, documentType, req, actor.Username);
            return Ok(ApiResponse<object>.Ok(data, "Đã lưu mẫu in mặc định cá nhân của bạn."));
        }

        [HttpDelete("preferences/me/{documentType}")]
        [Authorize(Policy = "print.document.preview")]
        public async Task<IActionResult> DeleteMyPreference(string documentType)
        {
            var orgId = RequireOrgId();
            var actor = await ResolveActorAsync();
            if (!actor.UserId.HasValue)
                throw new BusinessException("Không xác định được UserId hiện tại.");
            var count = await _service.DeleteUserPreferenceAsync(orgId, actor.UserId.Value, documentType);
            return Ok(ApiResponse<object>.Ok(new { deleted = count }, "Đã đặt lại về mẫu mặc định của cửa hàng/định tuyến."));
        }

        [HttpGet("routing-rules")]
        [Authorize(Policy = "print.template.view")]
        public async Task<IActionResult> GetRoutingRules()
        {
            var orgId = RequireOrgId();
            var data = await _service.GetRoutingRulesAsync(orgId);
            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpPost("routing-rules")]
        [Authorize(Policy = "print.routing.manage")]
        public async Task<IActionResult> UpsertRoutingRule([FromBody] UpsertRoutingRuleRequest req)
        {
            var orgId = RequireOrgId();
            var data = await _service.UpsertRoutingRuleAsync(orgId, req);
            return Ok(ApiResponse<object>.Ok(data, "Đã lưu quy tắc định tuyến mẫu in."));
        }

        [HttpDelete("routing-rules/{ruleId:guid}")]
        [Authorize(Policy = "print.routing.manage")]
        public async Task<IActionResult> DeleteRoutingRule(Guid ruleId)
        {
            var orgId = RequireOrgId();
            await _service.DeleteRoutingRuleAsync(orgId, ruleId);
            return Ok(ApiResponse<object>.Ok(new { ruleId, deleted = true }, "Đã xóa quy tắc định tuyến."));
        }

        [HttpGet("policies")]
        [Authorize(Policy = "print.template.view")]
        public async Task<IActionResult> GetPolicies()
        {
            var orgId = RequireOrgId();
            var data = await _service.GetPoliciesByOrgAsync(orgId);
            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpPut("policies/{documentType}")]
        [Authorize(Policy = "print.policy.manage")]
        public async Task<IActionResult> UpsertPolicy(string documentType, [FromBody] UpsertPrintPolicyRequest req)
        {
            var orgId = RequireOrgId();
            var actor = await ResolveActorAsync();
            var data = await _service.UpsertPolicyAsync(orgId, documentType, req, actor.Username);
            return Ok(ApiResponse<object>.Ok(data, "Đã cập nhật chính sách kiểm soát in ấn."));
        }

        [HttpPost("preview")]
        [Authorize(Policy = "print.document.preview")]
        public async Task<IActionResult> Preview([FromBody] PrintPreviewRequest req)
        {
            var orgId = RequireOrgId();
            var actor = await ResolveActorAsync();
            var data = await _service.PreviewAsync(orgId, req, actor.UserId, actor.Username, actor.CanViewCost, actor.CanManageTenantTemplates);
            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpPost("jobs")]
        [Authorize(Policy = "print.document.print")]
        public async Task<IActionResult> ExecutePrintJob([FromBody] ExecutePrintJobRequest req)
        {
            var orgId = RequireOrgId();
            var actor = await ResolveActorAsync();

            if ((!req.IdempotencyKey.HasValue || req.IdempotencyKey.Value == Guid.Empty)
                && Request.Headers.TryGetValue("Idempotency-Key", out var hdr)
                && Guid.TryParse(hdr.FirstOrDefault(), out var parsedKey))
            {
                req.IdempotencyKey = parsedKey;
            }

            if (string.IsNullOrWhiteSpace(req.BranchCode))
                req.BranchCode = Request.Headers["X-Branch-Code"].FirstOrDefault();

            var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            var result = await _service.ExecutePrintJobAsync(
                orgId, req, actor.UserId, actor.Username, actor.RoleCode, actor.HasUnlimitedReprint, actor.CanViewCost, ip);

            var msg = result.RequiresApproval
                ? $"Lệnh in {result.PrintJobNo} vượt ngưỡng in không cần duyệt — đã chuyển Quản lý phê duyệt."
                : $"Đã phát hành lệnh in {result.PrintJobNo} (Lần in thứ {result.PrintSequenceNo}).";

            return Ok(ApiResponse<ExecutePrintJobResponse>.Ok(result, msg));
        }

        [HttpPost("jobs/{printJobId:guid}/decide-reprint")]
        [Authorize(Policy = "print.reprint.approve")]
        public async Task<IActionResult> DecideReprint(Guid printJobId, [FromBody] DecideReprintRequest req)
        {
            var orgId = RequireOrgId();
            var actor = await ResolveActorAsync();
            var data = await _service.DecideReprintAsync(orgId, printJobId, req, actor.UserId, actor.Username);
            return Ok(ApiResponse<object>.Ok(data, "Đã xử lý phê duyệt in lại."));
        }

        [HttpPost("jobs/{printJobId:guid}/release")]
        [Authorize(Policy = "print.document.print")]
        public async Task<IActionResult> ReleaseApprovedJob(Guid printJobId)
        {
            var orgId = RequireOrgId();
            var actor = await ResolveActorAsync();
            var data = await _service.ReleaseApprovedPrintJobAsync(
                orgId, printJobId, actor.UserId, actor.Username, actor.CanApproveReprint, actor.CanViewCost);
            return Ok(ApiResponse<ExecutePrintJobResponse>.Ok(data, $"Đã xuất bản in lệnh được duyệt {data.PrintJobNo} (Lần #{data.PrintSequenceNo})."));
        }

        [HttpGet("audit-logs")]
        [Authorize(Policy = "print.audit.view")]
        public async Task<IActionResult> GetAuditLogs(
            [FromQuery] string? documentType = null,
            [FromQuery] string? documentNo = null,
            [FromQuery] string? actorUsername = null,
            [FromQuery] string? jobStatus = null,
            [FromQuery] bool onlyReprints = false,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            var orgId = RequireOrgId();
            var data = await _service.GetAuditPagedAsync(orgId, documentType, documentNo, actorUsername, jobStatus, onlyReprints, page, pageSize);
            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpGet("documents/{documentType}/{documentId}/history")]
        [Authorize(Policy = "print.document.preview")]
        public async Task<IActionResult> GetDocumentHistory(string documentType, string documentId)
        {
            var orgId = RequireOrgId();
            var data = await _service.GetDocumentHistoryAsync(orgId, documentType, documentId);
            return Ok(ApiResponse<object>.Ok(data));
        }

        // DEF-V11-001: Khoa cung print.audit.view + OrganizationId cua caller
        [HttpGet("verify/{verificationCode}")]
        [Authorize(Policy = "print.audit.view")]
        public async Task<IActionResult> VerifyPrintCode(string verificationCode)
        {
            var orgId = RequireOrgId();
            var data = await _service.VerifyByCodeAsync(orgId, verificationCode);
            return Ok(ApiResponse<object>.Ok(data, "Chứng từ in hợp lệ và khớp dữ liệu kiểm toán doanh nghiệp."));
        }

        [HttpGet("printers")]
        [Authorize(Policy = "print.template.view")]
        public async Task<IActionResult> GetPrinters()
        {
            var orgId = RequireOrgId();
            var data = await _service.GetPrintersByOrgAsync(orgId);
            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpPost("printers")]
        [Authorize(Policy = "print.printer.manage")]
        public async Task<IActionResult> UpsertPrinter([FromBody] UpsertPrinterRequest req)
        {
            var orgId = RequireOrgId();
            var data = await _service.UpsertPrinterAsync(orgId, req);
            return Ok(ApiResponse<object>.Ok(data, "Đã lưu cấu hình máy in."));
        }
    }
}
