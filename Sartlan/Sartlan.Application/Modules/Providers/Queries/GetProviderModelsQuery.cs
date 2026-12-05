using System.Text.Json.Serialization;
using Sartlan.Application.Data;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Enums;

namespace Sartlan.Application.Modules.Providers.Queries;

// Asks a model server which models it serves. ApiUrl overrides the saved address, so the
// settings dialog can read the list of an address that has not been saved yet.
public record GetProviderModelsQuery : IQuery<OperationResult<List<string>>>
{
    [JsonIgnore]
    public LlmProviderType Type { get; set; }

    public string? ApiUrl { get; init; }
}
