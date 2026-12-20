using CrmService.Models;
using CrmService.Services;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Security;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace CrmService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CustomersController : ControllerBase
    {
        private readonly CrmAppService _service;
        private readonly TenantContext _tenant;
        private readonly IConfiguration _config;

        public CustomersController(CrmAppService service, TenantContext tenant, IConfiguration config)
        {
            _service = service;
            _tenant = tenant;
            _config = config;
        }

        [HttpGet("groups")]
        [Authorize(Policy = "crm.customers.view")]
        public async Task<IActionResult> GetGroups([FromQuery] bool includeInactive = false)
        {
            var data = await _service.GetCustomerGroupsAsync(includeInactive);
            return Ok(ApiResponse<IEnumerable<dynamic>>.Ok(data, "Lấy danh mục khách hàng thành công."));
        }

        [HttpPost("groups")]
        [Authorize(Policy = "crm.customers.create")]
        public async Task<IActionResult> CreateGroup([FromBody] CreateCustomerGroupRequest request)
        {
            var groupId = await _service.CreateCustomerGroupAsync(request);
            return Ok(ApiResponse<object>.Ok(new { groupId }, "Tạo danh mục khách hàng thành công."));
        }

        [HttpPut("groups/{groupId:guid}")]
        [Authorize(Policy = "crm.customers.create")]
        public async Task<IActionResult> UpdateGroup(Guid groupId, [FromBody] UpdateCustomerGroupRequest request)
        {
            await _service.UpdateCustomerGroupAsync(groupId, request);
            return Ok(ApiResponse<object>.Ok(new { groupId }, "Cập nhật danh mục khách hàng thành công."));
        }

        [HttpGet]
        [Authorize(Policy = "crm.customers.view")]
        public async Task<IActionResult> GetPaged(
            [FromQuery] string? search = null,
            [FromQuery] Guid? groupId = null,
            [FromQuery] Guid? organizationId = null,
            [FromQuery] string? customerType = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 50)
        {
            // Vá P1-4: Ưu tiên tuyệt đối _tenant.OrganizationId từ JWT, chống giả mạo query ?organizationId=
            var paged = await _service.GetCustomersPagedAsync(search, groupId, _tenant.OrganizationId ?? organizationId, customerType, page, pageSize);
            return Ok(ApiResponse<PagedResult<dynamic>>.Ok(paged, "Lấy danh sách khách hàng thành công."));
        }

        [HttpGet("lookup-identity")]
        [Authorize(Policy = "crm.customers.view")]
        public async Task<IActionResult> LookupByIdentity(
            [FromQuery] string? identityNo = null,
            [FromQuery] string? phone = null)
        {
            var orgId = _tenant.OrganizationId ?? Guid.Empty;
            var customer = await _service.LookupCustomerByIdentityAsync(orgId, identityNo, phone);
            return Ok(ApiResponse<object?>.Ok(customer, customer == null
                ? "Không tìm thấy khách hàng trùng CCCD/SĐT."
                : "Tìm thấy hồ sơ khách hàng khớp CCCD/SĐT."));
        }

        [HttpPost]
        [Authorize(Policy = "crm.customers.create")]
        public async Task<IActionResult> Create([FromBody] CreateCustomerRequest request)
        {
            var (customerId, customerCode) = await _service.CreateCustomerAsync(request, _tenant.OrganizationId);
            return Ok(ApiResponse<object>.Ok(new { customerId, customerCode }, $"Tạo khách hàng ({customerCode}) thành công."));
        }

        /// <summary>
        /// H3 (BUG-LIVE-003): Endpoint nội bộ S2S fail-closed xác thực X-Internal-Service-Key để IdentityService đồng bộ
        /// khách hàng tự đăng ký Storefront vào CRM (idempotent theo OrganizationId + Phone, tự sinh mã KH-xxxxxx).
        /// </summary>
        [HttpPost("internal/sync-storefront")]
        [AllowAnonymous]
        public async Task<IActionResult> SyncStorefrontCustomer([FromBody] SyncStorefrontCustomerRequest request)
        {
            var providedKey = Request.Headers[InternalServiceKeyGuard.HeaderName].FirstOrDefault();
            if (!InternalServiceKeyGuard.IsValid(providedKey, _config))
            {
                return Unauthorized(ApiResponse<object>.Fail("Không có quyền truy cập endpoint đồng bộ nội bộ.", ErrorCodes.Unauthorized));
            }

            if (request.OrganizationId == Guid.Empty && _tenant.OrganizationId.HasValue)
                request.OrganizationId = _tenant.OrganizationId.Value;

            var (customerId, customerCode, isCreated) = await _service.SyncStorefrontCustomerAsync(request);
            return Ok(ApiResponse<object>.Ok(
                new { customerId, customerCode, isCreated },
                isCreated ? $"Đồng bộ mới khách hàng Storefront ({customerCode}) thành công." : $"Đã khớp khách hàng CRM hiện có ({customerCode})."));
        }

        [HttpPut("{customerId:guid}")]
        [Authorize(Policy = "crm.customers.create")]
        public async Task<IActionResult> Update(Guid customerId, [FromBody] UpdateCustomerRequest request)
        {
            await _service.UpdateCustomerAsync(customerId, request);
            return Ok(ApiResponse<object>.Ok(new { customerId }, "Cập nhật khách hàng thành công."));
        }

        [HttpPost("{customerId:guid}/loyalty")]
        [Authorize(Policy = "crm.loyalty.view")]
        public async Task<IActionResult> AdjustLoyalty(Guid customerId, [FromBody] AdjustLoyaltyRequest request)
        {
            var wallet = await _service.AdjustLoyaltyAsync(customerId, request);
            return Ok(ApiResponse<object>.Ok(wallet, "Cập nhật điểm tích lũy thành công."));
        }

        [HttpGet("debts")]
        [Authorize(Policy = "crm.debt.view")]
        public async Task<IActionResult> GetDebts([FromQuery] string? status = null)
        {
            var debts = await _service.GetDebtsAsync(status);
            return Ok(ApiResponse<IEnumerable<dynamic>>.Ok(debts, "Lấy danh sách công nợ khách hàng thành công."));
        }

        [HttpPost("debts/{debtId:guid}/pay")]
        [Authorize(Policy = "crm.debt.view")]
        public async Task<IActionResult> PayDebt(Guid debtId, [FromBody] PayDebtRequest request)
        {
            var res = await _service.PayDebtAsync(debtId, request.PayAmount);
            return Ok(ApiResponse<object>.Ok(res, "Thu hồi công nợ thành công."));
        }

        [HttpGet("me/addresses")]
        [Authorize]
        public async Task<IActionResult> GetMyAddresses()
        {
            var orgId = _tenant.OrganizationId ?? Guid.Empty;
            var custRef = User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? string.Empty;
            var rows = await _service.GetMyAddressesAsync(orgId, custRef);
            return Ok(ApiResponse<IReadOnlyList<dynamic>>.Ok(rows, "Lấy sổ địa chỉ thành công."));
        }

        [HttpPost("me/addresses")]
        [Authorize]
        public async Task<IActionResult> UpsertMyAddress([FromBody] UpsertCustomerAddressRequest request)
        {
            var orgId = _tenant.OrganizationId ?? Guid.Empty;
            var custRef = User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? string.Empty;
            var saved = await _service.UpsertMyAddressAsync(orgId, custRef, request);
            return Ok(ApiResponse<object?>.Ok(saved, "Lưu địa chỉ giao hàng thành công."));
        }

        [HttpDelete("me/addresses/{addressId:guid}")]
        [Authorize]
        public async Task<IActionResult> DeleteMyAddress(Guid addressId)
        {
            var orgId = _tenant.OrganizationId ?? Guid.Empty;
            var custRef = User.Identity?.Name ?? User.FindFirst("sub")?.Value ?? string.Empty;
            var affected = await _service.DeleteMyAddressAsync(orgId, custRef, addressId);
            return Ok(ApiResponse<object>.Ok(new { affected }, "Đã xóa địa chỉ giao hàng."));
        }
    }
}
