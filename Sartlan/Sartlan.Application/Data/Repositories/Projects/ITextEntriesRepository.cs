using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Application.Data.Repositories.Projects;

public interface ITextEntriesRepository
{
    IQueryable<TextEntry> GetTextEntriesReadonly();

    Task<TextEntry?> GetTextEntryAsync(long id, CancellationToken cancellationToken = default);

    Task<List<TextEntry>> GetByIdsAsync(IEnumerable<long> ids, CancellationToken cancellationToken = default);

    // The whole table of one Project in reading order — the shape import merges into and export
    // writes out of.
    Task<List<TextEntry>> GetAllByProjectAsync(long projectId, CancellationToken cancellationToken = default);

    // One page of the table in reading order, with the whole count beside it.
    Task<(List<TextEntry> Items, int Total)> GetPageAsync(
        long projectId, int skip, int take, CancellationToken cancellationToken = default);

    // The entries a Translation Run takes next: the earliest Pending ones that have Source Text and
    // wait on no representative of their own — duplicates are filled, never sent.
    Task<List<TextEntry>> GetNextPendingAsync(long projectId, int max, CancellationToken cancellationToken = default);

    // The entries a Reference Re-check Run takes next (ADR 0019): the earliest Completed, un-collapsed
    // ones nobody has re-checked yet and nobody has dismissed.
    Task<List<TextEntry>> GetNextRecheckableAsync(long projectId, int max, CancellationToken cancellationToken = default);

    // Already Completed entries standing before a position, most recent first — the context an
    // Entry Batch continues.
    Task<List<TextEntry>> GetCompletedBeforeAsync(
        long projectId, long orderIndex, int limit, CancellationToken cancellationToken = default);

    // The whole table counted for the progress line: the same predicates the grid and the two Run
    // modes use — Translated, needs a reader's look, still owed a Reference Re-check — without
    // fetching the rows.
    Task<(int Total, int Translated, int NeedsReview, int RecheckPending)> GetSummaryCountsAsync(
        long projectId, CancellationToken cancellationToken = default);

    // The duplicates waiting under the given representatives: the lines a Model Translation fills
    // as it lands.
    Task<List<TextEntry>> GetDuplicatesOfAsync(
        IEnumerable<long> representativeIds, CancellationToken cancellationToken = default);

    Task<TextEntry> CreateAsync(TextEntry item, CancellationToken cancellationToken = default);

    void Update(TextEntry item);
}
