using Sartlan.Application.Data.Providers;

namespace Sartlan.Application.DTOs.Llm;

// One line of the model-call journal: what was sent, what came back, how long the server thought.
// It never reaches the database — the journal lives exactly as long as the process does.
public sealed record LlmCallEntryDto
{
    public required DateTime At { get; init; }

    public long? ProjectId { get; init; }

    // Why the call went out; see LlmCallLabels and its TS mirror.
    public required string Label { get; init; }

    public required string Provider { get; init; }

    public string? Model { get; init; }

    public required IReadOnlyList<LlmMessage> Messages { get; init; }

    public bool Success { get; init; }

    public string? Response { get; init; }

    public string? ErrorCode { get; init; }

    public string? ErrorDescription { get; init; }

    public long DurationMs { get; init; }

    // The model server's own verdict on the answer ("stop", "length"); a cut-off answer is visible
    // here before any check names it.
    public string? FinishReason { get; init; }
}
