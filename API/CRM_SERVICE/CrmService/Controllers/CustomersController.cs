using CrmService.Models;
using CrmService.Services;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CrmService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CustomersController : ControllerBase
    {
        private readonly CrmAppService _service;
        private readonly TenantContext _tenant;

        public CustomersController(CrmAppService service, TenantContext tenant)
        {
            _service = service;
            _tenant = tenant;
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
    }
}
