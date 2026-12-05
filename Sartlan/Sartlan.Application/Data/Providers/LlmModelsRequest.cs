using Sartlan.Domain.Enums;

namespace Sartlan.Application.Data.Providers;

// Reading the model list of a server. ApiUrl may be a URL the user has typed into the
// settings dialog but not saved yet.
public sealed record LlmModelsRequest(LlmProviderType Provider, string ApiUrl);
