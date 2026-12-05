namespace Sartlan.Application.Data.Providers;

// A message sent to a model server.
public sealed record LlmMessage(string Role, string Content);
