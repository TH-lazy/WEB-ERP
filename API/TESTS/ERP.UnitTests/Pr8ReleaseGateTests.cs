using System.Security.Claims;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Security.Authorization;
using IdentityService.Services;
using Microsoft.AspNetCore.Authorization;
using Xunit;

namespace ERP.UnitTests;

public sealed class Pr8ReleaseGateTests
{
    [Theory]
    [InlineData("STAFF", "ADMIN", false)]
    [InlineData("CUSTOMER", "ADMIN", false)]
    [InlineData("CUSTOMER", "SYS_ADMIN", false)]
    [InlineData("STAFF", "SYS_ADMIN", true)]
    [InlineData("SYSTEM", "WORKER", true)]
    [InlineData("STAFF", "MANAGER", false)]
    public async Task InternalSystemPolicy_RejectsTenantAdminsBeforeCrossTenantOperations(
        string accountType, string role, bool expectedAllowed)
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("account_type", accountType),
            new Claim(ClaimTypes.Role, role),
            new Claim("org_id", "11111111-1111-1111-1111-111111111111")
        }, "Bearer"));
        var requirement = new PermissionRequirement("internal.system");
        var context = new AuthorizationHandlerContext(new[] { requirement }, principal, null);

        await new PermissionAuthorizationHandler().HandleAsync(context);

        Assert.Equal(expectedAllowed, context.HasSucceeded);
    }

    [Fact]
    public void Payroll2026_UsesCurrentDeductionsAndFiveTaxBands()
    {
        // 30M - 3.15M insurance - 15.5M personal - 6.2M dependent = 5.15M taxable.
        // PIT = 5.15M * 5% = 257,500; net = 26,592,500.
        var result = VietnamPayrollCalculator.Calculate(
            new VietnamPayrollInput(30_000_000m, DependentCount: 1),
            VietnamPayrollConfig.Default2026());

        Assert.Equal(5_150_000m, result.TaxableIncome);
        Assert.Equal(257_500m, result.PersonalIncomeTax);
        Assert.Equal(26_592_500m, result.NetSalary);
    }

    [Theory]
    [InlineData(6, 3_744_000, 702_000)]
    [InlineData(7, 4_048_000, 759_000)]
    public void PayrollInsurance_UsesReferenceSalaryEffectiveInRequestedMonth(int month, int bhxh, int bhyt)
    {
        var result = VietnamPayrollCalculator.Calculate(new VietnamPayrollInput(80_000_000m),
            VietnamPayrollConfig.ForPeriod(2026, month));
        Assert.Equal(bhxh, result.EmployeeBhxh);
        Assert.Equal(bhyt, result.EmployeeBhyt);
    }

    [Theory]
    [InlineData(1, 1_062_000)]
    [InlineData(2, 946_000)]
    [InlineData(3, 828_000)]
    [InlineData(4, 740_000)]
    public void PayrollUnemploymentInsurance_UsesSelectedRegion(int region, int expected)
    {
        var result = VietnamPayrollCalculator.Calculate(new VietnamPayrollInput(120_000_000m),
            VietnamPayrollConfig.ForPeriod(2026, 1, region));
        Assert.Equal(expected, result.EmployeeBhtn);
    }

    [Theory]
    [InlineData(2024, 1, 1)]
    [InlineData(2027, 1, 1)]
    [InlineData(2026, 0, 1)]
    [InlineData(2026, 1, 0)]
    public void Payroll_RejectsPeriodsWithoutVerifiedRules(int year, int month, int region) =>
        Assert.Throws<BusinessException>(() => VietnamPayrollConfig.ForPeriod(year, month, region));

    [Fact]
    public void Payroll_RejectsNegativeOvertimeInsteadOfReducingTax() =>
        Assert.Throws<BusinessException>(() => VietnamPayrollCalculator.Calculate(
            new VietnamPayrollInput(30_000_000m, OvertimePay: -1m), VietnamPayrollConfig.Default2026()));
}
