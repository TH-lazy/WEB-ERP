using System.ComponentModel.DataAnnotations;
using ERP.BuildingBlocks.Exceptions;
using IdentityService.Repositories;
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
    public string RulesetVersion { get; init; } = string.Empty;
    public DateOnly EffectiveFrom { get; init; }
    public int WageRegion { get; init; }

    public static VietnamPayrollConfig Default2026() => ForPeriod(2026, 1);

    // NQ 110/2025/UBTVQH15, Luật 109/2025/QH15, NĐ 293/2025 và NĐ 161/2026.
    // Không tự kéo dài quy tắc sang năm chưa có bộ quy định được kiểm chứng.
    public static VietnamPayrollConfig ForPeriod(int year, int month, int wageRegion = 1)
    {
        if (year is not (2025 or 2026) || month is < 1 or > 12 || wageRegion is < 1 or > 4)
            throw new BusinessException("Chưa có bộ quy tắc lương được kiểm chứng cho kỳ hoặc vùng yêu cầu.");

        var newTaxYear = year == 2026;
        var raisedReferenceSalary = newTaxYear && month >= 7;
        decimal[] regionalMinimums = newTaxYear
            ? new[] { 5_310_000m, 4_730_000m, 4_140_000m, 3_700_000m }
            : new[] { 4_960_000m, 4_410_000m, 3_860_000m, 3_450_000m };

        return new VietnamPayrollConfig(
        BhxhBhytSalaryCap: raisedReferenceSalary ? 50_600_000m : 46_800_000m,
        BhtnSalaryCap: regionalMinimums[wageRegion - 1] * 20m,
        PersonalDeduction: newTaxYear ? 15_500_000m : 11_000_000m,
        DependentDeduction: newTaxYear ? 6_200_000m : 4_400_000m,
        EmpBhxhRate: 0.08m,
        EmpBhytRate: 0.015m,
        EmpBhtnRate: 0.01m,
        ErBhxhRate: 0.175m,
        ErBhytRate: 0.03m,
        ErBhtnRate: 0.01m,
        PitBrackets: newTaxYear ? new List<PitBracket>
        {
            new(10_000_000m, 0.05m),
            new(30_000_000m, 0.10m),
            new(60_000_000m, 0.20m),
            new(100_000_000m, 0.30m),
            new(decimal.MaxValue, 0.35m)
        } : new List<PitBracket>
        {
            new(5_000_000m, 0.05m),
            new(10_000_000m, 0.10m),
            new(18_000_000m, 0.15m),
            new(32_000_000m, 0.20m),
            new(52_000_000m, 0.25m),
            new(80_000_000m, 0.30m),
            new(decimal.MaxValue, 0.35m)
        })
        {
            RulesetVersion = raisedReferenceSalary ? "VN-2026-07" : newTaxYear ? "VN-2026-01" : "VN-2025-01",
            EffectiveFrom = new DateOnly(year, raisedReferenceSalary ? 7 : 1, 1),
            WageRegion = wageRegion
        };
    }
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
        if (input.BaseSalary < 0m || input.DependentCount < 0 || input.OvertimePay < 0m
            || input.TaxableAllowance < 0m || input.NonTaxableAllowance < 0m)
            throw new BusinessException("Lương, phụ cấp, tăng ca hoặc số người phụ thuộc không hợp lệ.");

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
    [Range(1, 4)] public int WageRegion { get; set; } = 1;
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
    private readonly PayrollRepository _repo;
    public PayrollAppService(PayrollRepository repo) => _repo = repo;

    public Task<List<dynamic>> GetRunsAsync(Guid orgId) => _repo.GetRunsAsync(orgId);

    public async Task<object> GenerateRunAsync(Guid orgId, GeneratePayrollRunRequest req)
    {
        if (req.Employees is null || req.Employees.Count == 0)
            throw new BusinessException("Cần ít nhất một nhân viên để lập bảng lương.");
        var cfg = VietnamPayrollConfig.ForPeriod(req.PeriodYear, req.PeriodMonth, req.WageRegion);
        var slips = req.Employees.Select(e => VietnamPayrollCalculator.Calculate(
            new VietnamPayrollInput(e.BaseSalary, e.DependentCount, e.OvertimePay), cfg)).ToList();

        var totalGross = slips.Sum(s => s.GrossSalary);
        var totalEmpIns = slips.Sum(s => s.EmployeeTotalInsurance);
        var totalErIns = slips.Sum(s => s.EmployerTotalInsurance);
        var totalPit = slips.Sum(s => s.PersonalIncomeTax);
        var totalNet = slips.Sum(s => s.NetSalary);

        try
        {
            var run = await _repo.GenerateRunAsync(orgId, req.PeriodYear, req.PeriodMonth, totalGross, totalEmpIns, totalErIns, totalPit, totalNet);
            return new { run, payslips = slips, ruleset = new { cfg.RulesetVersion, cfg.EffectiveFrom, cfg.WageRegion } };
        }
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }

    public async Task<dynamic?> LockAndEmitGlAsync(Guid orgId, Guid payrollRunId, string actor)
    {
        try
        {
            return await _repo.LockAndEmitGlAsync(orgId, payrollRunId, actor);
        }
        catch (SqlException ex)
        {
            if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
            throw;
        }
    }
}
