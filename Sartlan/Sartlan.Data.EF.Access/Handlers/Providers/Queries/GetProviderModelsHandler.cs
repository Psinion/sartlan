using Sartlan.Application.Data.Providers;
using Sartlan.Application.Data.Repositories.Providers;
using Sartlan.Application.Modules.Providers.Queries;
using Sartlan.Application.Modules.Providers.Queries.Handlers;
using Sartlan.Application.OperationResults;

namespace Sartlan.Data.EF.Access.Handlers.Providers.Queries;

public class GetProviderModelsHandler : IGetProviderModelsHandler
{
    private readonly IProvidersRepository providersRepository;
    private readonly ILLMClientFactory llmClientFactory;

    public GetProviderModelsHandler(IProvidersRepository providersRepository, ILLMClientFactory llmClientFactory)
    {
        this.providersRepository = providersRepository;
        this.llmClientFactory = llmClientFactory;
    }

    public async Task<OperationResult<List<string>>> Handle(
        GetProviderModelsQuery request,
        CancellationToken cancellationToken = default)
    {
        var client = llmClientFactory.GetClient(request.Type);

        if (!client.IsSuccess)
        {
            return new OperationResult<List<string>>(client.Error);
        }

        // The dialog may ask about an address that is typed in but not saved yet.
        var apiUrl = !string.IsNullOrWhiteSpace(request.ApiUrl)
            ? request.ApiUrl
            : (await providersRepository.GetByTypeAsync(request.Type, cancellationToken))?.ApiUrl;

        if (string.IsNullOrWhiteSpace(apiUrl))
        {
            return OperationError.NotFound("not_configured", "Провайдер ещё не настроен");
        }

        var models = await client.Value!.ListModelsAsync(
            new LlmModelsRequest(request.Type, apiUrl),
            cancellationToken);

        if (!models.IsSuccess)
        {
            return new OperationResult<List<string>>(models.Error);
        }

        return models.Value!.ToList();
    }
}
