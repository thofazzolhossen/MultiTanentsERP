using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.Common;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

internal sealed class SalarySyncOptions
{
    public bool SyncEmployee { get; init; } = true;
    public bool SyncAssignments { get; init; } = true;
    public bool SyncSalaryDetail { get; init; } = true;
    public bool SyncBenefits { get; init; } = true;

    /// <summary>
    /// When set the helper uses this assignment as the employee's current salary
    /// assignment instead of querying for the latest active one.
    /// </summary>
    public EmployeeSalaryAssignment? Assignment { get; init; }

    /// <summary>
    /// Always creates a fresh salary detail row. Used when the caller has
    /// already removed the employee's previous salary detail rows.
    /// </summary>
    public bool ForceNewSalaryDetail { get; init; }
}

internal static class SalarySync
{
    public static async Task ApplyAsync(
        IApplicationDbContext db,
        Employee employee,
        decimal? salary,
        ICurrentUserService? currentUser,
        DateTime now,
        CancellationToken cancellationToken = default,
        SalarySyncOptions? options = null)
    {
        if (!salary.HasValue)
        {
            return;
        }

        options ??= new SalarySyncOptions();
        var value = PayrollCalculator.Round2(salary.Value);
        var actorId = currentUser?.UserId;

        if (options.SyncEmployee && employee.MonthlySalary != value)
        {
            employee.MonthlySalary = value;
            MarkUpdated(employee, actorId, now);
        }

        var assignment = options.Assignment;
        if (assignment is null &&
            (options.SyncAssignments || (!options.ForceNewSalaryDetail && options.SyncSalaryDetail)))
        {
            assignment = await db.EmployeeSalaryAssignments
                .Where(x => x.EmployeeId == employee.Id && x.Status == "Active")
                .OrderByDescending(x => x.EffectiveFrom)
                .ThenByDescending(x => x.CreationTime)
                .FirstOrDefaultAsync(cancellationToken);
        }

        if (assignment is not null && options.SyncAssignments)
        {
            await UpdateAssignmentAsync(db, assignment, value, actorId, now, cancellationToken);
        }

        if (options.SyncSalaryDetail)
        {
            await SyncSalaryDetailAsync(
                db,
                employee,
                assignment,
                value,
                actorId,
                now,
                options.ForceNewSalaryDetail,
                cancellationToken);
        }

        if (options.SyncBenefits)
        {
            await SyncBenefitsAsync(db, employee, value, actorId, now, cancellationToken);
        }
    }

    private static async Task UpdateAssignmentAsync(
        IApplicationDbContext db,
        EmployeeSalaryAssignment assignment,
        decimal value,
        Guid? actorId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var totals = new PayrollStructureTotals(value, 0m, PayrollCalculator.Round2(value));
        if (assignment.SalaryStructureId.HasValue)
        {
            var items = await db.SalaryStructureItems
                .AsNoTracking()
                .Include(x => x.SalaryComponent)
                .Where(x => x.SalaryStructureId == assignment.SalaryStructureId.Value)
                .ToListAsync(cancellationToken);
            totals = PayrollCalculator.CalculateStructure(items, value);
        }

        if (assignment.BasicSalary == value &&
            assignment.GrossSalary == totals.GrossSalary &&
            assignment.TotalDeductions == totals.TotalDeductions &&
            assignment.NetSalary == totals.NetSalary)
        {
            return;
        }

        assignment.BasicSalary = value;
        assignment.GrossSalary = totals.GrossSalary;
        assignment.TotalDeductions = totals.TotalDeductions;
        assignment.NetSalary = totals.NetSalary;
        MarkUpdated(assignment, actorId, now);
    }

    private static async Task SyncSalaryDetailAsync(
        IApplicationDbContext db,
        Employee employee,
        EmployeeSalaryAssignment? assignment,
        decimal value,
        Guid? actorId,
        DateTime now,
        bool forceNew,
        CancellationToken cancellationToken)
    {
        var gross = assignment?.GrossSalary ?? value;
        var deductions = assignment?.TotalDeductions ?? 0m;
        var net = assignment?.NetSalary ?? value;
        var currency = string.IsNullOrWhiteSpace(assignment?.Currency) ? "USD" : assignment!.Currency.Trim().ToUpperInvariant();
        var payFrequency = assignment?.PayFrequency;
        var paymentMethod = assignment?.PaymentMethod;

        if (!forceNew)
        {
            var detail = await db.EmployeeSalaryDetails
                .Where(x => x.EmployeeId == employee.Id)
                .OrderByDescending(x => x.EffectiveDate ?? DateTime.MinValue)
                .ThenByDescending(x => x.CreationTime)
                .FirstOrDefaultAsync(cancellationToken);

            if (detail is not null)
            {
                if (detail.BasicSalary == value &&
                    detail.GrossSalary == gross &&
                    detail.OtherDeductions == deductions &&
                    detail.NetSalary == net)
                {
                    return;
                }

                detail.BasicSalary = value;
                detail.GrossSalary = gross;
                detail.OtherDeductions = deductions;
                detail.NetSalary = net;
                if (string.IsNullOrWhiteSpace(detail.Currency))
                {
                    detail.Currency = currency;
                }

                MarkUpdated(detail, actorId, now);
                return;
            }
        }

        db.EmployeeSalaryDetails.Add(new EmployeeSalaryDetail
        {
            TenantId = employee.TenantId,
            EmployeeId = employee.Id,
            EffectiveDate = assignment?.EffectiveFrom.Date ?? now.Date,
            BasicSalary = value,
            GrossSalary = gross,
            OtherDeductions = deductions,
            NetSalary = net,
            Currency = currency,
            PayFrequency = payFrequency,
            PaymentMethod = paymentMethod,
            CreationTime = now,
            CreatorId = actorId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        });
    }

    private static async Task SyncBenefitsAsync(
        IApplicationDbContext db,
        Employee employee,
        decimal value,
        Guid? actorId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var festivalEntries = await db.FestivalBonusEntries
            .Where(x => x.EmployeeId == employee.Id)
            .ToListAsync(cancellationToken);
        foreach (var entry in festivalEntries)
        {
            if (!string.Equals(entry.Status, "Pending", StringComparison.OrdinalIgnoreCase) ||
                entry.BasicSalary == value)
            {
                continue;
            }

            entry.BasicSalary = value;
            MarkUpdated(entry, actorId, now);
        }

        var pfContributions = await db.EmployeePfContributions
            .Include(x => x.ProvidentFundSetup)
            .Where(x => x.EmployeeId == employee.Id)
            .ToListAsync(cancellationToken);
        foreach (var contribution in pfContributions)
        {
            if (string.Equals(contribution.Status, "Posted", StringComparison.OrdinalIgnoreCase) ||
                contribution.BasicSalary == value)
            {
                continue;
            }

            var employeePercent = contribution.ProvidentFundSetup?.EmployeeContributionPercent ?? 12m;
            var employerPercent = contribution.ProvidentFundSetup?.EmployerContributionPercent ?? 12m;
            var employeeContribution = PayrollCalculator.Round2(value * employeePercent / 100m);
            var employerContribution = PayrollCalculator.Round2(value * employerPercent / 100m);
            var totalContribution = PayrollCalculator.Round2(
                employeeContribution + employerContribution + contribution.InterestAmount);

            contribution.BasicSalary = value;
            contribution.EmployeeContribution = employeeContribution;
            contribution.EmployerContribution = employerContribution;
            contribution.TotalContribution = totalContribution;
            MarkUpdated(contribution, actorId, now);
        }

        var gratuityCalculations = await db.GratuityCalculations
            .Include(x => x.GratuityPolicySetup)
            .Where(x => x.EmployeeId == employee.Id)
            .ToListAsync(cancellationToken);
        foreach (var calculation in gratuityCalculations)
        {
            if (!string.Equals(calculation.Status, "Calculated", StringComparison.OrdinalIgnoreCase) ||
                calculation.LastBasicSalary == value)
            {
                continue;
            }

            var amount = calculation.GratuityAmount;
            if (calculation.GratuityPolicySetup is { WorkingDaysPerMonth: > 0m } policy)
            {
                var years = BenefitsWelfareDates.YearsBetween(calculation.JoinDate, calculation.CalculationDate);
                amount = PayrollCalculator.Round2(
                    value * policy.GratuityDaysPerYear / policy.WorkingDaysPerMonth * years);
                if (policy.MaximumAmount > 0m && amount > policy.MaximumAmount)
                {
                    amount = policy.MaximumAmount;
                }
            }

            calculation.LastBasicSalary = value;
            calculation.GratuityAmount = amount;
            MarkUpdated(calculation, actorId, now);
        }
    }

    private static void MarkUpdated(AuditableEntity entity, Guid? actorId, DateTime now)
    {
        entity.LastModificationTime = now;
        entity.LastModifierId = actorId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");
    }
}
