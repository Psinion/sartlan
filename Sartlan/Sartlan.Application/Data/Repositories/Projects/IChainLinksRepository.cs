using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Application.Data.Repositories.Projects;

public interface IChainLinksRepository
{
    IQueryable<ChainLink> GetChainLinksReadonly();

    Task<ChainLink?> GetChainLinkAsync(long id, CancellationToken cancellationToken = default);

    // The ChainLink that stands immediately before the given position of the Chain, or null when the
    // given position is the first one.
    Task<ChainLink?> GetPredecessorAsync(long projectId, int orderIndex, CancellationToken cancellationToken = default);
    
    Task<ChainLink> CreateAsync(ChainLink item, CancellationToken cancellationToken = default);
    
    Task Delete(ChainLink item);
}