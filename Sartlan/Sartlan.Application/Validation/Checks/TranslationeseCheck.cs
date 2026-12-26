using System.Text.RegularExpressions;

namespace Sartlan.Application.Validation.Checks;

// Канцелярит and calques: the set turn a model writes when it translates instead of writing Russian.
// The Translation is read against the enabled Watched Constructions of the Translationese Watchlist;
// every matched construction is named with its Note, so the Editing Pass this finding triggers is
// told which turn and which fix, not just that something smells of a form.
//
// A Warning, never a Violation: the translator model that produced the turn cannot be argued out of
// it by answering the same request again — an editor that sees only the Russian can. The finding
// names the matched constructions by their row ids so the Watchlist can be pruned by their
// statistics.
public sealed class TranslationeseCheck : ITranslationCheck
{
    public const string FindingCode = "translationese";

    public string Code => FindingCode;

    public TranslationFinding? Check(TranslationSubject subject)
    {
        if (subject.Constructions is not { Count: > 0 })
        {
            return null;
        }

        var normalized = PlainText.Map(subject.Translation);

        if (normalized is null)
        {
            return null;
        }

        // The Watchlist is read without ё, so the text is read without it too; this cannot move a
        // character, and the origin map still points at the raw Translation.
        var text = normalized.Text.Replace('ё', 'е');

        var matched = new List<WatchedConstruction>();
        var spans = new List<(int Start, int Length)>();

        foreach (var construction in subject.Constructions)
        {
            if (construction.Regex is null)
            {
                continue;
            }

            var match = Match(construction, text);

            if (match is null)
            {
                continue;
            }

            matched.Add(construction);
            spans.Add(normalized.RawSpan(match.Index, match.Length));
        }

        if (matched.Count == 0)
        {
            return null;
        }

        var quoted = Excerpts.Around(subject.Translation, [.. spans]);

        // The complaint names the first few constructions by their fix; the reader with the link in
        // front of them finds the rest between the quotes.
        var named = matched
            .Take(Excerpts.MaxCount)
            .Select(construction => construction.Note);

        var message = "Канцелярит или калька: " + string.Join("; ", named);

        if (matched.Count > Excerpts.MaxCount)
        {
            message += " и ещё " + (matched.Count - Excerpts.MaxCount);
        }

        message += ".";

        return new TranslationFinding(
            Code,
            message,
            TranslationCheckSeverity.Warning,
            true,
            quoted.Count > 0 ? quoted : null,
            // Every construction that fired, by its row id, so the Watchlist is judged by how often
            // each one fires.
            [.. matched.Select(construction => construction.Id.ToString())]);
    }

    // A matcher that runs past its timeout is a broken pattern, not a broken link: it is skipped.
    private static Match? Match(WatchedConstruction construction, string text)
    {
        try
        {
            var match = construction.Regex!.Match(text);

            return match.Success ? match : null;
        }
        catch (RegexMatchTimeoutException)
        {
            return null;
        }
    }
}
