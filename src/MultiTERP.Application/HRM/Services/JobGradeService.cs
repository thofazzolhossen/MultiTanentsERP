using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class JobGradeService : IJobGradeService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public JobGradeService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<JobGradeDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var grades = await _db.JobGrades
            .AsNoTracking()
            .OrderBy(g => g.Name)
            .ToListAsync(cancellationToken);

        return grades.Select(g => g.ToDto()).ToList();
    }

    public async Task<JobGradeDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var grade = await _db.JobGrades
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == id, cancellationToken);

        return grade?.ToDto();
    }

    public async Task<JobGradeDto> CreateAsync(JobGradeRequest request, CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var duplicate = await _db.JobGrades.AnyAsync(g => g.Code == code, cancellationToken);
        if (duplicate)
        {
            throw new ValidationAppException($"Job grade code '{code}' already exists.");
        }

        var grade = new JobGrade
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = _clock.UtcNow,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        grade.Apply(request);

        _db.JobGrades.Add(grade);
        await _db.SaveChangesAsync(cancellationToken);

        return grade.ToDto();
    }

    public async Task UpdateAsync(Guid id, JobGradeRequest request, CancellationToken cancellationToken = default)
    {
        var grade = await _db.JobGrades.FirstOrDefaultAsync(g => g.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(JobGrade), id);

        var code = request.Code.Trim().ToUpperInvariant();
        var duplicate = await _db.JobGrades
            .AnyAsync(g => g.Code == code && g.Id != id, cancellationToken);
        if (duplicate)
        {
            throw new ValidationAppException($"Job grade code '{code}' already exists.");
        }

        grade.Apply(request);
        grade.LastModificationTime = _clock.UtcNow;
        grade.LastModifierId = _currentUser.UserId;
        grade.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var grade = await _db.JobGrades.FirstOrDefaultAsync(g => g.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(JobGrade), id);

        _db.JobGrades.Remove(grade);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
