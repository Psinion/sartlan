namespace Sartlan.Application.Data.Providers;

// What a model server answered.
public sealed record LlmCompletion(string Text, string? Model);
