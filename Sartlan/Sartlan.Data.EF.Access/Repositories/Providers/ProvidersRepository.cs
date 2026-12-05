using Microsoft.EntityFrameworkCore;
using Sartlan.Application.Data.Repositories.Providers;
using Sartlan.Data.EF.Access.Contexts;
using Sartlan.Domain.Entities.Providers;
using Sartlan.Domain.Enums;

namespace Sartlan.Data.EF.Access.Repositories.Providers;

public class ProvidersRepository : IProvidersRepository
{
    private readonly MainDbContext context;

    public ProvidersRepository(MainDbContext context)
    {
        this.context = context;
    }

    public async Task<List<Provider>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await context.Providers
            .OrderBy(provider => provider.Type)
            .ToListAsync(cancellationToken);
    }

    public Task<Provider?> GetByTypeAsync(LlmProviderType type, CancellationToken cancellationToken = default)
    {
        return context.Providers.FirstOrDefaultAsync(provider => provider.Type == type, cancellationToken);
    }

    public Task<Provider?> GetCurrentAsync(CancellationToken cancellationToken = default)
    {
        return context.Providers.FirstOrDefaultAsync(provider => provider.IsCurrent, cancellationToken);
    }

    public async Task<Provider> CreateAsync(Provider item, CancellationToken cancellationToken = default)
    {
        await context.AddAsync(item, cancellationToken);

        return item;
    }
}
