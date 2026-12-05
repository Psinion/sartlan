using System.Text.RegularExpressions;

namespace Sartlan.Application.Validation.Checks;

// The ты/вы a Chain is written in is decided by its first links, and a model that has not seen them
// switches address mid-chapter. Both the jump inside one link and the jump from the link before it
// are reported, because neither is visible from the link alone.
public sealed partial class RegisterJumpCheck : ITranslationCheck
{
    private static readonly Regex Informal = MyRegexInformal();

    private static readonly Regex Formal = MyRegexFormal();

    public string Code => "register_jump";

    public TranslationFinding? Check(TranslationSubject subject)
    {
        var informal = Informal.Matches(subject.Translation).Count;
        var formal = Formal.Matches(subject.Translation).Count;

        if (informal > 0 && formal > 0)
        {
            return new TranslationFinding(
                Code, "Внутри звена перевод переходит с «ты» на «вы».", TranslationCheckSeverity.Warning);
        }

        var tail = subject.ContextTailTranslation;

        if (string.IsNullOrWhiteSpace(tail) || informal == 0 && formal == 0)
        {
            return null;
        }

        var tailInformal = Informal.Matches(tail).Count;
        var tailFormal = Formal.Matches(tail).Count;

        if (tailInformal > 0 && formal > 0 && tailFormal == 0)
        {
            return new TranslationFinding(
                Code, "Прежнее звено обращается на «ты», это — на «вы».", TranslationCheckSeverity.Warning);
        }

        if (tailFormal > 0 && informal > 0 && tailInformal == 0)
        {
            return new TranslationFinding(
                Code, "Прежнее звено обращается на «вы», это — на «ты».", TranslationCheckSeverity.Warning);
        }

        return null;
    }

    [GeneratedRegex(@"\b(ты|тебя|тебе|тобой|тобою|твой|твоя|твоё|твое|твои)\b", RegexOptions.IgnoreCase)]
    private static partial Regex MyRegexInformal();

    [GeneratedRegex(@"\b(вы|вас|вам|вами|ваш|ваша|вашё|ваше|ваши)\b", RegexOptions.IgnoreCase)]
    private static partial Regex MyRegexFormal();
}
