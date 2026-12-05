namespace Sartlan.Application.Validation;

// The stretches of Translation a finding points at, quoted verbatim so a reader can find them again
// and the Repair Pass can be shown which of its own sentences to fix.
//
// They are quotes, not locations: an offset would be exact and would break the first time the text is
// edited, and a Verdict never outlives the Translation it was written over.
public static class Excerpts
{
    public const int MaxCount = 3;
    public const int MaxChars = 120;

    // How far a finding reaches around what it matched, before the whole words are cut back.
    private const int SurroundingChars = 40;

    // Centers around the places a check matched, in raw coordinates.
    public static IReadOnlyList<string> Around(string? text, params (int Start, int Length)[] matches)
        => Of(text, matches.Select(match => (
            Start: match.Start - SurroundingChars,
            Length: match.Length + SurroundingChars * 2)));

    // Spans of raw text, widened to whole words, shortened to MaxChars, and dropped when they repeat
    // or overlap something already quoted.
    public static IReadOnlyList<string> Of(string? text, IEnumerable<(int Start, int Length)> spans)
    {
        if (string.IsNullOrEmpty(text))
        {
            return [];
        }

        var taken = new List<(int Start, int Length, string Text)>();

        foreach (var span in spans)
        {
            var window = Window(text, span.Start, span.Length);

            if (window is null || taken.Exists(taken2 => Overlaps(taken2, window.Value)))
            {
                continue;
            }

            taken.Add((window.Value.Start, window.Value.Length, text.Substring(window.Value.Start, window.Value.Length)));

            if (taken.Count == MaxCount)
            {
                break;
            }
        }

        return taken.Select(entry => entry.Text.Trim()).ToList();
    }

    // The text itself, in pieces — for a finding about the whole Translation, where the reader still
    // needs somewhere to look.
    public static IReadOnlyList<string> Pieces(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        var trimmed = text.Trim();
        var step = Math.Max(MaxChars, trimmed.Length / MaxCount);

        return Of(
            trimmed,
            Enumerable.Range(0, MaxCount).Select(index => (Start: index * step, Length: MaxChars)));
    }

    // The window a span is shown as: whole words, never more than MaxChars.
    private static (int Start, int Length)? Window(string text, int start, int length)
    {
        var from = Math.Clamp(start, 0, text.Length - 1);
        var to = Math.Clamp(start + Math.Max(1, length), from + 1, text.Length);

        // Neither end may fall inside a word: a quote that starts mid-word cannot be found again.
        while (from > 0 && !char.IsWhiteSpace(text[from - 1]))
        {
            from -= 1;
        }

        while (to < text.Length && !char.IsWhiteSpace(text[to]))
        {
            to += 1;
        }

        if (to - from > MaxChars)
        {
            var cut = text.LastIndexOf(' ', Math.Min(to - 1, from + MaxChars));

            to = cut > from + MaxChars / 2 ? cut : from + MaxChars;
        }

        return to - from < 1 || text.Substring(from, to - from).Trim().Length == 0
            ? null
            : (from, to - from);
    }

    private static bool Overlaps(
        (int Start, int Length, string Text) taken,
        (int Start, int Length) window)
        => window.Start < taken.Start + taken.Length && taken.Start < window.Start + window.Length;
}
