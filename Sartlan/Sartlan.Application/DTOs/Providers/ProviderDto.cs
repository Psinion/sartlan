using Sartlan.Domain.Enums;

namespace Sartlan.Application.DTOs.Providers;

public partial class ProviderDto
{
    public long Id { get; set; }

    public LlmProviderType Type { get; set; }

    public string ApiUrl { get; set; } = string.Empty;

    public string? Model { get; set; }

    // Sampler settings; null means "leave it to the model server".
    public double? Temperature { get; set; }

    public int? TopK { get; set; }

    public double? TopP { get; set; }

    public double? MinP { get; set; }

    public double? RepeatPenalty { get; set; }

    public int? MaxTokens { get; set; }

    public bool? Thinking { get; set; }

    // How much of the previous ChainLink a request carries, in characters.
    public int ContextTailBudgetChars { get; set; }

    // How many ChainLinks one Glossary Map scan request covers (ADR 0014).
    public int GlossaryScanBatchSize { get; set; }

    public bool IsCurrent { get; set; }
}
