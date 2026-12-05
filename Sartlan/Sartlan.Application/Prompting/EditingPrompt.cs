using Sartlan.Application.Data.Providers;

namespace Sartlan.Application.Prompting;

// How an Editing Pass is asked for: a second, blind request over the finished Translation.
//
// Blind on purpose. A model that sees the Source Text alongside its own answer starts comparing them
// and re-translates, which is how a pass meant to fix agreement in gender and address ends up
// rewriting the link and losing the terms the first pass got right. So the editor is given the
// Russian and nothing to check it against but the text before it and the terms the Project pins down.
public static class EditingPrompt
{
    private const string EditorRule =
        "Ты редактор готового перевода. Оригинала перед тобой нет и сверяться не с чем — правь сам "
        + "русский текст: согласование рода, числа и падежа, переходы «ты»/«вы», обрывы фраз, повторы, "
        + "кальки и несогласованные имена. Не переводи заново, не добавляй и не убирай предложения, не "
        + "поясняй и не комментируй. Верни только исправленный текст целиком.";

    private const string PreviousRule =
        "<previous_translation> — конец перевода, который стоит прямо перед этим текстом. Не правь его "
        + "и не продолжай; сверяй с ним род, имена, время, обращение и стиль.";

    private const string GlossaryRule =
        "Термины из <glossary> в тексте уже переведены правильно: не заменяй их синонимами.";

    public static IReadOnlyList<LlmMessage> Build(
        string translation,
        string? previousTranslation,
        string? glossary)
    {
        var parts = new List<string> { EditorRule };

        if (previousTranslation is not null)
        {
            parts.Add(PreviousRule);
        }

        if (glossary is not null)
        {
            parts.Add(GlossaryRule);
        }

        var body = new List<string>();

        // The previous Translation goes first: it is the thing the text being edited has to agree
        // with, and it is never the thing being edited.
        if (previousTranslation is not null)
        {
            body.Add("<previous_translation>\n" + previousTranslation.Trim() + "\n</previous_translation>");
        }

        if (glossary is not null)
        {
            body.Add("<glossary>\n" + glossary + "\n</glossary>");
        }

        body.Add("<translation>\n" + translation.Trim() + "\n</translation>");

        return
        [
            new LlmMessage("system", string.Join("\n\n", parts)),
            new LlmMessage("user", string.Join("\n\n", body))
        ];
    }
}
