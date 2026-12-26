using System.ComponentModel.DataAnnotations;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Translationese;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Enums;

namespace Sartlan.Application.Modules.Translationese.Commands;

// Rewrites a Watchlist entry or switches it off. Switching off is the polite half of deleting: the
// findings stop being written, the statistics of what was already written stay readable.
public record UpdateTranslationeseEntryCommand : ICommand<OperationResult<TranslationeseEntryDto>>
{
    [System.Text.Json.Serialization.JsonIgnore]
    public long Id { get; set; }

    [Required]
    public string Pattern { get; init; } = string.Empty;

    public TranslationeseMatchKind Kind { get; init; } = TranslationeseMatchKind.Phrase;

    [Required]
    public string Note { get; init; } = string.Empty;

    public bool IsEnabled { get; init; } = true;

    // The language this construction is looked for in; empty means "the language we translate into".
    public string? Language { get; init; }
}
