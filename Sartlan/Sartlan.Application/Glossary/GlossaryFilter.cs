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

    // Terms of this ChainLink's Source Text, most mentioned first; ties go to the term the whole Chain
    // leans on hardest, so a core name is not evicted by one-off slang once the list is full, and only
    // then to the longer term. The presence gate (Score > 0) runs before the cap, so a term this chunk
    // never names is never carried in no matter how global its count is.
    public static IReadOnlyList<GlossaryEntry> ForSource(
        IEnumerable<GlossaryEntry> entries,
        string? sourceText,
        IReadOnlyDictionary<string, int>? globalCounts = null,
        int cap = MaxEntriesPerRequest)
        => Cap(
            entries
                .Where(entry => entry.Approved)
                .Select(entry => (entry, Score: TermMatch.CountGenerous(sourceText, entry.Term)))
                .Where(pair => pair.Score > 0),
            cap,
            pair => globalCounts is not null && TermMatch.Normalize(pair.entry.Term) is { } key
                ? globalCounts.GetValueOrDefault(key, 0)
                : 0);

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
            cap,
            _ => 0);

    private static IReadOnlyList<GlossaryEntry> Cap(
        IEnumerable<(GlossaryEntry entry, int Score)> scored,
        int cap,
        Func<(GlossaryEntry entry, int Score), int>? global = null)
    {
        var ordered = scored
            .OrderByDescending(pair => pair.Score)
            .ThenByDescending(pair => global is null ? 0 : global(pair))
            .ThenByDescending(pair => pair.entry.Term.Length)
            .ToList();

        var taken = cap > 0 && ordered.Count > cap ? ordered.Take(cap) : ordered;

        return taken.Select(pair => pair.entry).ToList();
    }
}
