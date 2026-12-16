using System.ComponentModel.DataAnnotations;
using System.Data;
using Dapper;
using ERP.BuildingBlocks.Exceptions;
using IdentityService.Data;
using Microsoft.Data.SqlClient;

namespace IdentityService.Services;

public sealed record PitBracket(decimal UpperBoundExclusive, decimal Rate);

public sealed record VietnamPayrollConfig(
    decimal BhxhBhytSalaryCap,
    decimal BhtnSalaryCap,
    decimal PersonalDeduction,
    decimal DependentDeduction,
    decimal EmpBhxhRate,
    decimal EmpBhytRate,
    decimal EmpBhtnRate,
    decimal ErBhxhRate,
    decimal ErBhytRate,
    decimal ErBhtnRate,
    IReadOnlyList<PitBracket> PitBrackets)
{
    public static VietnamPayrollConfig Default2026() => new(
        BhxhBhytSalaryCap: 46_800_000m,
        BhtnSalaryCap: 99_200_000m,
        PersonalDeduction: 11_000_000m,
        DependentDeduction: 4_400_000m,
        EmpBhxhRate: 0.08m,
        EmpBhytRate: 0.015m,
        EmpBhtnRate: 0.01m,
        ErBhxhRate: 0.175m,
        ErBhytRate: 0.03m,
        ErBhtnRate: 0.01m,
        PitBrackets: new List<PitBracket>
        {
            new(5_000_000m, 0.05m),
            new(10_000_000m, 0.10m),
            new(18_000_000m, 0.15m),
            new(32_000_000m, 0.20m),
            new(52_000_000m, 0.25m),
            new(80_000_000m, 0.30m),
            new(decimal.MaxValue, 0.35m)
        });
}

public sealed record VietnamPayrollInput(
    decimal BaseSalary,
    int DependentCount = 0,
    decimal OvertimePay = 0m,
    decimal TaxableAllowance = 0m,
    decimal NonTaxableAllowance = 0m);

public sealed record VietnamPayrollResult(
    decimal GrossSalary,
    decimal EmployeeBhxh,
    decimal EmployeeBhyt,
    decimal EmployeeBhtn,
    decimal EmployeeTotalInsurance,
    decimal EmployerTotalInsurance,
    decimal TaxableIncome,
    decimal PersonalIncomeTax,
    decimal NetSalary);

public sealed record OvertimePayResult(
    decimal WeekdayOtPay,
    decimal WeekendOtPay,
    decimal HolidayOtPay,
    decimal TotalOvertimePay);

public static class VietnamPayrollCalculator
{
    public static OvertimePayResult CalculateOvertimePay(
        decimal hourlyRate,
        decimal weekdayOtHours,
        decimal weekendOtHours,
        decimal holidayOtHours)
    {
        if (hourlyRate < 0m || weekdayOtHours < 0m || weekendOtHours < 0m || holidayOtHours < 0m)
            throw new BusinessException("Đơn giá giờ hoặc số giờ tăng ca không hợp lệ.");

        var wd = Math.Round(hourlyRate * weekdayOtHours * 1.5m, 0, MidpointRounding.AwayFromZero);
        var we = Math.Round(hourlyRate * weekendOtHours * 2.0m, 0, MidpointRounding.AwayFromZero);
        var ho = Math.Round(hourlyRate * holidayOtHours * 3.0m, 0, MidpointRounding.AwayFromZero);
        return new OvertimePayResult(wd, we, ho, wd + we + ho);
    }

    public static VietnamPayrollResult Calculate(VietnamPayrollInput input, VietnamPayrollConfig config)
    {
        if (input == null || config == null)
            throw new BusinessException("Dữ liệu đầu vào hoặc cấu hình tính lương không hợp lệ.");
        if (input.BaseSalary < 0m || input.DependentCount < 0)
            throw new BusinessException("Lương cơ bản hoặc số người phụ thuộc không hợp lệ.");

        var gross = input.BaseSalary + input.OvertimePay + input.TaxableAllowance + input.NonTaxableAllowance;
        var bhxhBase = Math.Min(input.BaseSalary, config.BhxhBhytSalaryCap);
        var bhtnBase = Math.Min(input.BaseSalary, config.BhtnSalaryCap);

        var empBhxh = Math.Round(bhxhBase * config.EmpBhxhRate, 0, MidpointRounding.AwayFromZero);
        var empBhyt = Math.Round(bhxhBase * config.EmpBhytRate, 0, MidpointRounding.AwayFromZero);
        var empBhtn = Math.Round(bhtnBase * config.EmpBhtnRate, 0, MidpointRounding.AwayFromZero);
        var empTotalIns = empBhxh + empBhyt + empBhtn;

        var erTotalIns = Math.Round(bhxhBase * (config.ErBhxhRate + config.ErBhytRate), 0, MidpointRounding.AwayFromZero)
                       + Math.Round(bhtnBase * config.ErBhtnRate, 0, MidpointRounding.AwayFromZero);

        var taxableGross = gross - input.NonTaxableAllowance;
        var deductions = empTotalIns + config.PersonalDeduction + (input.DependentCount * config.DependentDeduction);
        var taxableIncome = Math.Max(0m, taxableGross - deductions);

        var pit = ComputeProgressivePit(taxableIncome, config.PitBrackets);
        var net = gross - empTotalIns - pit;

        return new VietnamPayrollResult(
            gross, empBhxh, empBhyt, empBhtn, empTotalIns, erTotalIns, taxableIncome, pit, net);
    }

    private static decimal ComputeProgressivePit(decimal taxableIncome, IReadOnlyList<PitBracket> brackets)
    {
        if (taxableIncome <= 0m) return 0m;
        decimal tax = 0m;
        decimal lower = 0m;
        foreach (var b in brackets)
        {
            if (taxableIncome <= lower) break;
            var slice = Math.Min(taxableIncome, b.UpperBoundExclusive) - lower;
            if (slice > 0m) tax += Math.Round(slice * b.Rate, 0, MidpointRounding.AwayFromZero);
            lower = b.UpperBoundExclusive;
        }
        return tax;
    }
}

public sealed class GeneratePayrollRunRequest
{
    [Range(2020, 2100)] public int PeriodYear { get; set; }
    [Range(1, 12)] public int PeriodMonth { get; set; }
    [Required] public List<EmployeePayrollItemDto> Employees { get; set; } = new();
}

public sealed class EmployeePayrollItemDto
{
    public decimal BaseSalary { get; set; }
    public int DependentCount { get; set; }
    public decimal OvertimePay { get; set; }
}

public sealed class PayrollAppService
{
    private readonly IdentityDbContext _db;
    public PayrollAppService(IdentityDbContext db) => _db = db;

    public async Task<List<dynamic>> GetRunsAsync(Guid orgId)
    {
        using var conn = _db.CreateConnection();
        var rows = await conn.QueryAsync<dynamic>(
            "hrm.usp_Payroll_GetRuns",
            new { OrganizationId = orgId },
            commandType: CommandType.StoredProcedure);
        return rows.ToList();
    }

    public async Task<object> GenerateRunAsync(Guid orgId, GeneratePayrollRunRequest req)
    {
        var cfg = VietnamPayrollConfig.Default2026();
        var slips = req.Employees.Select(e => VietnamPayrollCalculator.Calculate(
            new VietnamPayrollInput(e.BaseSalary, e.DependentCount, e.OvertimePay), cfg)).ToList();

        var totalGross = slips.Sum(s => s.GrossSalary);
        var totalEmpIns = slips.Sum(s => s.EmployeeTotalInsurance);
        var totalErIns = slips.Sum(s => s.EmployerTotalInsurance);
        var totalPit = slips.Sum(s => s.PersonalIncomeTax);
        var totalNet = slips.Sum(s => s.NetSalary);

        using var conn = _db.CreateConnection();
        try
        {
            var run = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "hrm.usp_Payroll_GenerateRun",
                new
                {
                    OrganizationId = orgId,
                    req.PeriodYear,
                    req.PeriodMonth,
                    TotalGrossSalary = totalGross,
                    TotalEmpInsurance = totalEmpIns,
                    TotalErInsurance = totalErIns,
                    TotalPitTax = totalPit,
                    TotalNetSalary = totalNet
                },
                commandType: CommandType.StoredProcedure);

            return new { run, payslips = slips };
        }
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }

    public async Task<dynamic?> LockAndEmitGlAsync(Guid orgId, Guid payrollRunId, string actor)
    {
        using var conn = _db.CreateConnection();
        try
        {
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "hrm.usp_Payroll_LockAndEmitGl",
                new { OrganizationId = orgId, PayrollRunId = payrollRunId, Actor = actor },
                commandType: CommandType.StoredProcedure);
        }
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }
}
