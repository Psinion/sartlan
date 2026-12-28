using Microsoft.EntityFrameworkCore;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Data.EF.Access.Contexts;
using Sartlan.Domain.Entities.Projects;
using Sartlan.Domain.Enums;

namespace Sartlan.Data.EF.Access.Repositories.Projects;

public class TextEntriesRepository : ITextEntriesRepository
{
    private readonly MainDbContext context;

    public TextEntriesRepository(MainDbContext context)
    {
        this.context = context;
    }

    public IQueryable<TextEntry> GetTextEntriesReadonly() => context.TextEntries.AsNoTracking();

    public Task<TextEntry?> GetTextEntryAsync(long id, CancellationToken cancellationToken = default)
        => context.TextEntries.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<List<TextEntry>> GetByIdsAsync(IEnumerable<long> ids, CancellationToken cancellationToken = default)
        => context.TextEntries.Where(x => ids.Contains(x.Id)).ToListAsync(cancellationToken);

    public Task<List<TextEntry>> GetAllByProjectAsync(long projectId, CancellationToken cancellationToken = default)
        => context.TextEntries
            .Where(x => x.ProjectId == projectId)
            .OrderBy(x => x.OrderIndex)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);

    public async Task<(List<TextEntry> Items, int Total)> GetPageAsync(
        long projectId, int skip, int take, CancellationToken cancellationToken = default)
    {
        var query = context.TextEntries.Where(x => x.ProjectId == projectId);

        var items = await query
            .OrderBy(x => x.OrderIndex)
            .ThenBy(x => x.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

        var total = await query.CountAsync(cancellationToken);

        return (items, total);
    }

    public Task<List<TextEntry>> GetNextPendingAsync(
        long projectId, int max, CancellationToken cancellationToken = default)
        => context.TextEntries
            .Where(x => x.ProjectId == projectId
                        && x.Status == TextEntryStatus.Pending
                        && x.DuplicateOfId == null
                        && x.Sources != "")
            .OrderBy(x => x.OrderIndex)
            .ThenBy(x => x.Id)
            .Take(max)
            .ToListAsync(cancellationToken);

    // The re-check queue (ADR 0019): finished, representative lines once read at most, and a
    // Dismissed Verdict means "someone has looked at this one" — the Re-check leaves it alone.
    public Task<List<TextEntry>> GetNextRecheckableAsync(
        long projectId, int max, CancellationToken cancellationToken = default)
        => context.TextEntries
            .Where(x => x.ProjectId == projectId
                        && x.Status == TextEntryStatus.Completed
                        && !x.ReferenceChecked
                        && !x.IsReviewed
                        && x.DuplicateOfId == null
                        && x.Translation != null
                        && x.Translation != "")
            .OrderBy(x => x.OrderIndex)
            .ThenBy(x => x.Id)
            .Take(max)
            .ToListAsync(cancellationToken);

    public Task<List<TextEntry>> GetCompletedBeforeAsync(
        long projectId, long orderIndex, int limit, CancellationToken cancellationToken = default)
        => context.TextEntries
            .Where(x => x.ProjectId == projectId
                        && x.OrderIndex < orderIndex
                        && x.Status == TextEntryStatus.Completed
                        && x.Translation != null)
            .OrderByDescending(x => x.OrderIndex)
            .ThenByDescending(x => x.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);

    public async Task<(int Total, int Translated, int NeedsReview, int RecheckPending)> GetSummaryCountsAsync(
        long projectId, CancellationToken cancellationToken = default)
    {
        var query = context.TextEntries.Where(x => x.ProjectId == projectId);

        var total = await query.CountAsync(cancellationToken);

        var translated = await query.CountAsync(
            x => x.Translation != null && x.Translation != "", cancellationToken);

        // The mirror of needsReview on the page: findings nobody dismissed, or a Translation the
        // Repair Pass rewrote.
        var needsReview = await query.CountAsync(
            x => !x.IsReviewed && (x.Reattempted || (x.Verdict != null && x.Verdict != "")),
            cancellationToken);

        // The same queue GetNextRecheckableAsync walks (ADR 0019), counted instead of fetched.
        var recheckPending = await query.CountAsync(
            x => x.Status == TextEntryStatus.Completed
                 && !x.ReferenceChecked
                 && !x.IsReviewed
                 && x.DuplicateOfId == null
                 && x.Translation != null
                 && x.Translation != "",
            cancellationToken);

        return (total, translated, needsReview, recheckPending);
    }

    public Task<List<TextEntry>> GetDuplicatesOfAsync(
        IEnumerable<long> representativeIds, CancellationToken cancellationToken = default)
        => context.TextEntries
            .Where(x => x.DuplicateOfId != null && representativeIds.Contains(x.DuplicateOfId.Value))
            .ToListAsync(cancellationToken);

    public async Task<TextEntry> CreateAsync(TextEntry item, CancellationToken cancellationToken = default)
    {
        await context.TextEntries.AddAsync(item, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        return item;
    }

    public void Update(TextEntry item) => context.TextEntries.Update(item);
}
