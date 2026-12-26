namespace Sartlan.Application.Validation;

// One hand-finished pair of a ChainLink: what the Model wrote and what the person left. The only
// raw material from which recurring constructions can be mined.
public sealed record TranslationEdit(long ProjectId, string Draft, string Edited);

// One phrase the person keeps deleting from the Model's drafts, counted across the whole corpus.
public sealed record TranslationeseCandidate(string Phrase, int Occurrences, int Projects);

// Mines candidate Watchlist entries out of real hand edits, the way translationese lists are built
// in research: from machine drafts, not from imagination.
//
// The method is deterministic: every word run that the person removed from the draft and did not
// put back becomes a candidate of MinWords..MaxWords words; identical phrases accumulate across
// every Project. Nothing here decides what deserves the Watchlist — it only counts, and the page
// turns a count into an entry by a person's press.
public static class TranslationeseCandidates
{
    // A single deleted word is usually rewording, not a construction; a run of sentences is not a
    // phrase. The Watchlist speaks in short turns.
    public const int MinWords = 2;
    public const int MaxWords = 6;

    public static IReadOnlyList<TranslationeseCandidate> Mine(IEnumerable<TranslationEdit> edits)
    {
        var found = new Dictionary<string, (int Occurrences, HashSet<long> Projects)>();

        foreach (var edit in edits)
        {
            var draft = PlainText.Map(edit.Draft);
            var edited = PlainText.Map(edit.Edited);

            if (draft is null || edited is null)
            {
                continue;
            }

            var draftWords = Words(draft.Text);
            var editedWords = Words(edited.Text);

            foreach (var (start, length) in DeletedRuns(draftWords, editedWords))
            {
                if (length < MinWords || length > MaxWords)
                {
                    continue;
                }

                var phrase = RawPhrase(edit.Draft, draft, draftWords, start, length);

                if (string.IsNullOrWhiteSpace(phrase))
                {
                    continue;
                }

                found.TryGetValue(phrase, out var seen);

                var projects = seen.Projects ?? [];
                projects.Add(edit.ProjectId);
                found[phrase] = (seen.Occurrences + 1, projects);
            }
        }

        return found
            .Select(pair => new TranslationeseCandidate(pair.Key, pair.Value.Occurrences, pair.Value.Projects.Count))
            .OrderByDescending(candidate => candidate.Occurrences)
            .ThenBy(candidate => candidate.Phrase)
            .ToList();
    }

    // A word of normalized text: its text plus its place, so the candidate can be quoted from the
    // raw draft the way the person will want to read it.
    private sealed record Word(string Text, int Start, int Length);

    private static List<Word> Words(string normalized)
    {
        var words = new List<Word>();
        var at = 0;

        while (at < normalized.Length)
        {
            if (normalized[at] == ' ')
            {
                at += 1;
                continue;
            }

            var start = at;

            while (at < normalized.Length && normalized[at] != ' ')
            {
                at += 1;
            }

            words.Add(new Word(normalized[start..(start + (at - start))], start, at - start));
        }

        return words;
    }

    // The word runs the edited text does not contain: the classic LCS table of the two word lists,
    // traced through the table, keeping maximal runs of Draft words the alignment drops.
    private static IEnumerable<(int Start, int Length)> DeletedRuns(List<Word> draft, List<Word> edited)
    {
        var common = new int[draft.Count + 1, edited.Count + 1];

        for (var d = draft.Count - 1; d >= 0; d -= 1)
        {
            for (var e = edited.Count - 1; e >= 0; e -= 1)
            {
                common[d, e] = draft[d].Text == edited[e].Text
                    ? common[d + 1, e + 1] + 1
                    : Math.Max(common[d + 1, e], common[d, e + 1]);
            }
        }

        var runs = new List<(int Start, int Length)>();
        var (di, ei) = (0, 0);
        var runStart = -1;

        while (di < draft.Count || ei < edited.Count)
        {
            if (di < draft.Count && ei < edited.Count && draft[di].Text == edited[ei].Text)
            {
                if (runStart >= 0)
                {
                    runs.Add((runStart, di - runStart));
                    runStart = -1;
                }

                di += 1;
                ei += 1;

                continue;
            }

            // Follow the alignment instead of guessing: drop a Draft word only when the rest of the
            // Draft still shares at least as much with the rest of the Edited text. A greedy walk
            // without the table would call a merely moved phrase a deletion.
            var dropsDraftWord = di < draft.Count
                                 && (ei >= edited.Count || common[di + 1, ei] >= common[di, ei + 1]);

            if (dropsDraftWord)
            {
                runStart = runStart < 0 ? di : runStart;
                di += 1;

                continue;
            }

            ei += 1;
        }

        if (runStart >= 0)
        {
            runs.Add((runStart, draft.Count - runStart));
        }

        return runs;
    }

    private static string? RawPhrase(string draftText, PlainText.Normalized draft, List<Word> words, int start, int length)
    {
        var from = words[start].Start;
        var to = words[start + length - 1].Start + words[start + length - 1].Length;

        var (rawStart, rawLength) = draft.RawSpan(from, to - from);

        return rawLength <= 0
            ? null
            : draftText.Substring(rawStart, rawLength).Trim().ToLowerInvariant();
    }
}
