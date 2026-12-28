using Sartlan.Domain.Entities.Providers;
using Sartlan.Domain.Enums;

namespace Sartlan.Application.Data.Providers;

// What a model server has to be told to produce one translation.
public sealed record LlmCompletionRequest(
    LlmProviderType Provider,
    string ApiUrl,
    string? Model,
    IReadOnlyList<LlmMessage> Messages,
    ModelParameters Parameters)
{
    // Why this request is going out, in the words the journal shows; an unlabelled call still gets
    // journaled, just as an anonymous one.
    public string? Label { get; init; }

    // The Project the call serves, so the journal page can filter by it.
    public long? ProjectId { get; init; }
}
