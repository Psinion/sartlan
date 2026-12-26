using System.Text.RegularExpressions;
using Sartlan.Application.Validation;

namespace Sartlan.Application.Glossary;

// A term worth asking a person about: it repeats in this text, code found it, nobody has agreed to a
// rendering for it yet.
// Note is what the Map half of the Extraction Pass learned about the term (ADR 0014): gender,
// declension, voice, register — advice the renderings cannot carry. Code-found candidates leave it
// empty; a scanned one may fill it, and Merge keeps the first note a term earns.
public sealed record GlossaryCandidate(
    string Term,
    int Occurrences,
    IReadOnlyList<string> Snippets,
    string? Note = null);

// Which words of a text look like terms, found without a model.
//
// A Glossary only pays for itself when its terms are rare or misleading, and those are exactly the
// words nobody thinks to write down. So code looks for them instead: a name that keeps coming back
// and a phrase the author put in quotes are the two shapes a term reliably takes in prose. What the
// model is asked for afterwards is only the rendering — never which terms exist, because a model
// invents plausible ones the moment it is asked to look.
public static class GlossaryCandidates
{
    // A term of more words than this is a sentence, and a sentence in a Glossary is a style note.
    public const int MaxWords = 4;

    // Once is a coincidence; the second time is a term the author keeps using.
    public const int MinOccurrences = 2;

    // Past this the list stops being readable by a person, which is the only thing it is for.
    public const int MaxCandidates = 120;

    public const int SnippetsPerCandidate = 2;
    private const int SnippetChars = 60;

    private static readonly char[] WordSeparators = [' '];

    // A capital letter is a name signal only in the middle of a sentence. These start one, so the
    // word after them is capitalized for grammar and says nothing about being a name.
    private static readonly char[] SentenceStarters =
        ['.', '!', '?', '…', '\n', '\r', '«', '»', '"', '“', '”', '—', '–', '(', ')'];

    // Possessives are attached in some source languages and would otherwise split a name.
    private static readonly Regex Possessive = new(@"['’]s(?!\p{L})", RegexOptions.Compiled);

    private static readonly Regex[] QuotedPhrases =
    [
        new Regex("«([^«»\\n]{2,120})»", RegexOptions.Compiled),
        new Regex("[“]([^“”\\n]{2,120})[”]", RegexOptions.Compiled),
        new Regex("\"([^\"\\n.!?…]{2,120})\"", RegexOptions.Compiled)
    ];

    public static IReadOnlyList<GlossaryCandidate> Find(
        IEnumerable<string?> sourceTexts,
        IEnumerable<GlossaryEntry>? known = null)
    {
        var texts = sourceTexts
            .Where(text => !string.IsNullOrWhiteSpace(text))
            .Select(StripPossessives)
            .ToList();

        if (texts.Count == 0)
        {
            return [];
        }

        var alreadyKnown = KnownTerms(known);
        var knownRuns = alreadyKnown.Select(key => key.Split(WordSeparators)).ToList();

        var occurrences = new Dictionary<string, int>(StringComparer.Ordinal);
        var display = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var text in texts)
        {
            foreach (var candidate in CandidatesIn(text))
            {
                var key = PlainText.Normalize(candidate)!;
                var words = key.Split(WordSeparators);

                // A term inside a term the Glossary already pins down is the same term written twice.
                if (!IsTermLike(key)
                    || alreadyKnown.Contains(key)
                    || knownRuns.Any(knownRun => IsSubRun(words, knownRun)))
                {
                    continue;
                }

                occurrences[key] = occurrences.GetValueOrDefault(key) + 1;
                display.TryAdd(key, candidate.Trim());
            }
        }

        var ranked = occurrences
            .Where(pair => pair.Value >= MinOccurrences)
            .OrderByDescending(pair => pair.Value)
            .ThenByDescending(pair => pair.Key.Length)
            .ToList();

        var kept = new List<(string Key, int Count)>();
        var keptWords = new List<string[]>();

        foreach (var (key, count) in ranked)
        {
            // A shorter run that the longer one already explains adds nothing but another row.
            var explained = false;

            for (var position = 0; position < kept.Count; position++)
            {
                if (kept[position].Count >= count && IsSubRun(key.Split(WordSeparators), keptWords[position]))
                {
                    explained = true;
                    break;
                }
            }

            if (explained)
            {
                continue;
            }

            kept.Add((key, count));
            keptWords.Add(key.Split(WordSeparators));

            if (kept.Count >= MaxCandidates)
            {
                break;
            }
        }

        return kept
            .Select(pair => new GlossaryCandidate(
                display[pair.Key],
                pair.Count,
                SnippetsFor(texts, display[pair.Key])))
            .ToList();
    }

    // Names and quoted phrases: the two shapes worth looking for. Anything else that repeats in prose
    // is a conjunction.
    private static IEnumerable<string> CandidatesIn(string text)
    {
        foreach (var name in Names(text))
        {
            yield return name;
        }

        foreach (var quote in Quoted(text))
        {
            yield return quote;
        }
    }

    private readonly record struct Token(string Text, bool AfterSentenceStart)
    {
        public bool StartsName => char.IsUpper(Text[0]);
    }

    // A name is a run of capitalized words that does not begin a sentence; every sub-run of it is a
    // candidate, because «Иван Петрович» and «Петрович» may both be used on their own.
    private static IEnumerable<string> Names(string text)
    {
        var words = Words(text);

        for (var start = 0; start < words.Count; start++)
        {
            if (words[start].AfterSentenceStart || !words[start].StartsName || words[start].Text.Length < 2)
            {
                continue;
            }

            var end = start;

            while (end + 1 < words.Count
                   && !words[end + 1].AfterSentenceStart
                   && words[end + 1].StartsName
                   && words[end + 1].Text.Length >= 2)
            {
                end += 1;
            }

            for (var length = 1; length <= MaxWords && start + length <= end + 1; length++)
            {
                yield return string.Join(" ", words.Skip(start).Take(length).Select(word => word.Text));
            }
        }
    }

    private static List<Token> Words(string text)
    {
        var tokens = new List<Token>();
        var index = 0;

        // The beginning of a text behaves like the beginning of a sentence.
        var afterSentenceStart = true;

        while (index < text.Length)
        {
            if (!char.IsLetter(text[index]))
            {
                index += 1;
                continue;
            }

            var start = index;

            while (index < text.Length && char.IsLetter(text[index]))
            {
                index += 1;
            }

            tokens.Add(new Token(text[start..index], afterSentenceStart));

            afterSentenceStart = false;

            // What stands between two words decides whether the next one starts a sentence: a stop of
            // any kind, or a number, which no name runs through.
            while (index < text.Length && !char.IsLetter(text[index]))
            {
                if (char.IsDigit(text[index]) || Array.IndexOf(SentenceStarters, text[index]) >= 0)
                {
                    afterSentenceStart = true;
                    break;
                }

                index += 1;
            }
        }

        return tokens;
    }

    // A phrase the author marked off is being used as a name of something: an in-world term, a quote
    // someone repeats, a phrase they are ironic about.
    private static IEnumerable<string> Quoted(string text)
    {
        foreach (var pattern in QuotedPhrases)
        {
            foreach (Match match in pattern.Matches(text))
            {
                yield return match.Groups[1].Value;
            }
        }
    }

    private static HashSet<string> KnownTerms(IEnumerable<GlossaryEntry>? entries)
    {
        var known = new HashSet<string>(StringComparer.Ordinal);

        foreach (var entry in entries ?? [])
        {
            var term = PlainText.Normalize(entry.Term);

            if (term is not null)
            {
                known.Add(term);
            }
        }

        return known;
    }

    // Letters only, no bare numbers and no single letters: dates, figures and initials make the list
    // longer without making it worth reading.
    private static bool IsTermLike(string normalizedKey)
    {
        var words = normalizedKey.Split(WordSeparators);

        if (words.Length is 0 or > MaxWords)
        {
            return false;
        }

        return words.All(word => word.Length >= 2 && word.All(char.IsLetter));
    }

    private static bool IsSubRun(string[] shorter, string[] longer)
    {
        if (shorter.Length >= longer.Length)
        {
            return false;
        }

        for (var offset = 0; offset + shorter.Length <= longer.Length; offset++)
        {
            var matches = true;

            for (var position = 0; position < shorter.Length; position++)
            {
                if (shorter[position] != longer[offset + position])
                {
                    matches = false;
                    break;
                }
            }

            if (matches)
            {
                return true;
            }
        }

        return false;
    }

    private static string StripPossessives(string? text) => Possessive.Replace(text ?? string.Empty, string.Empty);

    // A short window around a term for the model to judge it by, taken from the same stripped text the
    // scan is asked about. The Extraction Pass uses this for the terms a scan named that code missed.
    public static IReadOnlyList<string> Snippets(IEnumerable<string?> sourceTexts, string term)
    {
        var texts = sourceTexts
            .Where(text => !string.IsNullOrWhiteSpace(text))
            .Select(StripPossessives)
            .ToList();

        return SnippetsFor(texts, term);
    }

    // A couple of short windows around the term, so a person can see what it refers to without
    // hunting for it in the text.
    private static IReadOnlyList<string> SnippetsFor(IEnumerable<string> texts, string term)
    {
        var snippets = new List<string>();

        foreach (var text in texts)
        {
            if (snippets.Count >= SnippetsPerCandidate)
            {
                break;
            }

            var at = 0;

            while (snippets.Count < SnippetsPerCandidate
                   && (at = text.IndexOf(term, at, StringComparison.OrdinalIgnoreCase)) >= 0)
            {
                if (IsWholeWord(text, at, term.Length))
                {
                    snippets.Add(Window(text, at, at + term.Length));
                }

                at += term.Length;
            }
        }

        return snippets;
    }

    private static bool IsWholeWord(string text, int start, int length)
    {
        var beforeFree = start == 0 || !char.IsLetter(text[start - 1]);
        var after = start + length;

        return beforeFree && (after == text.Length || !char.IsLetter(text[after]));
    }

    private static string Window(string text, int start, int end)
    {
        var from = Math.Max(0, start - SnippetChars);
        var to = Math.Min(text.Length, end + SnippetChars);

        // Cut at words, never through them.
        while (from > 0 && from < text.Length && char.IsLetter(text[from]))
        {
            from += 1;
        }

        while (to > from && to < text.Length && char.IsLetter(text[to - 1]) && char.IsLetter(text[to]))
        {
            to += 1;
        }

        var window = text[from..to].Replace('\n', ' ').Replace('\r', ' ').Trim();

        return (from > 0 ? "…" : string.Empty) + window + (to < text.Length ? "…" : string.Empty);
    }
}
