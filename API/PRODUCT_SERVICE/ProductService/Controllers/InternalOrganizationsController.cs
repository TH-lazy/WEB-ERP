using System.Data;
using Dapper;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductService.Data;

namespace ProductService.Controllers
{
    public class InternalCatalogOrgSyncRequest
    {
        public Guid OrganizationId { get; set; }
        public string OrganizationCode { get; set; } = string.Empty;
        public string OrganizationName { get; set; } = string.Empty;
        public string? Slug { get; set; }
        public string? PrimaryIndustryCode { get; set; }
        public string? PrimaryColor { get; set; }
        public string? Hotline { get; set; }
        public string? Headquarters { get; set; }
        public bool IsActive { get; set; } = true;
    }

    [ApiController]
    [Route("api/internal/organizations")]
    public class InternalOrganizationsController : ControllerBase
    {
        private readonly CatalogDbContext _db;
        private readonly IConfiguration _config;

        public InternalOrganizationsController(CatalogDbContext db, IConfiguration config)
        {
            _db = db;
            _config = config;
        }

        [HttpPost("sync")]
        [AllowAnonymous]
        public async Task<IActionResult> SyncDirectory([FromBody] InternalCatalogOrgSyncRequest req)
        {
            if (!InternalServiceKeyGuard.IsValid(Request, _config))
                return Unauthorized(ApiResponse<object>.Fail("Thiếu hoặc sai X-Internal-Service-Key.", ErrorCodes.Unauthorized));

            using var conn = _db.CreateSystemConnection();
            var saved = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "cat.usp_OrganizationDirectory_Upsert",
                new
                {
                    req.OrganizationId,
                    req.OrganizationCode,
                    req.OrganizationName,
                    req.Slug,
                    req.PrimaryIndustryCode,
                    req.PrimaryColor,
                    req.Hotline,
                    req.Headquarters,
                    req.IsActive
                },
                commandType: CommandType.StoredProcedure);

            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã đồng bộ OrganizationDirectory cho Catalog."));
        }
    }
}
