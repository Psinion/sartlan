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
        var tag = CarriedTag(subject.Translation);

        if (tag is not null)
        {
            return new TranslationFinding(
                Code,
                "В переводе оказались служебные теги контекста.",
                TranslationCheckSeverity.Violation,
                true,
                Excerpts.Around(subject.Translation, tag.Value));
        }

        var translation = PlainText.Map(subject.Translation);

        if (translation is null || string.IsNullOrWhiteSpace(subject.ContextTailTranslation))
        {
            return null;
        }

        // Sentences are cut in the raw tail and compared after normalizing, so wording differences in
        // punctuation cannot hide an echo.
        foreach (var sentence in subject.ContextTailTranslation.Split(SentenceEnds, StringSplitOptions.RemoveEmptyEntries))
        {
            var probe = PlainText.Normalize(sentence);

            if (probe is not null && probe.Length >= ShortestProbeChars)
            {
                var at = translation.Text.IndexOf(probe, StringComparison.Ordinal);

                if (at >= 0)
                {
                    // The match was found in normalized text, and it is quoted from the raw one.
                    return new TranslationFinding(
                        Code,
                        "Перевод повторяет фразу из контекста предыдущего звена.",
                        TranslationCheckSeverity.Violation,
                        true,
                        Excerpts.Around(subject.Translation, translation.RawSpan(at, probe.Length)));
                }
            }
        }

        return null;
    }

    // A tag the model was told to read came back in its answer.
    private static (int Start, int Length)? CarriedTag(string translation)
    {
        foreach (var tag in new[] { "<context_previous>", "<previous_translation>" })
        {
            var at = translation.IndexOf(tag, StringComparison.Ordinal);

            if (at >= 0)
            {
                return (at, tag.Length);
            }
        }

        return null;
    }
}
