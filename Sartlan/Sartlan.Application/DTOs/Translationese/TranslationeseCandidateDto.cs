namespace Sartlan.Application.DTOs.Translationese;

// One mined candidate for the Watchlist: a phrase the person keeps deleting from Model drafts.
// It binds nothing until a press turns it into an entry.
public partial class TranslationeseCandidateDto
{
    // The phrase as it appears in the drafts, lower case, words separated.
    public string Phrase { get; set; } = string.Empty;

    public int Occurrences { get; set; }

    // In how many Projects it appeared — one Project is a hint, not a habit.
    public int Projects { get; set; }
}
