using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Application.Data.Repositories.Projects;

public interface IChainLinksRepository
{
    Task<ChainLink> CreateAsync(ChainLink item, CancellationToken cancellationToken = default);
}