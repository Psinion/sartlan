using System.Text;
using Sartlan.Application.Data.Providers;

namespace Sartlan.Application.Prompting;

// The Synopsis Pass: a map over the Chain's Source Text — one dry note per batch — and one reduce
// request that turns the notes into the card the person reads before deciding whether this book is
// worth translating at all. The notes are never stored; only the finished Synopsis is.
public static class SynopsisPrompt
{
    // The instruction a person can replace with their own — the personal wording belongs to the
    // Project, not to the code. This default only fixes the shape of the card.
    public const string DefaultInstruction =
        "Перескажи текст кратко на русском языке. Опиши сюжет, ключевые сцены (чем подробнее, " +
        "тем лучше) и концовку. Опиши действующие лица по следующему шаблону: \"фио в оригинале\" — " +
        "\"фио переведённое\" (пол), краткое описание. Отметь особенности содержания, важные для " +
        "решения о переводе: тон и специфику истории. Насколько история закончена?";

    // One batch of the Map half: Source Text goes in, a compact Russian note comes back. The note
    // only has to survive the reduce request, so it is read as free text, never as JSON.
    public static IReadOnlyList<LlmMessage> BuildMapRequest(IReadOnlyList<string> batch)
    {
        var text = new StringBuilder();

        for (var at = 0; at < batch.Count; at += 1)
        {
            text.Append("<fragment>").Append(batch[at]).Append("</fragment>\n");
        }

        return
        [
            new LlmMessage(
                "system",
                "Ты ведёшь рабочие заметки по художественному тексту для будущего пересказа. " +
                "Отвечай по-русски, без оценок и без вступлений."),
            new LlmMessage(
                "user",
                "Каждый <fragment> — часть одной книги. Сделай одну заметку на все фрагменты: " +
                "кто действует (имена как в тексте), что происходит, какие сцены ключевые; " +
                "отметь тон сцен. 5–10 предложений."),
            new LlmMessage("user", text.ToString()),
        ];
    }

    // The reduce half: the person's instruction on top, the Map notes below. Nothing else — the card
    // is written from the notes, never from a re-read of the book.
    public static IReadOnlyList<LlmMessage> BuildReduceRequest(IReadOnlyList<string> notes, string instruction)
    {
        var material = new StringBuilder();

        for (var at = 0; at < notes.Count; at += 1)
        {
            material.Append("Заметка ").Append(at + 1).Append(":\n").Append(notes[at]).Append("\n\n");
        }

        return
        [
            new LlmMessage(
                "system",
                "Ты составляешь краткое содержание книги по рабочим заметкам. Пиши по-русски и " +
                "строго по заметкам: чего в заметках нет, того не выдумывай."),
            new LlmMessage(
                "user",
                $"{instruction}\n\n{material.ToString().TrimEnd()}"),
        ];
    }
}
