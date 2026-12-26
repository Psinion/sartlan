using System.Text.RegularExpressions;
using Sartlan.Domain.Enums;

namespace Sartlan.Application.Validation;

// One entry of the Translationese Watchlist as a check reads it: the compiled matcher plus the Note
// the Editing Pass is told. The entries themselves live in the database, global to all Projects;
// this is what they are compiled into once per request, so a broken pattern can never be read in.
//
// Phrases and regexes are matched against normalized text: lower case, words separated by single
// spaces, ё read as е. That is why a Phrase is safe to type in a form and a Regex has to be tried
// before it is saved.
public sealed record WatchedConstruction(long Id, TranslationeseMatchKind Kind, string Pattern, string Note)
{
    // A construction runs on the hot path of every link; one that hangs is skipped, not fatal.
    private static readonly TimeSpan MatchTimeout = TimeSpan.FromMilliseconds(2000);

    public Regex? Regex { get; } = TryCompile(Kind, Pattern);

    // A Phrase is words separated by spaces; a word may end in `*` to stand for a stem, so
    // «представля* собой» also catches «представляла собой». Everything else is literal.
    public static Regex? TryCompile(TranslationeseMatchKind kind, string? pattern)
    {
        var text = pattern?.Trim();

        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        try
        {
            return kind == TranslationeseMatchKind.Phrase
                ? new Regex(PhrasePattern(text), RegexOptions.Compiled | RegexOptions.CultureInvariant, MatchTimeout)
                : new Regex(text, RegexOptions.Compiled | RegexOptions.CultureInvariant, MatchTimeout);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static string PhrasePattern(string phrase)
    {
        // Every word of the phrase is matched whole against the normalized text; `*` inside a word
        // is the only wildcard and can never cross a word boundary.
        var words = phrase.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        var body = string.Join(
            @" ",
            words.Select(word => string.Concat(word.Split('*').Select((part, index) =>
                (index > 0 ? @"[^ ]*" : string.Empty) + Regex.Escape(part)))));

        return @"(?<=^|\s)(?:" + body + @")(?=\s|$)";
    }
}
