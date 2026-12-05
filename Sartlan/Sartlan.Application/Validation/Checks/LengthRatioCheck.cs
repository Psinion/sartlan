namespace Sartlan.Application.Validation.Checks;

// A Translation much shorter than its Source Text lost sentences, and one much longer started
// explaining rather than translating. The bounds are loose on purpose: prose legitimately grows or
// shrinks by half between languages.
public sealed class LengthRatioCheck : ITranslationCheck
{
    private const double ShortestRatio = 0.4;

    private const double LongestRatio = 2.2;

    public string Code => "length_ratio";

    public TranslationFinding? Check(TranslationSubject subject)
    {
        if (string.IsNullOrWhiteSpace(subject.SourceText) || string.IsNullOrWhiteSpace(subject.Translation))
        {
            return null;
        }

        var ratio = (double)subject.Translation.Trim().Length / subject.SourceText.Trim().Length;

        if (ratio is >= ShortestRatio and <= LongestRatio)
        {
            return null;
        }

        return new TranslationFinding(
            Code,
            $"Перевод непропорционален исходнику ({ratio:0.##} длины). Возможна пропущенная или лишняя часть.",
            TranslationCheckSeverity.Warning);
    }
}
