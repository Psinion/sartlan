using System.ComponentModel.DataAnnotations;
using Sartlan.Domain.Enums;

namespace Sartlan.Domain.Entities.Translationese;

// One entry of the app-wide Translationese Watchlist: a fixed turn of Russian — канцелярит or a
// calque — that Translation Checks flag wherever a Translation shows it. The Note is the fix the
// Editing Pass is told, the one thing a bare quotation cannot carry.
//
// The Watchlist is global like this row: it belongs to no Project, because it describes habits of
// Russian rather than of one book. It reaches no prompt — a check reads it, and the Editing Pass is
// told only the few constructions this Translation actually shows.
public class TranslationeseEntry : Entity<long>
{
    // Phrase words may end in `*` for a stem («представля* собой»); a Regex is used whole.
    [Required]
    public string Pattern { get; set; } = string.Empty;

    [Required]
    public TranslationeseMatchKind Kind { get; set; } = TranslationeseMatchKind.Phrase;

    // The one-line fix that travels into the complaint: «заменить простым глаголом: …».
    [Required]
    public string Note { get; set; } = string.Empty;

    // Which language a Translation has to be written in for this construction to be looked for.
    // The constructions are habits of the target language, so one day a list for another target
    // joins this table rather than diluting it.
    [Required]
    public string Language { get; set; } = "ru";

    // A construction that stopped firing is switched off long before it is deleted, so the
    // statistics stay readable while the person decides.
    [Required]
    public bool IsEnabled { get; set; } = true;

    [Required]
    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
