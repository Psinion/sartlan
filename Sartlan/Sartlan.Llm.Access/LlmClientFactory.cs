using Sartlan.Application.Data.Providers;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Enums;

namespace Sartlan.Llm.Access;

public class LlmClientFactory : ILLMClientFactory
{
    private readonly IReadOnlyList<ILLMClient> clients;

    public LlmClientFactory(IEnumerable<ILLMClient> clients)
    {
        this.clients = clients.ToList();
    }

    public OperationResult<ILLMClient> GetClient(LlmProviderType type)
    {
        var client = clients.FirstOrDefault(candidate => candidate.Supports(type));

        if (client == null)
        {
            return OperationError.Failure(
                "unsupported_provider",
                $"Нет клиента, говорящего на протоколе {type}");
        }

        return new OperationResult<ILLMClient>(client);
    }
}
