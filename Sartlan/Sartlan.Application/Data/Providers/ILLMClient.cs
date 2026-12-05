using Sartlan.Domain.Enums;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Data.Providers;

// Speaks the HTTP dialect of one family of locally running model servers.
public interface ILLMClient
{
    bool Supports(LlmProviderType type);

    Task<OperationResult<LlmCompletion>> CompleteAsync(
        LlmCompletionRequest request,
        CancellationToken cancellationToken = default);

    Task<OperationResult<IReadOnlyList<string>>> ListModelsAsync(
        LlmModelsRequest request,
        CancellationToken cancellationToken = default);
}
