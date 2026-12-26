using Sartlan.Application.Glossary;

namespace Sartlan.Application.Validation;

// How much a Translation Check cares: a Violation earns the ChainLink one Repair Pass, a Warning
// only sends it to Review.
public enum TranslationCheckSeverity
{
    Warning,
    Violation
}

// One thing a check found. The Code is stable: a Project switches a check off by it and the UI
// labels it by it.
public sealed record TranslationFinding(
    string Code,
    string Message,
    TranslationCheckSeverity Severity,
    // False when asking the model again cannot help, because the answer was cut by the token ceiling.
    bool Repairable = true,
    // Where in the Translation to look: stretches quoted from it verbatim, null when the finding is
    // about the whole link or about something the Translation does not contain.
    IReadOnlyList<string>? Excerpts = null,
    // Which entries of a list-valued check fired — today only the Translationese Watchlist: the
    // codes of the Watched Constructions, kept so the Watchlist is pruned by how each one fires.
    IReadOnlyList<string>? Entries = null);

// Everything a check looks at for one ChainLink.
public sealed record TranslationSubject(
    string SourceText,
    string Translation,
    string? ContextTailTranslation,
    string? FinishReason,
    // The Project's Glossary; a link translated for a Project without one carries none.
    IReadOnlyList<GlossaryEntry>? Glossary = null,
    // The enabled entries of the Translationese Watchlist, loaded once per request; no constructions
    // means the translationese check has nothing to read against.
    IReadOnlyList<WatchedConstruction>? Constructions = null);

// A mechanical test of a Translation against its Source Text, its Context Tail and the Project's
// Glossary. It never changes anything, it only reports.
public interface ITranslationCheck
{
    string Code { get; }

    TranslationFinding? Check(TranslationSubject subject);
}

// The v1 set of Translation Checks, run in this order. A Project may switch any of them off.
public static class TranslationChecks
{
    public static IReadOnlyList<ITranslationCheck> All { get; } =
    [
        new Checks.EmptyOutputCheck(),
        new Checks.TruncatedCheck(),
        new Checks.ContextEchoCheck(),
        new Checks.NotTranslatedCheck(),
        new Checks.GlossaryCoverageCheck(),
        new Checks.RegisterJumpCheck(),
        new Checks.LengthRatioCheck(),
        new Checks.SentenceCountCheck(),
        // Style, not correctness: it never asks for a Repair Pass, it arms the Editing Pass.
        new Checks.TranslationeseCheck()
    ];

    public static TranslationVerdict Verify(TranslationSubject subject, IEnumerable<string>? switchedOff = null)
    {
        var off = switchedOff as IReadOnlyCollection<string> ?? switchedOff?.ToArray() ?? [];

        var findings = All
            .Where(check => !off.Contains(check.Code))
            .Select(check => check.Check(subject))
            .OfType<TranslationFinding>()
            .ToList();

        return new TranslationVerdict(findings);
    }
}

// Lower case, no punctuation, no line breaks: enough for comparing text that a model reworded.
internal static class PlainText
{
    public static string? Normalize(string? text) => Map(text)?.Text;

    // The normalized form plus, for every character of it, the place in the raw text it came from.
    // A check compares normalized text but has to quote raw text, and this is what lets it go back.
    public static Normalized? Map(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var builder = new System.Text.StringBuilder(text.Length);
        var origins = new List<int>(text.Length);

        for (var at = 0; at < text.Length; at++)
        {
            var symbol = text[at];

            if (char.IsLetterOrDigit(symbol))
            {
                builder.Append(char.ToLowerInvariant(symbol));
                origins.Add(at);
            }
            else if (builder.Length > 0 && builder[^1] != ' ')
            {
                // Punctuation and line breaks are separators here, never content, and a run of them
                // collapses into one space so the words keep their shape.
                builder.Append(' ');
                origins.Add(at);
            }
        }

        // The ends are trimmed the same way the text always was, and the origin map is trimmed with
        // them so position n still means the n-th character of Text.
        var from = 0;
        var to = builder.Length;

        while (to > from && builder[to - 1] == ' ')
        {
            to -= 1;
        }

        return new Normalized(builder.ToString(from, to - from), origins.ToArray());
    }

    // Normalized text that remembers where it came from.
    internal sealed record Normalized(string Text, int[] Origin)
    {
        // The raw span that produced the normalized characters [start, start + length).
        public (int Start, int Length) RawSpan(int start, int length)
            => length <= 0
                ? (0, 0)
                : (Origin[start], Origin[start + length - 1] - Origin[start] + 1);
    }
}
