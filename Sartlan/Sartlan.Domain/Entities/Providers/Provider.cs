using System.ComponentModel.DataAnnotations;
using Sartlan.Domain.Enums;

namespace Sartlan.Domain.Entities.Providers;

// A model server the app translates with. Exactly one provider is current at a time.
public class Provider : Entity<long>
{
    // How much of the previous ChainLink is carried into a request, in characters.
    public const int DefaultContextTailBudgetChars = 4000;

    // How many ChainLinks one Glossary scan request covers; a bigger batch means fewer model calls.
    public const int DefaultGlossaryScanBatchSize = 4;

    [Required]
    public LlmProviderType Type { get; set; }

    // Root of the server without a trailing slash and without the "/v1" suffix.
    [Required]
    public string ApiUrl { get; set; } = string.Empty;

    // Empty means "whichever model the server has loaded".
    public string? Model { get; set; }

    // Sampler settings of this server; read together as ModelParameters.
    public double? Temperature { get; set; }

    public int? TopK { get; set; }

    public double? TopP { get; set; }

    public double? MinP { get; set; }

    public double? RepeatPenalty { get; set; }

    public int? MaxTokens { get; set; }

    public bool? Thinking { get; set; }

    [Required]
    public int ContextTailBudgetChars { get; set; } = DefaultContextTailBudgetChars;

    // ChainLinks scanned together in one Glossary Map request (ADR 0014); never sent to the server.
    [Required]
    public int GlossaryScanBatchSize { get; set; } = DefaultGlossaryScanBatchSize;

    [Required]
    public bool IsCurrent { get; set; }

    [Required]
    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public void MakeCurrent()
    {
        IsCurrent = true;
    }

    public void StepAside()
    {
        IsCurrent = false;
    }

    // What a translation request is told to sample with.
    public ModelParameters Parameters
        => new(Temperature, TopK, TopP, MinP, RepeatPenalty, MaxTokens, Thinking);

    // The first settings of a provider kind: a row always carries address, Model and sampling.
    public static Provider Configure(
        LlmProviderType type,
        string apiUrl,
        string? model,
        ModelParameters parameters,
        int contextTailBudgetChars,
        int glossaryScanBatchSize,
        bool isCurrent)
    {
        var provider = new Provider
        {
            Type = type,
            IsCurrent = isCurrent,
            CreatedAt = DateTime.UtcNow
        };

        provider.Reconfigure(apiUrl, model, parameters, contextTailBudgetChars, glossaryScanBatchSize);
        provider.UpdatedAt = null;

        return provider;
    }

    public void Reconfigure(
        string apiUrl,
        string? model,
        ModelParameters parameters,
        int contextTailBudgetChars,
        int glossaryScanBatchSize)
    {
        ApiUrl = apiUrl;
        Model = model;
        ContextTailBudgetChars = contextTailBudgetChars;
        GlossaryScanBatchSize = glossaryScanBatchSize;

        Temperature = parameters.Temperature;
        TopK = parameters.TopK;
        TopP = parameters.TopP;
        MinP = parameters.MinP;
        RepeatPenalty = parameters.RepeatPenalty;
        MaxTokens = parameters.MaxTokens;
        Thinking = parameters.Thinking;

        UpdatedAt = DateTime.UtcNow;
    }
}
