using System.Data;
using Dapper;
using IdentityService.Data;

namespace IdentityService.Repositories;

public sealed class PayrollRepository
{
    private readonly IdentityDbContext _db;
    public PayrollRepository(IdentityDbContext db) => _db = db;

    public async Task<List<dynamic>> GetRunsAsync(Guid orgId)
    {
        using var conn = _db.CreateConnection();
        var rows = await conn.QueryAsync<dynamic>(
            "hrm.usp_Payroll_GetRuns",
            new { OrganizationId = orgId },
            commandType: CommandType.StoredProcedure);
        return rows.ToList();
    }

    public async Task<dynamic?> GenerateRunAsync(
        Guid orgId,
        int periodYear,
        int periodMonth,
        decimal totalGross,
        decimal totalEmpIns,
        decimal totalErIns,
        decimal totalPit,
        decimal totalNet)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "hrm.usp_Payroll_GenerateRun",
            new
            {
                OrganizationId = orgId,
                PeriodYear = periodYear,
                PeriodMonth = periodMonth,
                TotalGrossSalary = totalGross,
                TotalEmpInsurance = totalEmpIns,
                TotalErInsurance = totalErIns,
                TotalPitTax = totalPit,
                TotalNetSalary = totalNet
            },
            commandType: CommandType.StoredProcedure);
    }

    public async Task<dynamic?> LockAndEmitGlAsync(Guid orgId, Guid payrollRunId, string actor)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<dynamic>(
            "hrm.usp_Payroll_LockAndEmitGl",
            new { OrganizationId = orgId, PayrollRunId = payrollRunId, Actor = actor },
            commandType: CommandType.StoredProcedure);
    }
}
