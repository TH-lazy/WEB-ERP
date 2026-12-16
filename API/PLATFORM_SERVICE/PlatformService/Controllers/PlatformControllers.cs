using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PlatformService.Models;
using PlatformService.Services;

namespace PlatformService.Controllers
{
    [ApiController]
    [Route("api/notifications")]
    public class NotificationsController : ControllerBase
    {
        private readonly PlatformAppService _service;
        private readonly TenantContext _tenant;

        public NotificationsController(PlatformAppService service, TenantContext tenant)
        {
            _service = service;
            _tenant = tenant;
        }

        [HttpGet]
        [Authorize(Policy = "platform.notifications.view")]
        public async Task<IActionResult> GetPaged(
            [FromQuery] Guid? organizationId = null,
            [FromQuery] bool onlyUnread = false,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            var orgId = _tenant.OrganizationId ?? organizationId;
            var data = await _service.GetNotificationsPagedAsync(orgId, onlyUnread, page, pageSize);
            return Ok(ApiResponse<object>.Ok(data));
        }

        [HttpPost("events")]
        [Authorize(Policy = "internal.system")]
        public async Task<IActionResult> ReceiveEvent([FromBody] NotificationEventRequest req)
        {
            if (req.OrganizationId == Guid.Empty && _tenant.OrganizationId.HasValue)
                req.OrganizationId = _tenant.OrganizationId.Value;
            var res = await _service.CreateNotificationIdempotentAsync(req);
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã tiếp nhận thông báo nền tảng."));
        }

        [HttpPost("{id:guid}/read")]
        [Authorize(Policy = "platform.notifications.view")]
        public async Task<IActionResult> MarkRead(Guid id)
        {
            var count = await _service.MarkNotificationReadAsync(id, null);
            return Ok(ApiResponse<object>.Ok(new { affected = count }, "Đã đánh dấu đã đọc."));
        }

        [HttpPost("read-all")]
        [Authorize(Policy = "platform.notifications.view")]
        public async Task<IActionResult> MarkAllRead([FromQuery] Guid? organizationId = null)
        {
            var orgId = _tenant.OrganizationId ?? organizationId;
            var count = await _service.MarkNotificationReadAsync(null, orgId);
            return Ok(ApiResponse<object>.Ok(new { affected = count }, "Đã đánh dấu đã đọc toàn bộ."));
        }
    }

    [ApiController]
    [Route("api/files")]
    public class FilesController : ControllerBase
    {
        private readonly PlatformAppService _service;
        private readonly TenantContext _tenant;

        public FilesController(PlatformAppService service, TenantContext tenant)
        {
            _service = service;
            _tenant = tenant;
        }

        [HttpGet]
        [Authorize(Policy = "platform.files.manage")]
        public async Task<IActionResult> GetPaged(
            [FromQuery] Guid? organizationId = null,
            [FromQuery] string? category = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            var orgId = _tenant.OrganizationId ?? organizationId;
            var paged = await _service.GetFilesPagedAsync(orgId, category, page, pageSize);
            return Ok(ApiResponse<object>.Ok(paged));
        }

        [HttpPost("upload")]
        [Authorize(Policy = "platform.files.manage")]
        [RequestSizeLimit(10 * 1024 * 1024)]
        public async Task<IActionResult> Upload(
            IFormFile file,
            [FromForm] string category = "DOCUMENT",
            [FromForm] string? referenceType = null,
            [FromForm] string? referenceId = null)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu ngữ cảnh OrganizationId hợp lệ.", ErrorCodes.ValidationError));
            var actor = User.Identity?.Name ?? "admin";
            var saved = await _service.UploadFileAsync(_tenant.OrganizationId.Value, file, category, referenceType, referenceId, actor);
            return Ok(ApiResponse<StoredFileDto>.Ok(saved, "Tải lên tệp thành công."));
        }

        [HttpGet("{id:guid}/download")]
        [Authorize(Policy = "platform.files.manage")]
        public async Task<IActionResult> Download(Guid id)
        {
            var (meta, fullPath) = await _service.ResolveFileForDownloadAsync(id);
            if (_tenant.OrganizationId.HasValue && meta.OrganizationId != _tenant.OrganizationId.Value)
                return Forbid();
            return PhysicalFile(fullPath, meta.ContentType, meta.OriginalFileName);
        }

        [HttpDelete("{id:guid}")]
        [Authorize(Policy = "platform.files.manage")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var affected = await _service.SoftDeleteFileAsync(id, _tenant.OrganizationId);
            return Ok(ApiResponse<object>.Ok(new { affected }, "Đã xóa tệp khỏi kho lưu trữ."));
        }
    }

    [ApiController]
    [Route("api/subscriptions")]
    public class SubscriptionsController : ControllerBase
    {
        private readonly PlatformAppService _service;
        private readonly TenantContext _tenant;

        public SubscriptionsController(PlatformAppService service, TenantContext tenant)
        {
            _service = service;
            _tenant = tenant;
        }

        [HttpGet("plans")]
        [AllowAnonymous]
        public async Task<IActionResult> GetPlans()
        {
            var plans = await _service.GetPlansAsync();
            return Ok(ApiResponse<object>.Ok(plans));
        }

        [HttpGet("current")]
        [Authorize(Policy = "platform.subscriptions.manage")]
        public async Task<IActionResult> GetCurrent([FromQuery] Guid? organizationId = null)
        {
            var orgId = _tenant.OrganizationId ?? organizationId;
            if (!orgId.HasValue || orgId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var sub = await _service.GetSubscriptionByOrgAsync(orgId.Value);
            return Ok(ApiResponse<object>.Ok(sub ?? new { }));
        }

        [HttpPost("change-plan")]
        [Authorize(Policy = "platform.subscriptions.manage")]
        public async Task<IActionResult> ChangePlan([FromBody] ChangePlanRequest req)
        {
            var orgId = _tenant.OrganizationId ?? req.OrganizationId;
            if (!orgId.HasValue || orgId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var updated = await _service.ChangePlanAsync(orgId.Value, req);
            return Ok(ApiResponse<object>.Ok(updated ?? new { }, "Đã chuyển đổi gói thuê bao SaaS thành công."));
        }
    }

    [ApiController]
    [Route("api/workflows")]
    [RequireFeature("MODULE_WORKFLOW")]
    public class WorkflowsController : ControllerBase
    {
        private readonly PlatformAppService _service;
        private readonly TenantContext _tenant;

        public WorkflowsController(PlatformAppService service, TenantContext tenant)
        {
            _service = service;
            _tenant = tenant;
        }

        [HttpGet("definitions")]
        [Authorize(Policy = "platform.workflows.view")]
        public async Task<IActionResult> GetDefinitions()
        {
            var defs = await _service.GetWorkflowDefinitionsAsync();
            return Ok(ApiResponse<object>.Ok(defs));
        }

        [HttpGet("requests")]
        [Authorize(Policy = "platform.workflows.view")]
        public async Task<IActionResult> GetRequests(
            [FromQuery] Guid? organizationId = null,
            [FromQuery] string? status = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            var orgId = _tenant.OrganizationId ?? organizationId;
            var paged = await _service.GetApprovalsPagedAsync(orgId, status, page, pageSize);
            return Ok(ApiResponse<object>.Ok(paged));
        }

        [HttpPost("requests")]
        [Authorize(Policy = "platform.workflows.view")]
        public async Task<IActionResult> Submit([FromBody] SubmitApprovalRequest req)
        {
            var orgId = _tenant.OrganizationId ?? req.OrganizationId;
            if (!orgId.HasValue || orgId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            req.RequestedBy ??= User.Identity?.Name ?? "admin";
            var created = await _service.SubmitApprovalAsync(orgId.Value, req);
            return Ok(ApiResponse<object>.Ok(created ?? new { }, "Đã gửi yêu cầu phê duyệt."));
        }

        [HttpPost("requests/{id:guid}/decide")]
        [Authorize(Policy = "platform.workflows.approve")]
        public async Task<IActionResult> Decide(Guid id, [FromBody] DecideApprovalRequest req)
        {
            req.Actor ??= User.Identity?.Name ?? "manager";
            var jwtRoles = User.Claims
                .Where(c => c.Type == System.Security.Claims.ClaimTypes.Role || string.Equals(c.Type, "role", StringComparison.OrdinalIgnoreCase))
                .Select(c => c.Value)
                .Where(v => !string.IsNullOrWhiteSpace(v))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            req.ApproverRolesCsv = string.Join(",", jwtRoles);
            var res = await _service.DecideApprovalAsync(id, req);
            return Ok(ApiResponse<object>.Ok(res ?? new { }, "Đã ghi nhận quyết định phê duyệt."));
        }
    }
}
