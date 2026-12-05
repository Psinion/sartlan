using Sartlan.Domain.Entities.Providers;
using Sartlan.Domain.Enums;

namespace Sartlan.Application.Data.Providers;

// What a model server has to be told to produce one translation.
public sealed record LlmCompletionRequest(
    LlmProviderType Provider,
    string ApiUrl,
    string? Model,
    IReadOnlyList<LlmMessage> Messages,
    ModelParameters Parameters);
