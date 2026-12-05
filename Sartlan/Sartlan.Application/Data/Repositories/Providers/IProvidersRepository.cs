using Sartlan.Domain.Entities.Providers;
using Sartlan.Domain.Enums;

namespace Sartlan.Application.Data.Repositories.Providers;

public interface IProvidersRepository
{
    Task<List<Provider>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Provider?> GetByTypeAsync(LlmProviderType type, CancellationToken cancellationToken = default);

    Task<Provider?> GetCurrentAsync(CancellationToken cancellationToken = default);

    Task<Provider> CreateAsync(Provider item, CancellationToken cancellationToken = default);
}
