using Microsoft.EntityFrameworkCore;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Application.CRM;

/// <summary>
/// Builds the smart follow-up queue from active (unconverted) leads.
/// The intelligence is computed on read, so it always reflects the latest
/// follow-up dates without storing derived state.
/// </summary>
public sealed class CrmFollowUpsService : ICrmFollowUpsService
{
    private const int MaxNoteLength = 400;
    private const int RemarksMaxLength = 1000;

    private readonly IApplicationDbContext _db;
    private readonly IDateTimeProvider _clock;

    public CrmFollowUpsService(IApplicationDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<CrmFollowUpsBoardDto> GetBoardAsync(CancellationToken cancellationToken = default)
    {
        var today = _clock.UtcNow.Date;

        var leads = await _db.CrmLeads
            .AsNoTracking()
            .Where(x => !x.IsConvertedToDeal)
            .ToListAsync(cancellationToken);

        var stages = await _db.LeadStages
            .AsNoTracking()
            .ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);

        var sources = await _db.LeadSources
            .AsNoTracking()
            .ToDictionaryAsync(x => x.Id, x => x.Name, cancellationToken);

        var users = await _db.Users
            .AsNoTracking()
            .Where(x => !x.IsHost)
            .ToDictionaryAsync(
                x => x.Id,
                x => string.IsNullOrWhiteSpace(x.DisplayName) ? x.Email : x.DisplayName,
                cancellationToken);

        var rows = leads
            .Select(lead => BuildRow(lead, stages, sources, users, today))
            .OrderByDescending(x => x.PriorityScore)
            .ThenBy(x => x.NextFollowUpDate ?? DateTime.MaxValue)
            .ThenByDescending(x => x.EstimatedBudget)
            .ToList();

        var overdue = rows.Where(x => x.Bucket == FollowUpBuckets.Overdue).ToList();
        var dueToday = rows.Where(x => x.Bucket == FollowUpBuckets.Today).ToList();
        var upcoming = rows
            .Where(x => x.Bucket == FollowUpBuckets.Upcoming)
            .ToList();

        var summary = new CrmFollowUpsSummaryDto(
            TotalActive: rows.Count,
            OverdueCount: overdue.Count,
            DueTodayCount: dueToday.Count,
            UpcomingCount: upcoming.Count(x => x.DaysUntilFollowUp is >= 0 and <= 7),
            LaterCount: upcoming.Count(x => x.DaysUntilFollowUp > 7),
            UnscheduledCount: rows.Count(x => x.Bucket == FollowUpBuckets.Unscheduled),
            OverdueValue: overdue.Sum(x => x.EstimatedBudget),
            PipelineValue: rows.Sum(x => x.EstimatedBudget),
            OldestOverdueDays: overdue.Count == 0
                ? 0
                : overdue.Max(x => Math.Abs(x.DaysUntilFollowUp ?? 0)),
            GeneratedAtUtc: _clock.UtcNow);

        return new CrmFollowUpsBoardDto(summary, rows);
    }

    public async Task RescheduleAsync(
        Guid id,
        CrmFollowUpUpdateRequest request,
        CancellationToken cancellationToken = default)
    {
        var lead = await _db.CrmLeads
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new NotFoundException(nameof(CrmLeads), id);

        var now = _clock.UtcNow;

        lead.NextFollowUpDate = request.NextFollowUpDate?.Date;

        var note = request.Note?.Trim();
        if (!string.IsNullOrWhiteSpace(note))
        {
            if (note.Length > MaxNoteLength)
            {
                note = note[..MaxNoteLength];
            }

            var stamp = now.ToString("yyyy-MM-dd HH:mm");
            var line = $"[{stamp}] {note}";
            var existing = lead.Remarks?.Trim();

            var merged = string.IsNullOrWhiteSpace(existing)
                ? line
                : existing + Environment.NewLine + line;

            if (merged.Length > RemarksMaxLength)
            {
                merged = merged[^RemarksMaxLength..];
                var firstBreak = merged.IndexOf('\n');
                if (firstBreak is > 0 and < 80)
                {
                    merged = merged[(firstBreak + 1)..];
                }
            }

            lead.Remarks = merged;
        }

        // The audit interceptor stamps LastModificationTime/LastModifierId
        // and rotates the concurrency stamp on save.
        await _db.SaveChangesAsync(cancellationToken);
    }

    private static CrmFollowUpDto BuildRow(
        CrmLeads lead,
        IReadOnlyDictionary<Guid, string> stages,
        IReadOnlyDictionary<Guid, string> sources,
        IReadOnlyDictionary<Guid, string> users,
        DateTime today)
    {
        int? daysUntil = lead.NextFollowUpDate is DateTime date
            ? (int)(date.Date - today).TotalDays
            : null;

        var bucket = daysUntil switch
        {
            null => FollowUpBuckets.Unscheduled,
            < 0 => FollowUpBuckets.Overdue,
            0 => FollowUpBuckets.Today,
            _ => FollowUpBuckets.Upcoming
        };

        var status = bucket switch
        {
            FollowUpBuckets.Overdue => "Overdue",
            FollowUpBuckets.Today => "Due today",
            FollowUpBuckets.Upcoming => "Upcoming",
            _ => "Not scheduled"
        };

        var ageDays = Math.Max(0, (int)(today - lead.CreationTime.Date).TotalDays);
        var score = CalculateScore(bucket, daysUntil, lead.EstimatedBudget, lead.AssignedUserId, ageDays);
        var priority = score switch
        {
            >= 80 => "Critical",
            >= 60 => "High",
            >= 40 => "Medium",
            _ => "Low"
        };

        return new CrmFollowUpDto(
            Id: lead.Id,
            Name: lead.Name,
            CompanyName: lead.CompanyName,
            Email: lead.Email,
            Phone: lead.Phone,
            EstimatedBudget: lead.EstimatedBudget,
            NextFollowUpDate: lead.NextFollowUpDate,
            ExpectedCloseDate: lead.ExpectedCloseDate,
            Remarks: lead.Remarks,
            LeadStageId: lead.LeadStageId,
            LeadStageName: NameOf(stages, lead.LeadStageId),
            LeadSourceName: NameOf(sources, lead.LeadSourceId),
            AssignedUserId: lead.AssignedUserId,
            AssignedUserName: lead.AssignedUserId is Guid userId ? NameOf(users, userId) : null,
            CreationTime: lead.CreationTime,
            Bucket: bucket,
            Status: status,
            DaysUntilFollowUp: daysUntil,
            PriorityScore: score,
            PriorityLabel: priority,
            SuggestedAction: BuildSuggestedAction(bucket, daysUntil, lead.AssignedUserId));
    }

    private static int CalculateScore(
        string bucket,
        int? daysUntil,
        decimal budget,
        Guid? assignedUserId,
        int ageDays)
    {
        var score = bucket switch
        {
            FollowUpBuckets.Overdue => 60 + Math.Min(30, Math.Abs(daysUntil ?? 0) * 2),
            FollowUpBuckets.Today => 55,
            FollowUpBuckets.Upcoming when daysUntil <= 3 => 45 - (daysUntil ?? 0) * 3,
            FollowUpBuckets.Upcoming when daysUntil <= 7 => 30,
            FollowUpBuckets.Upcoming => 12,
            _ => 10
        };

        score += budget switch
        {
            >= 100_000m => 20,
            >= 50_000m => 15,
            >= 10_000m => 10,
            > 0m => 5,
            _ => 0
        };

        if (assignedUserId is null)
        {
            score += 4;
        }

        if (ageDays >= 30)
        {
            score += 5;
        }
        else if (ageDays >= 14)
        {
            score += 3;
        }

        return Math.Clamp(score, 0, 100);
    }

    private static string BuildSuggestedAction(string bucket, int? daysUntil, Guid? assignedUserId)
    {
        var action = bucket switch
        {
            FollowUpBuckets.Overdue =>
                $"Follow up now — overdue by {Math.Abs(daysUntil ?? 0)} {DayWord(Math.Abs(daysUntil ?? 0))}",
            FollowUpBuckets.Today => "Follow up today",
            FollowUpBuckets.Upcoming when daysUntil <= 7 =>
                $"Prepare for follow-up in {daysUntil} {DayWord(daysUntil ?? 0)}",
            FollowUpBuckets.Upcoming => "Scheduled for later",
            _ => "Schedule the first follow-up"
        };

        return assignedUserId is null
            ? action + " · no owner"
            : action;
    }

    private static string DayWord(int days) => days == 1 ? "day" : "days";

    private static string NameOf(IReadOnlyDictionary<Guid, string> lookup, Guid id) =>
        lookup.TryGetValue(id, out var name) ? name : "-";

    private static class FollowUpBuckets
    {
        public const string Overdue = "overdue";
        public const string Today = "today";
        public const string Upcoming = "upcoming";
        public const string Unscheduled = "unscheduled";
    }
}
