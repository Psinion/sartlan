namespace Sartlan.Application.Glossary;

// Which entries of a Project's Glossary a single request is told about.
//
// A whole Glossary in front of a small model does two bad things at once: it fills the context with
// terms this ChainLink never mentions, and it invites the model to reach for a term it was shown
// instead of translating what stands in front of it. So a request carries only the terms it can
// actually need, and only as many as fit.
//
// Selection is generous on purpose — a term counts when it begins a longer word — because this
// decides what the model is merely reminded of. What the checks enforce stays strict.
public static class GlossaryFilter
{
    // A short Glossary read in order is worth more to a small model than a long one it skims.
    public const int MaxEntriesPerRequest = 30;

    // Terms of this ChainLink's Source Text, most mentioned first; ties go to the longer term, which
    // is the more specific one.
    public static IReadOnlyList<GlossaryEntry> ForSource(
        IEnumerable<GlossaryEntry> entries,
        string? sourceText,
        int cap = MaxEntriesPerRequest)
        => Cap(
            entries
                .Where(entry => entry.Approved)
                .Select(entry => (entry, Score: TermMatch.CountGenerous(sourceText, entry.Term)))
                .Where(pair => pair.Score > 0),
            cap);

    // Terms whose agreed rendering already stands in this text. The Editing Pass never sees the
    // Source Text, so the renderings are the only way to tell which terms it can break.
    public static IReadOnlyList<GlossaryEntry> ForTranslation(
        IEnumerable<GlossaryEntry> entries,
        string? translation,
        int cap = MaxEntriesPerRequest)
        => Cap(
            entries
                .Where(entry => entry.Approved)
                .Select(entry => (
                    entry,
                    Score: entry.Renderings.Sum(rendering => TermMatch.CountGenerous(translation, rendering))))
                .Where(pair => pair.Score > 0),
            cap);

    private static IReadOnlyList<GlossaryEntry> Cap(
        IEnumerable<(GlossaryEntry entry, int Score)> scored,
        int cap)
    {
        var ordered = scored
            .OrderByDescending(pair => pair.Score)
            .ThenByDescending(pair => pair.entry.Term.Length)
            .ToList();

        var taken = cap > 0 && ordered.Count > cap ? ordered.Take(cap) : ordered;

        return taken.Select(pair => pair.entry).ToList();
    }
}
