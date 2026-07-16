using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Application.Data.Repositories.Projects;

public interface IChainLinksRepository
{
    IQueryable<ChainLink> GetChainLinksReadonly();

    Task<ChainLink?> GetChainLink(long id, CancellationToken cancellationToken = default);
    
    Task<ChainLink> CreateAsync(ChainLink item, CancellationToken cancellationToken = default);
}