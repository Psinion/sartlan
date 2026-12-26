using Sartlan.Domain.Enums;

namespace Sartlan.Application.DTOs.Translationese;

public partial class TranslationeseEntryDto
{
    public long Id { get; set; }

    public string Pattern { get; set; } = string.Empty;

    public TranslationeseMatchKind Kind { get; set; }

    public string Note { get; set; } = string.Empty;

    // The language this construction is looked for in; the page shows it, the check filters by it.
    public string Language { get; set; } = "ru";

    public bool IsEnabled { get; set; }

    // How many stored Verdicts name this entry — the statistics a person prunes the Watchlist by.
    // An entry that never fired shows 0; a deleted one leaves the count behind and disappears.
    public int HitCount { get; set; }
}
