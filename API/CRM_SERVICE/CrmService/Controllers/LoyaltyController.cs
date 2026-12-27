using System.Security.Claims;
using CrmService.Models;
using CrmService.Services;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CrmService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [RequireFeature("MODULE_ECOSYSTEM")]
    public class LoyaltyController : ControllerBase
    {
        private readonly CrmAppService _service;
        private readonly CurrentUserContext _current;

        public LoyaltyController(CrmAppService service, CurrentUserContext current)
        {
            _service = service;
            _current = current;
        }

        /// <summary>
        /// Vá P0-1 Horizontal IDOR: CUSTOMER chỉ được xem ví điểm của chính mình;
        /// chỉ STAFF có quyền 'crm.loyalty.view' mới được tra cứu theo identityRef bất kỳ.
        /// </summary>
        [HttpGet("ecosystem/{ecosystemId:guid}/wallet")]
        [Authorize]
        public async Task<IActionResult> GetEcosystemWallet(Guid ecosystemId, [FromQuery] string? identityRef = null)
        {
            var myIdentity = _current.Username ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
            var canViewOthers = !_current.IsCustomer && _current.HasPermission("crm.loyalty.view");

            if (!string.IsNullOrWhiteSpace(identityRef)
                && !canViewOthers
                && !string.Equals(identityRef.Trim(), myIdentity, StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }

            var effectiveRef = canViewOthers && !string.IsNullOrWhiteSpace(identityRef)
                ? identityRef.Trim()
                : myIdentity;

            if (string.IsNullOrWhiteSpace(effectiveRef))
                return BadRequest(ApiResponse<object>.Fail("Không xác định được định danh thành viên (CustomerIdentityRef)."));

            var data = await _service.GetEcosystemWalletAsync(ecosystemId, effectiveRef);
            return Ok(ApiResponse<object>.Ok(data, "Lấy ví điểm hệ sinh thái (Ecosystem Loyalty) thành công."));
        }

        /// <summary>
        /// Vá P0-1 Financial Exploit: Chặn tuyệt đối CUSTOMER tự cộng điểm (+PointsDelta) hoặc đổi điểm của người khác!
        /// Chỉ STAFF/SYSTEM có quyền 'crm.loyalty.view' hoặc 'internal.system' mới được cộng điểm.
        /// </summary>
        [HttpPost("ecosystem/transact")]
        [Authorize]
        public async Task<IActionResult> TransactEcosystem([FromBody] EcosystemLoyaltyTransactRequest request)
        {
            var canManageLoyalty = !_current.IsCustomer && (_current.HasPermission("crm.loyalty.view") || _current.HasPermission("internal.system"));

            if (!canManageLoyalty)
            {
                // Khách hàng không bao giờ được tự cộng điểm (PointsDelta >= 0) hoặc dùng ví của người khác
                if (request.PointsDelta >= 0)
                    return Forbid();

                var myIdentity = _current.Username ?? string.Empty;
                if (!string.Equals(request.CustomerIdentityRef?.Trim(), myIdentity, StringComparison.OrdinalIgnoreCase))
                    return Forbid();
            }

            var res = await _service.TransactEcosystemLoyaltyAsync(request);
            return Ok(ApiResponse<object>.Ok(res, "Giao dịch điểm hệ sinh thái thành công."));
        }

        [HttpGet("ecosystem/{ecosystemId:guid}/settlement")]
        [Authorize(Policy = "crm.loyalty.view")]
        public async Task<IActionResult> GetEcosystemSettlement(Guid ecosystemId)
        {
            var rows = await _service.GetEcosystemSettlementAsync(ecosystemId);
            return Ok(ApiResponse<IEnumerable<dynamic>>.Ok(rows, "Lấy báo cáo đối soát & bù trừ công nợ điểm liên chuỗi thành công."));
        }
    }
}
