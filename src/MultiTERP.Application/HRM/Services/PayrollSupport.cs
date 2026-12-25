using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Domain.Common;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

internal static class PayrollAudit
{
    public static void MarkCreated(AuditableEntity entity, Guid tenantId, ICurrentUserService user, DateTime now)
    {
        if (entity is ITenantEntity tenantEntity)
        {
            tenantEntity.TenantId = tenantId;
        }

        entity.CreationTime = now;
        entity.CreatorId = user.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");
    }

    public static void MarkUpdated(AuditableEntity entity, ICurrentUserService user, DateTime now)
    {
        entity.LastModificationTime = now;
        entity.LastModifierId = user.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");
    }
}

internal static class PayrollText
{
    public static string? Clean(string? value, int maxLength = 1000)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length > maxLength ? trimmed[..maxLength] : trimmed;
    }

    public static string EmployeeName(Employee? employee)
    {
        if (employee == null)
        {
            return string.Empty;
        }

        return string.Join(" ", new[] { employee.FirstName, employee.MiddleName, employee.LastName }
            .Where(part => !string.IsNullOrWhiteSpace(part)));
    }
}

internal static class PayrollJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static IReadOnlyList<SalaryStructureItemRequest> ReadItems(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<SalaryStructureItemRequest>>(json, Options) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public static string WriteBreakdown(IEnumerable<PayrollBreakdownItemDto> items) =>
        JsonSerializer.Serialize(items, Options);

    public static IReadOnlyList<PayrollBreakdownItemDto> ReadBreakdown(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<PayrollBreakdownItemDto>>(json, Options) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}

internal static class PayrollLookups
{
    public static async Task<PayrollLookupsDto> BuildAsync(
        IApplicationDbContext db,
        CancellationToken cancellationToken)
    {
        var lifecycle = await EmployeeLifecycleLookups.BuildAsync(db, cancellationToken);

        var components = await db.SalaryComponents
            .AsNoTracking()
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.Name)
            .Select(x => new PayrollComponentOptionDto(
                x.Id,
                x.Name,
                x.Code,
                x.ComponentType,
                x.CalculationType,
                x.DefaultAmount,
                x.Percentage,
                x.PercentageBase,
                x.IsTaxable,
                x.IncludeInGross,
                x.DisplayOrder,
                x.IsActive))
            .ToListAsync(cancellationToken);

        var structures = await db.SalaryStructures
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var policies = await db.PayrollPolicyRules
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new HrmOptionDto(x.Id, x.Name, x.Code))
            .ToListAsync(cancellationToken);

        var currentYear = DateTime.UtcNow.Year;
        var years = Enumerable.Range(currentYear - 2, 5).Reverse().ToArray();
        var months = Enumerable.Range(1, 12).ToArray();

        return new PayrollLookupsDto(
            lifecycle.Employees,
            lifecycle.Branches,
            lifecycle.Departments,
            components,
            structures,
            policies,
            years,
            months);
    }
}

internal static class PayrollCalculator
{
    public static decimal Round2(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    public static decimal ApplyRoundOff(decimal value, string? mode) =>
        mode switch
        {
            "Nearest" => Math.Round(value, 0, MidpointRounding.AwayFromZero),
            "Up" => Math.Ceiling(value),
            "Down" => Math.Floor(value),
            _ => Round2(value)
        };

    public static IReadOnlyList<CalculatedPayrollItem> CalculateItems(
        IEnumerable<SalaryStructureItem>? items,
        decimal basicSalary)
    {
        var result = new List<CalculatedPayrollItem>();
        var runningGrossBase = basicSalary;

        foreach (var item in (items ?? []).OrderBy(x => x.DisplayOrder).ThenBy(x => x.SalaryComponentId))
        {
            var component = item.SalaryComponent;
            if (component == null)
            {
                continue;
            }

            var percentageBase = component.ComponentType == "Deduction" ? item.PercentageBase : item.PercentageBase;
            var baseAmount = string.Equals(percentageBase, "Gross", StringComparison.OrdinalIgnoreCase)
                ? runningGrossBase
                : basicSalary;

            var amount = string.Equals(item.CalculationType, "Percentage", StringComparison.OrdinalIgnoreCase)
                ? Round2(baseAmount * item.Percentage / 100m)
                : Round2(item.Amount);
            amount = Math.Max(0m, amount);

            result.Add(new CalculatedPayrollItem(
                component.Name,
                component.ComponentType,
                amount,
                component.IsTaxable,
                component.IncludeInGross));

            if (component.ComponentType == "Earning" && component.IncludeInGross)
            {
                runningGrossBase += amount;
            }
        }

        return result;
    }

    public static PayrollStructureTotals CalculateStructure(
        IEnumerable<SalaryStructureItem>? items,
        decimal basicSalary)
    {
        var calculated = CalculateItems(items, basicSalary);
        var earnings = calculated.Where(x => x.ComponentType == "Earning").Sum(x => x.Amount);
        var deductions = calculated.Where(x => x.ComponentType == "Deduction").Sum(x => x.Amount);
        var gross = Round2(basicSalary + earnings);
        var totalDeductions = Round2(deductions);
        return new PayrollStructureTotals(gross, totalDeductions, Round2(gross - totalDeductions));
    }
}

internal sealed record CalculatedPayrollItem(
    string Name,
    string ComponentType,
    decimal Amount,
    bool IsTaxable,
    bool IncludeInGross);

internal sealed record PayrollStructureTotals(decimal GrossSalary, decimal TotalDeductions, decimal NetSalary);
