using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class WeeklyOffSetupService : IWeeklyOffSetupService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public WeeklyOffSetupService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<WeeklyOffSetupDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.WeeklyOffSetups
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<WeeklyOffSetupDto?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        (await _db.WeeklyOffSetups
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken))?.ToDto();

    public async Task<WeeklyOffSetupDto> CreateAsync(
        WeeklyOffSetupRequest request,
        CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.WeeklyOffSetups.AnyAsync(x => x.Code == code, cancellationToken))
        {
            throw new ValidationAppException($"Weekly off code '{code}' already exists.");
        }

        if (string.IsNullOrWhiteSpace(AttendanceMappings.NormalizeDays(request.Days)))
        {
            throw new ValidationAppException("Select at least one valid weekly off day.");
        }

        var now = _clock.UtcNow;
        var entity = new WeeklyOffSetup
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.Apply(request);

        _db.WeeklyOffSetups.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return entity.ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        WeeklyOffSetupRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.WeeklyOffSetups.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(WeeklyOffSetup), id);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.WeeklyOffSetups.AnyAsync(x => x.Code == code && x.Id != id, cancellationToken))
        {
            throw new ValidationAppException($"Weekly off code '{code}' already exists.");
        }

        if (string.IsNullOrWhiteSpace(AttendanceMappings.NormalizeDays(request.Days)))
        {
            throw new ValidationAppException("Select at least one valid weekly off day.");
        }

        entity.Apply(request);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.WeeklyOffSetups.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(WeeklyOffSetup), id);

        _db.WeeklyOffSetups.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
