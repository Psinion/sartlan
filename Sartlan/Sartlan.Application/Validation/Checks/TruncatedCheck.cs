namespace Sartlan.Application.Validation.Checks;

// The server stopped the answer at its token ceiling, so the Translation is half a sentence. Asking
// again changes nothing — the ceiling is the same — so this one goes to Review with the reason.
public sealed class TruncatedCheck : ITranslationCheck
{
    public string Code => "truncated";

    public TranslationFinding? Check(TranslationSubject subject)
    {
        if (!string.Equals(subject.FinishReason, "length", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return new TranslationFinding(
            Code,
            "Ответ обрезался на лимите токенов: подними лимит на сервере или выключи размышление.",
            TranslationCheckSeverity.Violation,
            Repairable: false);
    }
}
