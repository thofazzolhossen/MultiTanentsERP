using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Services;

internal static class BenefitsWelfareLookups
{
    public static async Task<BenefitsWelfareLookupsDto> BuildAsync(
        IApplicationDbContext db,
        CancellationToken cancellationToken)
    {
        var employees = await db.Employees
            .AsNoTracking()
            .OrderBy(x => x.EmployeeNo)
            .Select(x => new BenefitsEmployeeOptionDto(
                x.Id,
                x.EmployeeNo,
                (x.FirstName + " " + (x.LastName ?? string.Empty)).Trim(),
                x.Department != null ? x.Department.Name : null,
                x.BranchId,
                x.Branch != null ? x.Branch.Name : null,
                x.MonthlySalary))
            .ToListAsync(cancellationToken);

        var branches = await db.Branches
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var bonusSetups = await db.BonusSetups
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var pfSetups = await db.ProvidentFundSetups
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var gratuityPolicies = await db.GratuityPolicySetups
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var loans = await db.EmployeeLoanApplications
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .OrderByDescending(x => x.ApplicationDate)
            .ThenBy(x => x.LoanNo)
            .Select(x => new BenefitsLoanOptionDto(
                x.Id,
                x.LoanNo,
                x.EmployeeId,
                x.Employee != null ? x.Employee.EmployeeNo : string.Empty,
                x.Employee != null ? (x.Employee.FirstName + " " + (x.Employee.LastName ?? string.Empty)).Trim() : string.Empty,
                x.Branch != null ? x.Branch.Name : (x.Employee != null && x.Employee.Branch != null ? x.Employee.Branch.Name : null),
                x.LoanType,
                x.LoanAmount,
                x.MonthlyInstallment,
                x.TotalRecovered,
                x.OutstandingAmount,
                x.InstallmentCount,
                x.Status))
            .ToListAsync(cancellationToken);

        var insurancePolicies = await db.InsurancePolicySetups
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var medicalBenefits = await db.MedicalBenefitSetups
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var welfareFunds = await db.WelfareFundSetups
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var insuranceEnrollments = await db.EmployeeInsuranceEnrollments
            .AsNoTracking()
            .Include(x => x.Employee)
            .Include(x => x.InsurancePolicySetup)
            .OrderByDescending(x => x.EnrollmentDate)
            .ThenBy(x => x.EnrollmentNo)
            .Select(x => new BenefitsEnrollmentOptionDto(
                x.Id,
                x.EnrollmentNo,
                x.EmployeeId,
                x.Employee != null ? x.Employee.EmployeeNo : string.Empty,
                x.Employee != null ? (x.Employee.FirstName + " " + (x.Employee.LastName ?? string.Empty)).Trim() : string.Empty,
                x.InsurancePolicySetupId,
                x.InsurancePolicySetup != null ? x.InsurancePolicySetup.Name : null,
                x.CoverageAmount,
                x.Status))
            .ToListAsync(cancellationToken);

        var currentYear = DateTime.UtcNow.Year;
        var years = Enumerable.Range(currentYear - 2, 5).Reverse().ToArray();
        var months = Enumerable.Range(1, 12).ToArray();

        return new BenefitsWelfareLookupsDto(
            employees,
            branches,
            bonusSetups,
            pfSetups,
            gratuityPolicies,
            loans,
            years,
            months,
            insurancePolicies,
            medicalBenefits,
            welfareFunds,
            insuranceEnrollments);
    }
}

internal static class BenefitsWelfareDates
{
    public static decimal YearsBetween(DateTime from, DateTime to)
    {
        var days = (to.Date - from.Date).TotalDays;
        return days <= 0 ? 0m : PayrollCalculator.Round2((decimal)days / 365.25m);
    }
}
