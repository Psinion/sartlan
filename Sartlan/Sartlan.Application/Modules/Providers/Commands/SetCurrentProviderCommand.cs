using System.Text.Json.Serialization;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Providers;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Enums;

namespace Sartlan.Application.Modules.Providers.Commands;

public record SetCurrentProviderCommand : ICommand<OperationResult<ProviderDto>>
{
    [JsonIgnore]
    public LlmProviderType Type { get; set; }
}
