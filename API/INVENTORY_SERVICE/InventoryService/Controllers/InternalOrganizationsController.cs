using System.Data;
using Dapper;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Security;
using InventoryService.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InventoryService.Controllers
{
    public class InternalOrgProvisionRequest
    {
        public Guid OrganizationId { get; set; }
        public string OrganizationCode { get; set; } = string.Empty;
        public string OrganizationName { get; set; } = string.Empty;
        public string? WarehouseCode { get; set; }
        public string? AddressLine { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Actor { get; set; }
    }

    [ApiController]
    [Route("api/internal/organizations")]
    public class InternalOrganizationsController : ControllerBase
    {
        private readonly InventoryDbContext _db;
        private readonly IConfiguration _config;

        public InternalOrganizationsController(InventoryDbContext db, IConfiguration config)
        {
            _db = db;
            _config = config;
        }

        [HttpPost("provision")]
        [AllowAnonymous]
        public async Task<IActionResult> ProvisionDefaultWarehouse([FromBody] InternalOrgProvisionRequest req)
        {
            if (!InternalServiceKeyGuard.IsValid(Request, _config))
                return Unauthorized(ApiResponse<object>.Fail("Thiếu hoặc sai X-Internal-Service-Key.", ErrorCodes.Unauthorized));

            using var conn = _db.CreateSystemConnection();
            var wh = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "inv.usp_Organization_ProvisionDefaultWarehouse",
                new
                {
                    req.OrganizationId,
                    req.OrganizationCode,
                    req.OrganizationName,
                    req.WarehouseCode,
                    req.AddressLine,
                    req.PhoneNumber,
                    Actor = req.Actor ?? "onboarding-saga"
                },
                commandType: CommandType.StoredProcedure);

            return Ok(ApiResponse<object>.Ok(wh ?? new { }, "Đã khởi tạo tổ chức và kho mặc định."));
        }
    }
}
