using System.Globalization;
using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Application.CRM;

/// <summary>
/// Manages monthly revenue targets per sales owner and measures each target
/// against the deals that owner actually won in that calendar month.
/// </summary>
public sealed class MonthlyTargetsService : IMonthlyTargetsService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly IDateTimeProvider _clock;

    public MonthlyTargetsService(
        IApplicationDbContext db,
        ICurrentUserService currentUser,
        IDateTimeProvider clock)
    {
        _db = db;
        _currentUser = currentUser;
        _clock = clock;
    }

    public async Task<MonthlyTargetsPageDto> GetPageAsync(CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var targets = await LoadTargetsAsync(cancellationToken);
        var wonByOwnerMonth = await LoadWonByOwnerMonthAsync(cancellationToken);
        var owners = await LoadOwnersAsync(cancellationToken);

        var defaultOwnerId = _currentUser.UserId is Guid userId && owners.Any(x => x.Id == userId)
            ? userId
            : owners.FirstOrDefault()?.Id;

        return new MonthlyTargetsPageDto(
            Summary: BuildSummary(now, targets, wonByOwnerMonth),
            Owners: owners,
            DefaultOwnerId: defaultOwnerId);
    }

    public async Task<MonthlyTargetSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var targets = await LoadTargetsAsync(cancellationToken);
        var wonByOwnerMonth = await LoadWonByOwnerMonthAsync(cancellationToken);

        return BuildSummary(now, targets, wonByOwnerMonth);
    }

    public async Task<IReadOnlyList<MonthlyTargetDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var targets = await LoadTargetsAsync(cancellationToken);
        var wonByOwnerMonth = await LoadWonByOwnerMonthAsync(cancellationToken);
        var userNames = await LoadUserNamesAsync(cancellationToken);

        return targets
            .Select(target => Map(
                target,
                WonFor(wonByOwnerMonth, target.AssignedUserId, target.Year, target.Month),
                OwnerName(userNames, target.AssignedUserId),
                now))
            .OrderByDescending(x => x.Year)
            .ThenByDescending(x => x.Month)
            .ThenBy(x => x.OwnerName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<MonthlyTargetDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var target = await _db.MonthlyTargets
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (target is null)
        {
            return null;
        }

        var won = await LoadWonForOwnerMonthAsync(
            target.AssignedUserId,
            target.Year,
            target.Month,
            cancellationToken);

        var ownerName = await LoadUserNameAsync(target.AssignedUserId, cancellationToken);

        return Map(target, won, ownerName, _clock.UtcNow);
    }

    public async Task<MonthlyTargetDto> CreateAsync(
        MonthlyTargetRequest request,
        CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;

        var entity = new MonthlyTargets
        {
            TenantId = _currentUser.TenantId,
            CreationTime = now,
            CreatorId = _currentUser.UserId,
            ConcurrencyStamp = Guid.NewGuid().ToString("N")
        };

        Apply(entity, request);

        _db.MonthlyTargets.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        var won = await LoadWonForOwnerMonthAsync(
            entity.AssignedUserId,
            entity.Year,
            entity.Month,
            cancellationToken);

        var ownerName = await LoadUserNameAsync(entity.AssignedUserId, cancellationToken);

        return Map(entity, won, ownerName, now);
    }

    public async Task UpdateAsync(
        Guid id,
        MonthlyTargetRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.MonthlyTargets.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(MonthlyTargets), id);

        Apply(entity, request);
        entity.LastModificationTime = _clock.UtcNow;
        entity.LastModifierId = _currentUser.UserId;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.MonthlyTargets.FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(MonthlyTargets), id);

        entity.IsDeleted = true;
        entity.DeleterId = _currentUser.UserId;
        entity.DeletionTime = _clock.UtcNow;
        entity.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<bool> TargetExistsAsync(
        int year,
        int month,
        Guid assignedUserId,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default)
    {
        return _db.MonthlyTargets
            .AsNoTracking()
            .AnyAsync(
                x => x.Year == year &&
                     x.Month == month &&
                     x.AssignedUserId == assignedUserId &&
                     (excludeId == null || x.Id != excludeId),
                cancellationToken);
    }

    public Task<bool> OwnerExistsAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _db.Users
            .AsNoTracking()
            .AnyAsync(x => x.Id == userId && !x.IsHost, cancellationToken);

    private async Task<List<MonthlyTargets>> LoadTargetsAsync(CancellationToken cancellationToken) =>
        await _db.MonthlyTargets
            .AsNoTracking()
            .OrderByDescending(x => x.Year)
            .ThenByDescending(x => x.Month)
            .ToListAsync(cancellationToken);

    private async Task<List<MonthlyTargetOwnerDto>> LoadOwnersAsync(CancellationToken cancellationToken)
    {
        var users = await _db.Users
            .AsNoTracking()
            .Where(x => !x.IsHost && x.IsActive)
            .OrderBy(x => x.DisplayName)
            .ThenBy(x => x.Email)
            .Select(x => new { x.Id, x.DisplayName, x.Email })
            .ToListAsync(cancellationToken);

        return users
            .Select(x => new MonthlyTargetOwnerDto(
                x.Id,
                string.IsNullOrWhiteSpace(x.DisplayName) ? x.Email : x.DisplayName,
                x.Email))
            .ToList();
    }

    private async Task<Dictionary<Guid, string>> LoadUserNamesAsync(CancellationToken cancellationToken)
    {
        var users = await _db.Users
            .AsNoTracking()
            .Where(x => !x.IsHost)
            .Select(x => new { x.Id, x.DisplayName, x.Email })
            .ToListAsync(cancellationToken);

        return users.ToDictionary(
            x => x.Id,
            x => string.IsNullOrWhiteSpace(x.DisplayName) ? x.Email : x.DisplayName);
    }

    private async Task<string> LoadUserNameAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _db.Users
            .AsNoTracking()
            .Where(x => x.Id == userId)
            .Select(x => new { x.DisplayName, x.Email })
            .FirstOrDefaultAsync(cancellationToken);

        if (user is null)
        {
            return "Unknown owner";
        }

        return string.IsNullOrWhiteSpace(user.DisplayName) ? user.Email : user.DisplayName;
    }

    private async Task<Dictionary<(Guid OwnerId, int Year, int Month), WonRollup>> LoadWonByOwnerMonthAsync(
        CancellationToken cancellationToken)
    {
        var rows = await _db.CrmLeads
            .AsNoTracking()
            .Where(x => x.IsConvertedToDeal &&
                        x.ConvertedToDealTime != null &&
                        x.AssignedUserId != null)
            .Select(x => new { x.AssignedUserId, x.ConvertedToDealTime, x.EstimatedBudget })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(x => (
                x.AssignedUserId!.Value,
                x.ConvertedToDealTime!.Value.Year,
                x.ConvertedToDealTime.Value.Month))
            .ToDictionary(
                group => group.Key,
                group => new WonRollup(group.Count(), group.Sum(x => x.EstimatedBudget)));
    }

    private async Task<WonRollup> LoadWonForOwnerMonthAsync(
        Guid ownerId,
        int year,
        int month,
        CancellationToken cancellationToken)
    {
        var start = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = start.AddMonths(1);

        var rows = await _db.CrmLeads
            .AsNoTracking()
            .Where(x => x.IsConvertedToDeal &&
                        x.AssignedUserId == ownerId &&
                        x.ConvertedToDealTime >= start &&
                        x.ConvertedToDealTime < end)
            .Select(x => x.EstimatedBudget)
            .ToListAsync(cancellationToken);

        return new WonRollup(rows.Count, rows.Sum());
    }

    private static MonthlyTargetSummaryDto BuildSummary(
        DateTime now,
        IReadOnlyList<MonthlyTargets> targets,
        IReadOnlyDictionary<(Guid OwnerId, int Year, int Month), WonRollup> wonByOwnerMonth)
    {
        var currentTargets = targets
            .Where(x => x.Year == now.Year && x.Month == now.Month)
            .ToList();

        var currentWon = SumWon(
            wonByOwnerMonth,
            currentTargets.Select(x => x.AssignedUserId),
            now.Year,
            now.Month);

        var targetAmount = currentTargets.Sum(x => x.TargetAmount);
        var achieved = currentWon.Value;
        var attainment = Percent(achieved, targetAmount);
        var remaining = Math.Max(0m, targetAmount - achieved);
        var daysInMonth = DateTime.DaysInMonth(now.Year, now.Month);
        var daysElapsed = Math.Clamp(now.Day, 1, daysInMonth);
        var daysLeft = Math.Max(0, daysInMonth - now.Day);
        var expectedPace = Percent(daysElapsed, daysInMonth);
        var dailyPace = remaining > 0
            ? decimal.Round(remaining / Math.Max(1, daysLeft), 2)
            : 0m;

        var (status, tone) = StatusFor(now, now.Year, now.Month, targetAmount, achieved);
        var monthLabel = MonthLabel(now.Year, now.Month);
        var insight = BuildInsight(
            monthLabel,
            targetAmount,
            achieved,
            remaining,
            currentWon.Deals,
            currentTargets.Count,
            daysLeft,
            dailyPace);

        var previous = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-1);
        var previousTargets = targets
            .Where(x => x.Year == previous.Year && x.Month == previous.Month)
            .ToList();

        var previousWon = SumWon(
            wonByOwnerMonth,
            previousTargets.Select(x => x.AssignedUserId),
            previous.Year,
            previous.Month);

        var previousTargetAmount = previousTargets.Sum(x => x.TargetAmount);

        return new MonthlyTargetSummaryDto(
            Year: now.Year,
            Month: now.Month,
            TargetCount: currentTargets.Count,
            MonthLabel: monthLabel,
            TargetAmount: targetAmount,
            AchievedAmount: achieved,
            AttainmentPercent: attainment,
            RemainingAmount: remaining,
            DailyPaceNeeded: dailyPace,
            WonDeals: currentWon.Deals,
            DaysInMonth: daysInMonth,
            DaysElapsed: daysElapsed,
            DaysLeft: daysLeft,
            ExpectedPacePercent: expectedPace,
            Status: status,
            StatusTone: tone,
            Insight: insight,
            PreviousMonthTarget: previousTargetAmount,
            PreviousMonthAchieved: previousWon.Value,
            PreviousMonthAttainmentPercent: Percent(previousWon.Value, previousTargetAmount));
    }

    private static MonthlyTargetDto Map(
        MonthlyTargets target,
        WonRollup won,
        string ownerName,
        DateTime now)
    {
        var attainment = Percent(won.Value, target.TargetAmount);
        var (status, tone) = StatusFor(now, target.Year, target.Month, target.TargetAmount, won.Value);

        return new MonthlyTargetDto(
            Id: target.Id,
            Year: target.Year,
            Month: target.Month,
            AssignedUserId: target.AssignedUserId,
            OwnerName: ownerName,
            MonthLabel: MonthLabel(target.Year, target.Month),
            TargetAmount: target.TargetAmount,
            AchievedAmount: won.Value,
            AttainmentPercent: attainment,
            RemainingAmount: Math.Max(0m, target.TargetAmount - won.Value),
            WonDeals: won.Deals,
            Status: status,
            StatusTone: tone,
            Notes: target.Notes,
            IsCurrentMonth: target.Year == now.Year && target.Month == now.Month,
            CreationTime: target.CreationTime);
    }

    private static WonRollup SumWon(
        IReadOnlyDictionary<(Guid OwnerId, int Year, int Month), WonRollup> wonByOwnerMonth,
        IEnumerable<Guid> ownerIds,
        int year,
        int month)
    {
        var deals = 0;
        var value = 0m;

        foreach (var ownerId in ownerIds)
        {
            var won = WonFor(wonByOwnerMonth, ownerId, year, month);
            deals += won.Deals;
            value += won.Value;
        }

        return new WonRollup(deals, value);
    }

    private static WonRollup WonFor(
        IReadOnlyDictionary<(Guid OwnerId, int Year, int Month), WonRollup> wonByOwnerMonth,
        Guid ownerId,
        int year,
        int month) =>
        wonByOwnerMonth.GetValueOrDefault((ownerId, year, month));

    private static (string Status, string Tone) StatusFor(
        DateTime now,
        int year,
        int month,
        decimal target,
        decimal achieved)
    {
        if (target <= 0m)
        {
            return ("No target", "muted");
        }

        if (achieved >= target)
        {
            return ("Achieved", "success");
        }

        var monthStart = new DateTime(year, month, 1);
        var currentMonthStart = new DateTime(now.Year, now.Month, 1);

        if (monthStart < currentMonthStart)
        {
            return ("Missed", "danger");
        }

        if (monthStart > currentMonthStart)
        {
            return ("Planned", "info");
        }

        if (now.Day <= 3)
        {
            return ("Getting started", "info");
        }

        var expectedPace = Percent(now.Day, DateTime.DaysInMonth(year, month));

        return Percent(achieved, target) >= expectedPace
            ? ("On track", "info")
            : ("Behind pace", "warning");
    }

    private static string BuildInsight(
        string monthLabel,
        decimal target,
        decimal achieved,
        decimal remaining,
        int wonDeals,
        int targetCount,
        int daysLeft,
        decimal dailyPace)
    {
        if (target <= 0m)
        {
            return $"Set a revenue goal for at least one sales owner in {monthLabel} so won deals have a finish line.";
        }

        if (achieved >= target)
        {
            return daysLeft > 0
                ? $"{Money(achieved)} won against a {Money(target)} team goal — target achieved with {daysLeft} day(s) to spare."
                : $"{Money(achieved)} won against a {Money(target)} team goal — target achieved on the final day.";
        }

        var dealText = wonDeals == 1 ? "1 deal" : $"{wonDeals} deals";
        var ownerText = targetCount == 1 ? "1 target owner" : $"{targetCount} target owners";

        if (daysLeft > 0)
        {
            return $"{Money(remaining)} left to reach the {Money(target)} team goal with {daysLeft} day(s) remaining " +
                   $"({Money(dailyPace)}/day). {dealText} won by {ownerText} so far.";
        }

        return $"{Money(remaining)} left to reach the {Money(target)} team goal on the final day. " +
               $"{dealText} won by {ownerText} so far.";
    }

    private static void Apply(MonthlyTargets target, MonthlyTargetRequest request)
    {
        target.Year = request.Year;
        target.Month = request.Month;
        target.AssignedUserId = request.AssignedUserId;
        target.TargetAmount = decimal.Round(request.TargetAmount, 2);
        target.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
    }

    private static decimal Percent(decimal part, decimal whole) =>
        whole <= 0m ? 0m : decimal.Round(part * 100m / whole, 1);

    private static string MonthLabel(int year, int month) =>
        new DateTime(year, month, 1).ToString("MMMM yyyy", CultureInfo.InvariantCulture);

    private static string OwnerName(IReadOnlyDictionary<Guid, string> userNames, Guid userId) =>
        userNames.TryGetValue(userId, out var name) ? name : "Unknown owner";

    private static string Money(decimal value) =>
        "$" + value.ToString("N0", CultureInfo.InvariantCulture);

    private readonly record struct WonRollup(int Deals, decimal Value);
}
