using Sartlan.Application.Glossary;

namespace Sartlan.Application.Validation.Checks;

// A term the Glossary pins down has to come back as one of its renderings. This is the one check that
// can call a Translation wrong rather than merely odd, and it is the reason the Glossary is stored as
// entries instead of a paragraph of advice.
//
// Matching is strict whole-word (TermMatch), ignoring case: an inflected or reworded term is not
// seen, so the check says nothing about it. A missing term is reported, an unseen one never is.
public sealed class GlossaryCoverageCheck : ITranslationCheck
{
    public string Code => "glossary_coverage";

    public TranslationFinding? Check(TranslationSubject subject)
    {
        if (subject.Glossary is null)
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

            // Nothing to enforce when this link does not mention the term at all.
            if (TermMatch.CountStrict(subject.SourceText, entry.Term) == 0)
            {
                continue;
            }

            var kept = entry.Renderings.Any(rendering =>
                TermMatch.CountStrict(subject.Translation, rendering) > 0);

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
}
