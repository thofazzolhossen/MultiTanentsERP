using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;
using MultiTERP.Application.HRM.Mappings;
using MultiTERP.Domain.HRM.Entities;

namespace MultiTERP.Application.HRM.Services;

public sealed class HolidayCalendarService : IHolidayCalendarService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public HolidayCalendarService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<IReadOnlyList<HolidayCalendarDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _db.HolidayCalendars
            .AsNoTracking()
            .OrderBy(x => x.HolidayDate)
            .ThenBy(x => x.Name)
            .ToListAsync(cancellationToken);

        return rows.Select(x => x.ToDto()).ToList();
    }

    public async Task<HolidayCalendarDto?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        (await _db.HolidayCalendars
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken))?.ToDto();

    public async Task<HolidayCalendarDto> CreateAsync(
        HolidayCalendarRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureUniqueAsync(request, null, cancellationToken);

        var now = _clock.UtcNow;
        var entity = new HolidayCalendar
        {
            TenantId = _currentUser.TenantId ?? Guid.Empty,
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };
        entity.Apply(request);

        _db.HolidayCalendars.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return entity.ToDto();
    }

    public async Task UpdateAsync(
        Guid id,
        HolidayCalendarRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.HolidayCalendars.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(HolidayCalendar), id);

        await EnsureUniqueAsync(request, id, cancellationToken);
        entity.Apply(request);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.HolidayCalendars.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(HolidayCalendar), id);

        _db.HolidayCalendars.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureUniqueAsync(
        HolidayCalendarRequest request,
        Guid? excludeId,
        CancellationToken cancellationToken)
    {
        var date = request.HolidayDate.Date;
        var name = request.Name.Trim();
        var duplicate = await _db.HolidayCalendars.AnyAsync(
            x => x.HolidayDate == date &&
                 x.Name == name &&
                 (excludeId == null || x.Id != excludeId.Value),
            cancellationToken);

        if (duplicate)
        {
            throw new ValidationAppException("A holiday with the same name already exists on this date.");
        }
    }
}
