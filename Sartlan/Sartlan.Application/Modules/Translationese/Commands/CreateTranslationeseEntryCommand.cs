using System.ComponentModel.DataAnnotations;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Translationese;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Enums;

namespace Sartlan.Application.Modules.Translationese.Commands;

// Adds a construction to the app-wide Translationese Watchlist. The Pattern is tried where it will
// be used — the check's own matcher — because a pattern that cannot compile would silently stop
// the check the moment it is saved.
public record CreateTranslationeseEntryCommand : ICommand<OperationResult<TranslationeseEntryDto>>
{
    [Required]
    public string Pattern { get; init; } = string.Empty;

    public TranslationeseMatchKind Kind { get; init; } = TranslationeseMatchKind.Phrase;

    [Required]
    public string Note { get; init; } = string.Empty;

    // The language this construction is looked for in; empty means "the language we translate into".
    public string? Language { get; init; }
}
