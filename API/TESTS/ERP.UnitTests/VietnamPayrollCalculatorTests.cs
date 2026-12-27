using IdentityService.Services;
using Xunit;

namespace ERP.UnitTests;

public class VietnamPayrollCalculatorTests
{
    [Fact]
    public void CalculateGrossToNet_StandardVietnamSalary_ShouldComputeInsuranceFamilyDeductionAnd7TierPit()
    {
        var cfg = VietnamPayrollConfig.ForPeriod(2025, 1);
        // Gross 30,000,000 VND, 1 dependent:
        // Employee insurance (10.5% on 30M <= 46.8M cap): BHXH 2,400,000 + BHYT 450,000 + BHTN 300,000 = 3,150,000
        // Taxable income = 30,000,000 - 3,150,000 - 11,000,000 (personal) - 4,400,000 (1 dep) = 11,450,000
        // Progressive PIT:
        //   Tier 1 (0..5M @ 5%) = 250,000
        //   Tier 2 (5M..10M @ 10%) = 500,000
        //   Tier 3 (10M..11.45M @ 15%) = 217,500
        //   Total PIT = 967,500
        // Net = 30,000,000 - 3,150,000 - 967,500 = 25,882,500
        var res = VietnamPayrollCalculator.Calculate(
            new VietnamPayrollInput(BaseSalary: 30_000_000m, DependentCount: 1),
            cfg);

        Assert.Equal(2_400_000m, res.EmployeeBhxh);
        Assert.Equal(450_000m, res.EmployeeBhyt);
        Assert.Equal(300_000m, res.EmployeeBhtn);
        Assert.Equal(11_450_000m, res.TaxableIncome);
        Assert.Equal(967_500m, res.PersonalIncomeTax);
        Assert.Equal(25_882_500m, res.NetSalary);
        // Employer contribution (21.5%): BHXH 17.5% + BHYT 3% + BHTN 1% = 6,450,000
        Assert.Equal(6_450_000m, res.EmployerTotalInsurance);
    }

    [Fact]
    public void CalculateGrossToNet_SalaryAboveInsuranceCap_ShouldCapBhxhBhytAtConfiguredCeiling()
    {
        var cfg = VietnamPayrollConfig.Default2026(); // cap 46,800,000 (20x base 2,340,000)
        var res = VietnamPayrollCalculator.Calculate(
            new VietnamPayrollInput(BaseSalary: 80_000_000m, DependentCount: 0),
            cfg);

        Assert.Equal(Math.Round(cfg.BhxhBhytSalaryCap * 0.08m, 0), res.EmployeeBhxh);
        Assert.Equal(Math.Round(cfg.BhxhBhytSalaryCap * 0.015m, 0), res.EmployeeBhyt);
        Assert.True(res.PersonalIncomeTax > 0m);
    }

    [Fact]
    public void CalculateOvertimePay_ShouldApply150Weekday200Weekend300HolidayRates()
    {
        // Hourly rate 100,000: 2h weekday (150% = 300k) + 2h weekend (200% = 400k) + 1h holiday (300% = 300k) = 1,000,000
        var ot = VietnamPayrollCalculator.CalculateOvertimePay(
            hourlyRate: 100_000m,
            weekdayOtHours: 2m,
            weekendOtHours: 2m,
            holidayOtHours: 1m);

        Assert.Equal(1_000_000m, ot.TotalOvertimePay);
        Assert.Equal(300_000m, ot.WeekdayOtPay);
        Assert.Equal(400_000m, ot.WeekendOtPay);
        Assert.Equal(300_000m, ot.HolidayOtPay);
    }
}
