using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Providers;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Enums;

namespace Sartlan.Application.Modules.Providers.Commands;

// Creates the settings of a provider the first time and overwrites them afterwards.
public record UpdateProviderCommand : ICommand<OperationResult<ProviderDto>>
{
    [JsonIgnore]
    public LlmProviderType Type { get; set; }

    [Required]
    public string ApiUrl { get; init; } = string.Empty;

    public string? Model { get; init; }
}
