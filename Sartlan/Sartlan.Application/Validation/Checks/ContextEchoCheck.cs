namespace Sartlan.Application.Validation.Checks;

// The Context Tail is the most tempting thing for a model to copy: it is the text right before the
// one being translated, and the model was told to read it. A whole sentence of it showing up again
// in the Translation means the model answered the wrong question.
public sealed class ContextEchoCheck : ITranslationCheck
{
    // Only sentences of the tail are looked at, and only long enough ones: a short phrase repeats
    // legitimately across a refrain, a term or a name.
    private const int ShortestProbeChars = 25;

    private static readonly char[] SentenceEnds = ['.', '!', '?', '…', '\n'];

    public string Code => "context_echo";

    public TranslationFinding? Check(TranslationSubject subject)
    {
        if (subject.Translation.Contains("<context_previous>", StringComparison.Ordinal)
            || subject.Translation.Contains("<previous_translation>", StringComparison.Ordinal))
        {
            return new TranslationFinding(
                Code, "В переводе оказались служебные теги контекста.", TranslationCheckSeverity.Violation);
        }

        var translation = PlainText.Normalize(subject.Translation);

        if (translation is null || string.IsNullOrWhiteSpace(subject.ContextTailTranslation))
        {
            return null;
        }

        // Sentences are cut in the raw tail and compared after normalizing, so wording differences in
        // punctuation cannot hide an echo.
        foreach (var sentence in subject.ContextTailTranslation.Split(SentenceEnds, StringSplitOptions.RemoveEmptyEntries))
        {
            var probe = PlainText.Normalize(sentence);

            if (probe is not null && probe.Length >= ShortestProbeChars
                && translation.Contains(probe, StringComparison.Ordinal))
            {
                return new TranslationFinding(
                    Code,
                    "Перевод повторяет фразу из контекста предыдущего звена.",
                    TranslationCheckSeverity.Violation);
            }
        }

        return null;
    }
}
