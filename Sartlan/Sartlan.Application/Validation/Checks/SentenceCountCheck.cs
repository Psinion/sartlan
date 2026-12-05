using System.Text.RegularExpressions;

namespace Sartlan.Application.Validation.Checks;

// A missing sentence is the mistake a reader notices last and forgives least. Counting sentence
// endings on both sides catches it cheaply, so the count is allowed to drift only a little —
// abbreviations and direct speech reshuffle endings on their own.
public sealed partial class SentenceCountCheck : ITranslationCheck
{
    private const int AllowedDifference = 2;

    public string Code => "sentence_count";

    public TranslationFinding? Check(TranslationSubject subject)
    {
        var source = Endings().Matches(subject.SourceText ?? string.Empty).Count;
        var translation = Endings().Matches(subject.Translation ?? string.Empty).Count;

        if (Math.Abs(source - translation) <= AllowedDifference)
        {
            return null;
        }

        return new TranslationFinding(
            Code,
            $"В переводе {translation} окончаний предложений против {source} в исходнике.",
            TranslationCheckSeverity.Warning);
    }

    [GeneratedRegex(@"[.!?…]+")]
    private static partial Regex Endings();
}
