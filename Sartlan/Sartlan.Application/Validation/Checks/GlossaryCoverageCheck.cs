namespace Sartlan.Application.Validation.Checks;

// A term the Glossary pins down has to come back as one of its renderings. This is the one check that
// can call a Translation wrong rather than merely odd, and it is the reason the Glossary is stored as
// entries instead of a paragraph of advice.
//
// Matching is by exact term, whole word, ignoring case: an inflected or reworded term is not seen, so
// the check says nothing about it. A missing term is reported, an unseen one never is.
public sealed class GlossaryCoverageCheck : ITranslationCheck
{
    public string Code => "glossary_coverage";

    public TranslationFinding? Check(TranslationSubject subject)
    {
        var source = PlainText.Normalize(subject.SourceText);
        var translation = PlainText.Normalize(subject.Translation);

        if (source is null || translation is null || subject.Glossary is null)
        {
            return null;
        }

        var missed = new List<string>();

        foreach (var entry in subject.Glossary)
        {
            if (!entry.Approved)
            {
                continue;
            }

            var term = PlainText.Normalize(entry.Term);

            // Nothing to enforce when this link does not mention the term at all.
            if (term is null || !ContainsTerm(source, term))
            {
                continue;
            }

            var kept = entry.Renderings.Any(rendering =>
            {
                var allowed = PlainText.Normalize(rendering);

                return allowed is not null && ContainsTerm(translation, allowed);
            });

            if (!kept)
            {
                missed.Add(entry.Term);
            }
        }

        if (missed.Count == 0)
        {
            return null;
        }

        var terms = string.Join(", ", missed.Select(term => "«" + term + "»"));

        return new TranslationFinding(
            Code,
            $"Термин не переведён так, как задано в глоссарии: {terms}.",
            TranslationCheckSeverity.Violation);
    }

    // Both sides are normalized text — letters, digits and single spaces — so a term only counts when
    // it stands as its own run of words: «сигма» in «сигма волна» is the term, in «сигмаволна» it is not.
    private static bool ContainsTerm(string text, string term)
    {
        var at = 0;

        while ((at = text.IndexOf(term, at, StringComparison.Ordinal)) >= 0)
        {
            var endsBefore = at == 0 || text[at - 1] == ' ';
            var endsAfter = at + term.Length == text.Length || text[at + term.Length] == ' ';

            if (endsBefore && endsAfter)
            {
                return true;
            }

            at += 1;
        }

        return false;
    }
}
