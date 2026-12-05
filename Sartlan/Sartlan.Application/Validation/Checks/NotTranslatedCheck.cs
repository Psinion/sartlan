namespace Sartlan.Application.Validation.Checks;

// The text came back as it went in. A model that decided to copy instead of translate produces
// exactly this, and it reads as fluent nonsense in the middle of a Chain.
public sealed class NotTranslatedCheck : ITranslationCheck
{
    public string Code => "not_translated";

    public TranslationFinding? Check(TranslationSubject subject)
    {
        var source = PlainText.Normalize(subject.SourceText);
        var translation = PlainText.Normalize(subject.Translation);

        if (source is null || translation is null || translation != source)
        {
            return null;
        }

        return new TranslationFinding(
            Code,
            "Текст вернулся без перевода — совпал с исходным.",
            TranslationCheckSeverity.Violation,
            true,
            // The whole link is the finding, so what is quoted is simply its beginning, its middle and
            // its end.
            Excerpts.Pieces(subject.Translation));
    }
}
