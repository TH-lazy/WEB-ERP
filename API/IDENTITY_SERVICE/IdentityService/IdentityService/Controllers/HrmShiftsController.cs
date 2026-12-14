using System.ComponentModel.DataAnnotations;
using System.Data;
using Dapper;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;
using IdentityService.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace IdentityService.Controllers
{
    public sealed class UpsertStaffShiftRequest
    {
        public string BranchCode { get; set; } = "HQ";
        public Guid UserId { get; set; }
        [Required] public string Username { get; set; } = string.Empty;
        public DateTime ShiftDate { get; set; } = DateTime.UtcNow.Date;
        public string ShiftCode { get; set; } = "MORNING";
        public string StartTime { get; set; } = "08:00";
        public string EndTime { get; set; } = "17:00";
        public string? Notes { get; set; }
    }

    public sealed class AttendanceActionRequest
    {
        public string BranchCode { get; set; } = "HQ";
        public Guid? StaffShiftId { get; set; }
        public string? Notes { get; set; }
    }

    public sealed class HrmShiftRepository
    {
        private readonly IdentityDbContext _db;
        public HrmShiftRepository(IdentityDbContext db) => _db = db;

        public async Task<List<dynamic>> GetShiftsAsync(Guid organizationId, DateTime? fromDate, DateTime? toDate)
        {
            using var conn = _db.CreateConnection();
            var rows = await conn.QueryAsync<dynamic>(
                "iam.usp_StaffShift_GetRange",
                new { OrganizationId = organizationId, FromDate = fromDate?.Date, ToDate = toDate?.Date },
                commandType: CommandType.StoredProcedure);
            return rows.ToList();
        }

        public async Task<dynamic?> UpsertShiftAsync(Guid organizationId, UpsertStaffShiftRequest req, string actor)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "iam.usp_StaffShift_Upsert",
                new { OrganizationId = organizationId, req.BranchCode, req.UserId, req.Username, ShiftDate = req.ShiftDate.Date, req.ShiftCode, req.StartTime, req.EndTime, req.Notes, Actor = actor },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> CheckInAsync(Guid organizationId, Guid userId, string username, AttendanceActionRequest req, string? ip)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "iam.usp_Attendance_CheckIn",
                new { OrganizationId = organizationId, req.BranchCode, UserId = userId, Username = username, req.StaffShiftId, CheckInIp = ip, req.Notes },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> CheckOutAsync(Guid organizationId, Guid userId, string? notes)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "iam.usp_Attendance_CheckOut",
                new { OrganizationId = organizationId, UserId = userId, Notes = notes },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<PagedResult<dynamic>> GetAttendancePagedAsync(Guid organizationId, int page, int pageSize)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "iam.usp_Attendance_GetPaged",
                new { OrganizationId = organizationId, Page = page, PageSize = pageSize },
                commandType: CommandType.StoredProcedure);
            var items = (await multi.ReadAsync<dynamic>()).ToList();
            var total = await multi.ReadFirstOrDefaultAsync<int>();
            return new PagedResult<dynamic> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
        }
    }

    [ApiController]
    [Route("api/hrm")]
    public sealed class HrmShiftsController : ControllerBase
    {
        private readonly HrmShiftRepository _repo;
        private readonly TenantContext _tenant;
        private readonly CurrentUserContext _current;

        public HrmShiftsController(HrmShiftRepository repo, TenantContext tenant, CurrentUserContext current)
        {
            _repo = repo;
            _tenant = tenant;
            _current = current;
        }

        [HttpGet("shifts")]
        [Authorize(Policy = "staff.only")]
        public async Task<IActionResult> GetShifts([FromQuery] DateTime? fromDate = null, [FromQuery] DateTime? toDate = null)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var rows = await _repo.GetShiftsAsync(_tenant.OrganizationId.Value, fromDate, toDate);
            return Ok(ApiResponse<object>.Ok(rows));
        }

        [HttpPost("shifts")]
        [Authorize(Policy = "identity.users.manage")]
        public async Task<IActionResult> UpsertShift([FromBody] UpsertStaffShiftRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var saved = await _repo.UpsertShiftAsync(_tenant.OrganizationId.Value, req, _current.Username ?? "admin");
            return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Đã xếp ca làm việc cho nhân viên."));
        }

        [HttpPost("attendance/check-in")]
        [Authorize(Policy = "staff.only")]
        public async Task<IActionResult> CheckIn([FromBody] AttendanceActionRequest req)
        {
            if (!_tenant.OrganizationId.HasValue || !_current.UserId.HasValue)
                return Forbid();
            try
            {
                var ip = Request.Headers["X-Forwarded-For"].FirstOrDefault()?.Split(',')[0].Trim()
                    ?? HttpContext.Connection.RemoteIpAddress?.ToString();
                var saved = await _repo.CheckInAsync(_tenant.OrganizationId.Value, _current.UserId.Value, _current.Username ?? "staff", req, ip);
                return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Chấm công vào ca thành công."));
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        [HttpPost("attendance/check-out")]
        [Authorize(Policy = "staff.only")]
        public async Task<IActionResult> CheckOut([FromBody] AttendanceActionRequest? req = null)
        {
            if (!_tenant.OrganizationId.HasValue || !_current.UserId.HasValue)
                return Forbid();
            try
            {
                var saved = await _repo.CheckOutAsync(_tenant.OrganizationId.Value, _current.UserId.Value, req?.Notes);
                return Ok(ApiResponse<object>.Ok(saved ?? new { }, "Chấm công ra ca thành công."));
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        [HttpGet("attendance")]
        [Authorize(Policy = "staff.only")]
        public async Task<IActionResult> GetAttendance([FromQuery] int page = 1, [FromQuery] int pageSize = 25)
        {
            if (!_tenant.OrganizationId.HasValue || _tenant.OrganizationId.Value == Guid.Empty)
                return BadRequest(ApiResponse<object>.Fail("Thiếu OrganizationId.", ErrorCodes.ValidationError));
            var (p, ps) = PaginationGuard.ValidateAndClamp(page, pageSize, 100);
            var paged = await _repo.GetAttendancePagedAsync(_tenant.OrganizationId.Value, p, ps);
            return Ok(ApiResponse<object>.Ok(paged));
        }
    }
}
