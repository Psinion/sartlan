namespace Sartlan.Application.Validation.Checks;

// The link came back with nothing translatable: an empty answer, or an answer about why the model
// will not translate. Both are worth asking for again.
public sealed class EmptyOutputCheck : ITranslationCheck
{
    private static readonly string[] Refusals =
    [
        "как языковая модель", "как модель ии", "я не могу", "не могу перевести",
        "невозможно перевести", "не могу выполнить перевод",
        "as an ai", "i cannot translate", "i can t translate", "i am unable to translate",
        "unable to translate this"
    ];

    public string Code => "empty_output";

    public TranslationFinding? Check(TranslationSubject subject)
    {
        var text = PlainText.Normalize(subject.Translation);

        if (text is null)
        {
            return new TranslationFinding(
                Code, "Модель не вернула перевода.", TranslationCheckSeverity.Violation);
        }

        if (Refusals.Any(refusal => text.Contains(refusal)))
        {
            return new TranslationFinding(
                Code, "Ответ похож на отказ переводить, а не на перевод.", TranslationCheckSeverity.Violation);
        }

        return null;
    }
}
