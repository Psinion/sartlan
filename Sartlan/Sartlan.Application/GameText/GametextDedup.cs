using Sartlan.Application.Validation;
using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Application.GameText;

// Which game lines repeat the same words, and what their repetition means (ADR 0017). Only a
// group's representative is ever sent to the model; a repeated line gets the Model Translation
// copied to it as it arrives, so a repeated line reads identically all over the game unless a
// person deliberately makes one copy differ. A hand edit cleared DuplicateOfId before this pass
// ever sees the entry again — collapsed entries stay where they were put.
public static class GametextDedup
{
    // Collapsed counts entries newly pointed at a representative; Filled counts those that got a
    // Translation straight away because their representative already had one — a fresh duplicate
    // of a line translated last week is done at import, not at the next pass.
    public sealed record Result(int Collapsed, int Filled);

    public static Result Assign(IReadOnlyList<TextEntry> entries, string sourceLanguage, string? referenceLanguage)
    {
        var groups = new Dictionary<string, TextEntry>(StringComparer.Ordinal);
        var collapsed = 0;
        var filled = 0;

        // OrderIndex order decides the representative: the earliest line of the group leads.
        foreach (var entry in entries.OrderBy(entry => entry.OrderIndex))
        {
            // An entry already collapsed onto a representative stays collapsed.
            if (entry.DuplicateOfId is not null)
            {
                continue;
            }

            var key = KeyOf(entry, sourceLanguage, referenceLanguage);

            if (key is null)
            {
                continue;
            }

            if (!groups.TryGetValue(key, out var leader))
            {
                groups[key] = entry;
                continue;
            }

            entry.DuplicateOfId = leader.Id;
            collapsed += 1;

            if (!string.IsNullOrWhiteSpace(leader.Translation))
            {
                Fill(entry, leader);
                filled += 1;
            }
        }

        return new Result(collapsed, filled);
    }

    // A Model Translation copied onto a duplicate: same words, same findings, same draft. It brings
    // its Verdict along because the same findings were found; the duplicate can still be Dismissed
    // or edited on its own.
    public static void Fill(TextEntry duplicate, TextEntry representative)
    {
        duplicate.Translation = representative.Translation;
        duplicate.DraftTranslation = representative.DraftTranslation;
        duplicate.Verdict = representative.Verdict;
        duplicate.Status = representative.Status;
        duplicate.Duration = representative.Duration;
    }

    // The key of a duplicate group: the Source Language text, normalized the way terms are. When
    // the Project has a Reference Language, its text joins the key — the same English over a
    // different original may mean something different, and those lines are not the same line.
    private static string? KeyOf(TextEntry entry, string sourceLanguage, string? referenceLanguage)
    {
        var sources = GametextSources.Read(entry.Sources);

        var source = PlainText.Normalize(GametextSources.Of(sources, sourceLanguage));
        var reference = referenceLanguage is null
            ? string.Empty
            : PlainText.Normalize(GametextSources.Of(sources, referenceLanguage)) ?? string.Empty;

        return source is null || source.Length == 0 ? null : $"{source}\u0000{reference}";
    }
}
