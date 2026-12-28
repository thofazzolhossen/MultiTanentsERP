using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

internal static class LoanQueries
{
    public static IQueryable<EmployeeLoanApplication> Base(IApplicationDbContext db) =>
        db.EmployeeLoanApplications
            .AsNoTracking()
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Department)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch);

    public static decimal TotalPayable(decimal loanAmount, decimal interestRatePercent) =>
        PayrollCalculator.Round2(loanAmount * (1m + interestRatePercent / 100m));

    public static decimal MonthlyInstallment(decimal loanAmount, decimal interestRatePercent, int installmentCount)
    {
        var total = TotalPayable(loanAmount, interestRatePercent);
        return installmentCount > 0 ? PayrollCalculator.Round2(total / installmentCount) : total;
    }
}

public sealed class EmployeeLoanApplicationService : IEmployeeLoanApplicationService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public EmployeeLoanApplicationService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<EmployeeLoanApplicationDto>> GetAllAsync(
        string? status,
        Guid? branchId,
        string? loanType,
        CancellationToken cancellationToken = default)
    {
        var query = LoanQueries.Base(_db);

        if (!string.IsNullOrWhiteSpace(status) &&
            PayrollOptionValues.TryCanonicalize(status, BenefitsWelfareOptionValues.LoanStatuses, out var canonicalStatus))
        {
            query = query.Where(x => x.Status == canonicalStatus);
        }

        if (PayrollRequestValues.OptionalId(branchId) is Guid branch)
        {
            query = query.Where(x => x.BranchId == branch);
        }

        if (!string.IsNullOrWhiteSpace(loanType) &&
            PayrollOptionValues.TryCanonicalize(loanType, BenefitsWelfareOptionValues.LoanTypes, out var canonicalType))
        {
            query = query.Where(x => x.LoanType == canonicalType);
        }

        var rows = await query
            .OrderByDescending(x => x.ApplicationDate)
            .ThenBy(x => x.LoanNo)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);

    public async Task<EmployeeLoanApplicationDto> CreateAsync(
        EmployeeLoanApplicationRequest request,
        CancellationToken cancellationToken = default)
    {
        var employee = await BenefitsWelfareGuards.GetEmployeeAsync(_db, request.EmployeeId, cancellationToken);
        var branchId = BenefitsWelfareGuards.ResolveBranchId(request.BranchId, employee);
        await BenefitsWelfareGuards.EnsureBranchExistsAsync(_db, branchId, cancellationToken);

        var loanNo = string.IsNullOrWhiteSpace(request.LoanNo)
            ? await GenerateLoanNoAsync(cancellationToken)
            : request.LoanNo.Trim().ToUpperInvariant();
        if (await _db.EmployeeLoanApplications.AnyAsync(x => x.LoanNo == loanNo, cancellationToken))
        {
            throw new ValidationAppException("A loan application with this loan number already exists.");
        }

        var loanAmount = PayrollCalculator.Round2(request.LoanAmount);
        var interest = PayrollCalculator.Round2(request.InterestRatePercent);
        var now = _clock.UtcNow;
        var entity = new EmployeeLoanApplication
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            LoanNo = loanNo,
            EmployeeId = employee.Id,
            BranchId = branchId,
            LoanType = PayrollOptionValues.CanonicalOr(
                request.LoanType, BenefitsWelfareOptionValues.LoanTypes, "Personal"),
            LoanAmount = loanAmount,
            InstallmentCount = request.InstallmentCount,
            MonthlyInstallment = LoanQueries.MonthlyInstallment(loanAmount, interest, request.InstallmentCount),
            InterestRatePercent = interest,
            Purpose = request.Purpose.Trim(),
            ApplicationDate = request.ApplicationDate.Date,
            Status = "Pending",
            TotalRecovered = 0m,
            OutstandingAmount = 0m,
            Remarks = PayrollText.Clean(request.Remarks),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.ApplyOrganizationScope(request);

        _db.EmployeeLoanApplications.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        EmployeeLoanApplicationRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeLoanApplications.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeLoanApplication), id);
        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending loan applications can be edited.");
        }

        var employee = await BenefitsWelfareGuards.GetEmployeeAsync(_db, request.EmployeeId, cancellationToken);
        var branchId = BenefitsWelfareGuards.ResolveBranchId(request.BranchId, employee);
        await BenefitsWelfareGuards.EnsureBranchExistsAsync(_db, branchId, cancellationToken);

        var loanNo = string.IsNullOrWhiteSpace(request.LoanNo)
            ? entity.LoanNo
            : request.LoanNo.Trim().ToUpperInvariant();
        if (await _db.EmployeeLoanApplications.AnyAsync(
                x => x.Id != id && x.LoanNo == loanNo,
                cancellationToken))
        {
            throw new ValidationAppException("A loan application with this loan number already exists.");
        }

        var loanAmount = PayrollCalculator.Round2(request.LoanAmount);
        var interest = PayrollCalculator.Round2(request.InterestRatePercent);
        entity.LoanNo = loanNo;
        entity.EmployeeId = employee.Id;
        entity.BranchId = branchId;
        entity.LoanType = PayrollOptionValues.CanonicalOr(
            request.LoanType, BenefitsWelfareOptionValues.LoanTypes, "Personal");
        entity.LoanAmount = loanAmount;
        entity.InstallmentCount = request.InstallmentCount;
        entity.MonthlyInstallment = LoanQueries.MonthlyInstallment(loanAmount, interest, request.InstallmentCount);
        entity.InterestRatePercent = interest;
        entity.Purpose = request.Purpose.Trim();
        entity.ApplicationDate = request.ApplicationDate.Date;
        entity.Remarks = PayrollText.Clean(request.Remarks);
        PayrollAudit.MarkUpdated(entity, _currentUser, _clock.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeLoanApplications.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeLoanApplication), id);
        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(entity.Status, "Rejected", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only pending or rejected loan applications can be deleted.");
        }

        _db.EmployeeLoanApplications.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task<string> GenerateLoanNoAsync(CancellationToken cancellationToken)
    {
        var year = _clock.UtcNow.Year;
        var existing = await _db.EmployeeLoanApplications
            .AsNoTracking()
            .Where(x => x.LoanNo.StartsWith($"LN-{year}-"))
            .Select(x => x.LoanNo)
            .ToListAsync(cancellationToken);
        var sequence = existing.Count + 1;
        var loanNo = $"LN-{year}-{sequence:0000}";
        while (existing.Contains(loanNo, StringComparer.OrdinalIgnoreCase))
        {
            sequence++;
            loanNo = $"LN-{year}-{sequence:0000}";
        }

        return loanNo;
    }

    private Task<EmployeeLoanApplication> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        LoanQueries.Base(_db).FirstAsync(x => x.Id == id, cancellationToken);
}

public sealed class EmployeeLoanApprovalService : IEmployeeLoanApprovalService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public EmployeeLoanApprovalService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<EmployeeLoanApplicationDto>> GetAllAsync(
        string? status,
        Guid? branchId,
        CancellationToken cancellationToken = default)
    {
        var query = LoanQueries.Base(_db);

        if (!string.IsNullOrWhiteSpace(status) &&
            PayrollOptionValues.TryCanonicalize(status, BenefitsWelfareOptionValues.LoanStatuses, out var canonicalStatus))
        {
            query = query.Where(x => x.Status == canonicalStatus);
        }

        if (PayrollRequestValues.OptionalId(branchId) is Guid branch)
        {
            query = query.Where(x => x.BranchId == branch);
        }

        var rows = await query
            .OrderBy(x => x.Status == "Pending" ? 0 : 1)
            .ThenByDescending(x => x.ApplicationDate)
            .ThenBy(x => x.LoanNo)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);

    public Task<EmployeeLoanApplicationDto> ApproveAsync(
        Guid id,
        LoanDecisionRequest request,
        CancellationToken cancellationToken = default) =>
        DecideAsync(id, request, "Approved", cancellationToken);

    public Task<EmployeeLoanApplicationDto> RejectAsync(
        Guid id,
        LoanDecisionRequest request,
        CancellationToken cancellationToken = default) =>
        DecideAsync(id, request, "Rejected", cancellationToken);

    private async Task<EmployeeLoanApplicationDto> DecideAsync(
        Guid id,
        LoanDecisionRequest request,
        string decision,
        CancellationToken cancellationToken)
    {
        var entity = await _db.EmployeeLoanApplications.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeLoanApplication), id);
        if (!string.Equals(entity.Status, "Pending", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException($"Only pending loan applications can be {decision.ToLowerInvariant()}.");
        }

        var now = _clock.UtcNow;
        entity.Status = decision;
        entity.ApprovedAt = now;
        entity.ApprovedBy = _currentUser.UserId;
        entity.ApprovalRemarks = PayrollText.Clean(request.Remarks);
        PayrollAudit.MarkUpdated(entity, _currentUser, now);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoanQueries.Base(_db).FirstAsync(x => x.Id == id, cancellationToken)).ToDto();
    }
}

public sealed class EmployeeLoanDisbursementService : IEmployeeLoanDisbursementService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public EmployeeLoanDisbursementService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<EmployeeLoanApplicationDto>> GetAllAsync(
        string? status,
        Guid? branchId,
        CancellationToken cancellationToken = default)
    {
        var query = LoanQueries.Base(_db);

        if (!string.IsNullOrWhiteSpace(status) &&
            PayrollOptionValues.TryCanonicalize(status, BenefitsWelfareOptionValues.LoanStatuses, out var canonicalStatus))
        {
            query = query.Where(x => x.Status == canonicalStatus);
        }

        if (PayrollRequestValues.OptionalId(branchId) is Guid branch)
        {
            query = query.Where(x => x.BranchId == branch);
        }

        var rows = await query
            .OrderBy(x => x.Status == "Approved" ? 0 : 1)
            .ThenByDescending(x => x.ApplicationDate)
            .ThenBy(x => x.LoanNo)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);

    public async Task<EmployeeLoanApplicationDto> DisburseAsync(
        Guid id,
        EmployeeLoanDisbursementRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeLoanApplications.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeLoanApplication), id);
        if (!string.Equals(entity.Status, "Approved", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Only approved loan applications can be disbursed.");
        }

        var now = _clock.UtcNow;
        entity.Status = "Disbursed";
        entity.DisbursedAt = now;
        entity.DisbursedBy = _currentUser.UserId;
        entity.PaymentMethod = PayrollOptionValues.CanonicalOr(
            request.PaymentMethod, BenefitsWelfareOptionValues.LoanPaymentMethods, "Bank Transfer");
        entity.DisbursementReference = request.ReferenceNo.Trim();
        entity.OutstandingAmount = LoanQueries.TotalPayable(entity.LoanAmount, entity.InterestRatePercent);
        entity.TotalRecovered = 0m;
        var remarks = PayrollText.Clean(request.Remarks);
        if (remarks is not null)
        {
            entity.Remarks = remarks;
        }

        PayrollAudit.MarkUpdated(entity, _currentUser, now);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoanQueries.Base(_db).FirstAsync(x => x.Id == id, cancellationToken)).ToDto();
    }
}

public sealed class EmployeeLoanRecoveryService : IEmployeeLoanRecoveryService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public EmployeeLoanRecoveryService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<EmployeeLoanRecoveryDto>> GetAllAsync(
        Guid? loanId,
        Guid? branchId,
        Guid? employeeId,
        CancellationToken cancellationToken = default)
    {
        var query = _db.EmployeeLoanRecoveries
            .AsNoTracking()
            .Include(x => x.LoanApplication)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
            .AsQueryable();

        if (PayrollRequestValues.OptionalId(loanId) is Guid loan)
        {
            query = query.Where(x => x.EmployeeLoanApplicationId == loan);
        }

        if (PayrollRequestValues.OptionalId(branchId) is Guid branch)
        {
            query = query.Where(x => x.BranchId == branch);
        }

        if (PayrollRequestValues.OptionalId(employeeId) is Guid employee)
        {
            query = query.Where(x => x.EmployeeId == employee);
        }

        var rows = await query
            .OrderByDescending(x => x.RecoveryDate)
            .ThenByDescending(x => x.InstallmentNo)
            .ToListAsync(cancellationToken);
        return rows.Select(x => x.ToDto()).ToList();
    }

    public Task<BenefitsWelfareLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        BenefitsWelfareLookups.BuildAsync(_db, cancellationToken);

    public async Task<EmployeeLoanRecoveryDto> CreateAsync(
        EmployeeLoanRecoveryRequest request,
        CancellationToken cancellationToken = default)
    {
        var loan = await _db.EmployeeLoanApplications
            .FirstOrDefaultAsync(x => x.Id == request.EmployeeLoanApplicationId, cancellationToken)
            ?? throw new ValidationAppException("The selected loan application no longer exists.");
        if (!string.Equals(loan.Status, "Disbursed", StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationAppException("Loan recovery can only be recorded for disbursed loans.");
        }

        var amount = PayrollCalculator.Round2(request.Amount);
        if (amount > loan.OutstandingAmount)
        {
            throw new ValidationAppException(
                $"Recovery amount cannot exceed the outstanding balance of {loan.OutstandingAmount:0.00}.");
        }

        var lastInstallment = await _db.EmployeeLoanRecoveries
            .Where(x => x.EmployeeLoanApplicationId == loan.Id)
            .OrderByDescending(x => x.InstallmentNo)
            .Select(x => (int?)x.InstallmentNo)
            .FirstOrDefaultAsync(cancellationToken) ?? 0;

        var now = _clock.UtcNow;
        var entity = new EmployeeLoanRecovery
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            EmployeeLoanApplicationId = loan.Id,
            EmployeeId = loan.EmployeeId,
            BranchId = loan.BranchId,
            InstallmentNo = lastInstallment + 1,
            RecoveryDate = request.RecoveryDate.Date,
            Amount = amount,
            Mode = PayrollOptionValues.CanonicalOr(
                request.Mode, BenefitsWelfareOptionValues.LoanRecoveryModes, "Salary Deduction"),
            Status = "Recovered",
            Remarks = PayrollText.Clean(request.Remarks),
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.ApplyOrganizationScope(request);

        loan.TotalRecovered = PayrollCalculator.Round2(loan.TotalRecovered + amount);
        loan.OutstandingAmount = PayrollCalculator.Round2(Math.Max(0m, loan.OutstandingAmount - amount));
        if (loan.OutstandingAmount <= 0m)
        {
            loan.Status = "Closed";
        }

        PayrollAudit.MarkUpdated(loan, _currentUser, now);
        _db.EmployeeLoanRecoveries.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);
        return (await LoadAsync(entity.Id, cancellationToken)).ToDto();
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.EmployeeLoanRecoveries.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeLoanRecovery), id);
        var loan = await _db.EmployeeLoanApplications
            .FirstOrDefaultAsync(x => x.Id == entity.EmployeeLoanApplicationId, cancellationToken)
            ?? throw new NotFoundException(nameof(EmployeeLoanApplication), entity.EmployeeLoanApplicationId);

        var remaining = await _db.EmployeeLoanRecoveries
            .Where(x => x.EmployeeLoanApplicationId == loan.Id && x.Id != id)
            .SumAsync(x => (decimal?)x.Amount, cancellationToken) ?? 0m;

        var totalPayable = LoanQueries.TotalPayable(loan.LoanAmount, loan.InterestRatePercent);
        loan.TotalRecovered = PayrollCalculator.Round2(remaining);
        loan.OutstandingAmount = PayrollCalculator.Round2(Math.Max(0m, totalPayable - loan.TotalRecovered));
        loan.Status = loan.OutstandingAmount <= 0m ? "Closed" : "Disbursed";
        PayrollAudit.MarkUpdated(loan, _currentUser, _clock.UtcNow);

        _db.EmployeeLoanRecoveries.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private Task<EmployeeLoanRecovery> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        _db.EmployeeLoanRecoveries
            .AsNoTracking()
            .Include(x => x.LoanApplication)
            .Include(x => x.Employee)
            .ThenInclude(x => x!.Branch)
            .Include(x => x.Branch)
            .FirstAsync(x => x.Id == id, cancellationToken);
}
