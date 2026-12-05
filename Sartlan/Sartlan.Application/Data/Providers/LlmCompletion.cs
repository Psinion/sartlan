namespace Sartlan.Application.Data.Providers;

// What a model server answered. FinishReason says whether the answer ended by itself, and
// Thoughts holds the chain of thought when the server keeps it apart from the answer — neither
// of them is ever stored as part of a Translation.
public sealed record LlmCompletion(
    string Text,
    string? Model,
    string? FinishReason = null,
    string? Thoughts = null);
