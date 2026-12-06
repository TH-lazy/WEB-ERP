using System.Security.Claims;
using ERP.BuildingBlocks.Common;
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

        public PrintManagementController(PrintAppService service, TenantContext tenant)
        {
            _service = service;
            _tenant = tenant;
        }

        private Guid RequireOrgId()
        {
            if (_tenant.OrganizationId.HasValue && _tenant.OrganizationId.Value != Guid.Empty)
                return _tenant.OrganizationId.Value;

            var claimOrg = User.FindFirstValue("org_id");
            if (Guid.TryParse(claimOrg, out var parsed) && parsed != Guid.Empty)
                return parsed;

            throw new ERP.BuildingBlocks.Exceptions.BusinessException("Thiếu ngữ cảnh doanh nghiệp (OrganizationId) hợp lệ.");
        }

        private (Guid? UserId, string Username, string? RoleCode, bool HasUnlimitedReprint, bool CanViewCost) ResolveActor()
        {
            var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            Guid? userId = Guid.TryParse(rawId, out var g) ? g : null;
            var username = User.Identity?.Name ?? User.FindFirstValue("unique_name") ?? "admin";
            var role = User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("role");
            var perms = User.FindAll("perm").Select(c => c.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var denied = User.FindAll("perm_deny").Select(c => c.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);

            bool hasUnlimited = perms.Contains("print.document.reprint_unlimited") && !denied.Contains("print.document.reprint_unlimited");
            bool canViewCost = perms.Contains("product.products.view_cost") && !denied.Contains("product.products.view_cost");
            return (userId, username, role, hasUnlimited, canViewCost);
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
            [FromQuery] string? industryCode = null)
        {
            var orgId = RequireOrgId();
            var data = await _service.GetEffectiveTemplatesAsync(orgId, documentType, templateKind, industryCode);
            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpGet("templates/{templateId:guid}")]
        [Authorize(Policy = "print.template.view")]
        public async Task<IActionResult> GetTemplateById(Guid templateId)
        {
            var orgId = RequireOrgId();
            var data = await _service.GetTemplateByIdAsync(orgId, templateId);
            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpPost("templates/{sourceTemplateId:guid}/clone")]
        [Authorize(Policy = "print.template.create")]
        public async Task<IActionResult> CloneTemplate(Guid sourceTemplateId, [FromBody] CloneTemplateRequest req)
        {
            var orgId = RequireOrgId();
            var actor = ResolveActor();
            var data = await _service.CloneTemplateAsync(orgId, sourceTemplateId, req, actor.Username);
            return Ok(ApiResponse<object>.Ok(data, "Đã nhân bản mẫu in tùy biến thành công."));
        }

        [HttpPost("templates/{templateId:guid}/drafts")]
        [Authorize(Policy = "print.template.update")]
        public async Task<IActionResult> CreateDraftVersion(Guid templateId, [FromBody] CreateDraftVersionRequest? req)
        {
            var orgId = RequireOrgId();
            var actor = ResolveActor();
            var data = await _service.CreateDraftVersionAsync(orgId, templateId, req?.ChangeSummary, actor.Username);
            return Ok(ApiResponse<object>.Ok(data, "Đã tạo phiên bản nháp mới."));
        }

        [HttpPut("templates/{templateId:guid}/versions/{versionId:guid}")]
        [Authorize(Policy = "print.template.update")]
        public async Task<IActionResult> SaveDraftVersion(
            Guid templateId, Guid versionId, [FromBody] SaveDraftVersionRequest req)
        {
            var orgId = RequireOrgId();
            var actor = ResolveActor();
            var data = await _service.SaveDraftVersionAsync(orgId, templateId, versionId, req, actor.Username);
            return Ok(ApiResponse<object>.Ok(data, "Đã lưu bản nháp mẫu in."));
        }

        [HttpPost("templates/{templateId:guid}/versions/{versionId:guid}/publish")]
        [Authorize(Policy = "print.template.publish")]
        public async Task<IActionResult> PublishVersion(
            Guid templateId, Guid versionId, [FromBody] PublishVersionRequest? req)
        {
            var orgId = RequireOrgId();
            var actor = ResolveActor();
            var data = await _service.PublishVersionAsync(orgId, templateId, versionId, req?.SetAsDefault ?? false, actor.Username);
            return Ok(ApiResponse<object>.Ok(data, "Đã xuất bản chính thức phiên bản mẫu in."));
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
            var actor = ResolveActor();
            var data = await _service.UpsertPolicyAsync(orgId, documentType, req, actor.Username);
            return Ok(ApiResponse<object>.Ok(data, "Đã cập nhật chính sách kiểm soát in ấn."));
        }

        [HttpPost("preview")]
        [Authorize(Policy = "print.document.preview")]
        public async Task<IActionResult> Preview([FromBody] PrintPreviewRequest req)
        {
            var orgId = RequireOrgId();
            var actor = ResolveActor();
            var data = await _service.PreviewAsync(orgId, req, actor.Username, actor.CanViewCost);
            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpPost("jobs")]
        [Authorize(Policy = "print.document.print")]
        public async Task<IActionResult> ExecutePrintJob([FromBody] ExecutePrintJobRequest req)
        {
            var orgId = RequireOrgId();
            var actor = ResolveActor();

            if ((!req.IdempotencyKey.HasValue || req.IdempotencyKey.Value == Guid.Empty)
                && Request.Headers.TryGetValue("Idempotency-Key", out var hdr)
                && Guid.TryParse(hdr.FirstOrDefault(), out var parsedKey))
            {
                req.IdempotencyKey = parsedKey;
            }

            var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            var result = await _service.ExecutePrintJobAsync(
                orgId, req, actor.UserId, actor.Username, actor.RoleCode, actor.HasUnlimitedReprint, actor.CanViewCost, ip);

            var msg = result.RequiresApproval
                ? $"Lệnh in {result.PrintJobNo} vượt ngưỡng in miễn phí — đã chuyển Quản lý phê duyệt."
                : $"Đã phát hành lệnh in {result.PrintJobNo} (Lần in thứ {result.PrintSequenceNo}).";

            return Ok(ApiResponse<ExecutePrintJobResponse>.Ok(result, msg));
        }

        [HttpPost("jobs/{printJobId:guid}/decide-reprint")]
        [Authorize(Policy = "print.reprint.approve")]
        public async Task<IActionResult> DecideReprint(Guid printJobId, [FromBody] DecideReprintRequest req)
        {
            var orgId = RequireOrgId();
            var actor = ResolveActor();
            var data = await _service.DecideReprintAsync(orgId, printJobId, req, actor.UserId, actor.Username);
            return Ok(ApiResponse<object>.Ok(data, "Đã xử lý phê duyệt in lại."));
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

        [HttpGet("verify/{verificationCode}")]
        [Authorize]
        public async Task<IActionResult> VerifyPrintCode(string verificationCode)
        {
            var data = await _service.VerifyByCodeAsync(verificationCode);
            return Ok(ApiResponse<object>.Ok(data, "Chứng từ in hợp lệ và khớp dữ liệu kiểm toán ERP."));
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
