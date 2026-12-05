namespace Sartlan.Domain.Entities.Providers;

// How the model behind a Provider samples its answer. An absent value means "say nothing to
// the server, let it use its own default"; Thinking is the exception — the chat templates of
// reasoning models read a missing flag as off, so the app sends it explicitly.
public sealed record ModelParameters(
    double? Temperature,
    int? TopK,
    double? TopP,
    double? MinP,
    double? RepeatPenalty,
    int? MaxTokens,
    bool? Thinking)
{
    // The sampling the app measured to translate without looping; the settings dialog starts
    // from it, and a Provider row that has never been saved stores it.
    public static ModelParameters Default { get; } = new(0.6, 64, 0.9, 0.05, 1.1, 3072, false);
}
