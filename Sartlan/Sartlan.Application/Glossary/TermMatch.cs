using Sartlan.Application.Validation;

namespace Sartlan.Application.Glossary;

// Whether, and how often, a term stands in a text. Both sides are compared as normalized text —
// lower case, letters, digits and single spaces — so case and punctuation never hide a term.
//
// The strict rule is whole-word and is what the Translation Checks enforce: «сигма» in «сигмаволна»
// is not the term, so the checks never report a term the text merely resembles.
//
// The generous rule additionally lets a term begin a longer word. It exists for picking which terms
// a request carries: an inflected language has half a dozen shapes of one term, and a request that
// only ever saw the exact one would carry an empty Glossary. It applies from PrefixMinLength on, so
// a two-letter term cannot drag in unrelated words.
public static class TermMatch
{
    public const int PrefixMinLength = 4;

    public static int CountGenerous(string? text, string? term) => Count(text, term, allowPrefix: true);

    public static int CountStrict(string? text, string? term) => Count(text, term, allowPrefix: false);

    // The form a term is compared in. Two spellings of one term are one term only after this, which
    // is what lets a proposal be recognized as an entry the Glossary already has.
    public static string? Normalize(string? term) => PlainText.Normalize(term);

    private static int Count(string? text, string? term, bool allowPrefix)
    {
        var haystack = PlainText.Normalize(text);
        var needle = PlainText.Normalize(term);

        if (haystack is null || needle is null)
        {
            return 0;
        }

        var occurrences = 0;
        var at = 0;

        while ((at = haystack.IndexOf(needle, at, StringComparison.Ordinal)) >= 0)
        {
            var startsWord = at == 0 || haystack[at - 1] == ' ';
            var after = at + needle.Length;
            var endsWord = after == haystack.Length || haystack[after] == ' ';

            var beginsLongerWord = allowPrefix
                                   && needle.Length >= PrefixMinLength
                                   && after < haystack.Length;

            if (startsWord && (endsWord || beginsLongerWord))
            {
                occurrences += 1;
            }

            at += 1;
        }

        return occurrences;
    }
}
