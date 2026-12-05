using Sartlan.Application.Data.Repositories.Providers;
using Sartlan.Application.DTOs.Providers;
using Sartlan.Application.Mappings.Providers;
using Sartlan.Application.Modules.Providers.Queries;
using Sartlan.Application.Modules.Providers.Queries.Handlers;
using Sartlan.Application.OperationResults;

namespace Sartlan.Data.EF.Access.Handlers.Providers.Queries;

public class GetProvidersHandler : IGetProvidersHandler
{
    private readonly IProvidersRepository providersRepository;

    public GetProvidersHandler(IProvidersRepository providersRepository)
    {
        this.providersRepository = providersRepository;
    }

    public async Task<OperationResult<List<ProviderDto>>> Handle(
        GetProvidersQuery request,
        CancellationToken cancellationToken = default)
    {
        var providers = await providersRepository.GetAllAsync(cancellationToken);

        return providers.Select(provider => provider.ToDto()).ToList();
    }
}
