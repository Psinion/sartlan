using Sartlan.Application.Validation;
using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Application.Data.Repositories.Projects;

public interface IChainLinksRepository
{
    IQueryable<ChainLink> GetChainLinksReadonly();

    Task<ChainLink?> GetChainLinkAsync(long id, CancellationToken cancellationToken = default);

    // The ChainLink that stands immediately before the given position of the Chain, or null when the
    // given position is the first one.
    Task<ChainLink?> GetPredecessorAsync(long projectId, int orderIndex, CancellationToken cancellationToken = default);

    // The link a Translation Run takes next: the earliest Pending one that has Source Text. A Pending
    // link without text is passed over, never translated and never a failure.
    Task<ChainLink?> GetNextPendingLinkAsync(long projectId, CancellationToken cancellationToken = default);
    
    Task<ChainLink> CreateAsync(ChainLink item, CancellationToken cancellationToken = default);
    
    Task Delete(ChainLink item);

    // Every link where a Model's draft is still kept under a different hand finish: the pairs the
    // candidate mining reads. A link nobody edited is not a pair, and a re-edited-to-identical one
    // says nothing.
    Task<List<TranslationEdit>> GetHandFinishedDraftsAsync(CancellationToken cancellationToken = default);
}