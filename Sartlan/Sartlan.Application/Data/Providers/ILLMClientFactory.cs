using Sartlan.Application.OperationResults;
using Sartlan.Domain.Enums;

namespace Sartlan.Application.Data.Providers;

// Picks the client that speaks the dialect of the given provider.
public interface ILLMClientFactory
{
    OperationResult<ILLMClient> GetClient(LlmProviderType type);
}
