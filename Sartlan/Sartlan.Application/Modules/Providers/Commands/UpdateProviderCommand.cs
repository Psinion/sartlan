using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Providers;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Entities.Providers;
using Sartlan.Domain.Enums;

namespace Sartlan.Application.Modules.Providers.Commands;

// Creates the settings of a provider the first time and overwrites them afterwards.
// An empty sampler field is stored empty, which means "ask the server nothing".
public record UpdateProviderCommand : ICommand<OperationResult<ProviderDto>>
{
    [JsonIgnore]
    public LlmProviderType Type { get; set; }

    [Required]
    public string ApiUrl { get; init; } = string.Empty;

    public string? Model { get; init; }

    public double? Temperature { get; init; }

    public int? TopK { get; init; }

    public double? TopP { get; init; }

    public double? MinP { get; init; }

    public double? RepeatPenalty { get; init; }

    public int? MaxTokens { get; init; }

    public bool? Thinking { get; init; }

    public int? ContextTailBudgetChars { get; init; }

    // ChainLinks scanned together in one Glossary Map request; a per-run knob, not a sampling one.
    public int? GlossaryScanBatchSize { get; init; }

    public ModelParameters ToModelParameters()
        => new(Temperature, TopK, TopP, MinP, RepeatPenalty, MaxTokens, Thinking);

    // A bad sampler is answered by the server with silent garbage rather than with an error,
    // so nonsense is rejected before it reaches the model.
    public bool HasParametersInRange()
        => Temperature is null or (>= 0 and <= 2)
           && TopK is null or >= 0
           && TopP is null or (>= 0 and <= 1)
           && MinP is null or (>= 0 and <= 1)
           && RepeatPenalty is null or >= 1
           && MaxTokens is null or > 0
           && ContextTailBudgetChars is null or >= 0
           && GlossaryScanBatchSize is null or >= 1;
}
