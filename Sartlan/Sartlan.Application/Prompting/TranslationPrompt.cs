using Sartlan.Application.Data.Providers;
using Sartlan.Application.Glossary;
using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Application.Prompting;

// How a translation is asked for: one system message with the Project's instructions, then one user
// message that keeps the Context Tail and the Source Text in separate tags, so the model never takes
// the tail for material to translate.
public static class TranslationPrompt
{
    private const string GlossaryRule =
        "Переводи термины из <glossary> только так, как указано в нём.";

    private const string ContextTailRule =
        "<context_previous> — это конец уже переведённого фрагмента, который стоит прямо перед "
        + "текущим. Не переводи его, не пересказывай и не продолжай. Используй его только для того, "
        + "чтобы в переводе совпали род, имена, время, обращение и стиль.";

    public static IReadOnlyList<LlmMessage> Build(
        Project project,
        ChainLink? predecessor,
        string sourceText,
        int contextTailBudgetChars)
    {
        var contextTail = ContextTail.Render(predecessor, contextTailBudgetChars);

        var instructions = BuildInstructions(project, sourceText, hasContextTail: contextTail is not null);

        var body = new List<string>();

        if (contextTail is not null)
        {
            body.Add(contextTail);
        }

        body.Add("<source_text>\n" + sourceText.Trim() + "\n</source_text>");

        var messages = new List<LlmMessage>();

        if (instructions is not null)
        {
            messages.Add(new LlmMessage("system", instructions));
        }

        messages.Add(new LlmMessage("user", string.Join("\n\n", body)));

        return messages;
    }

    // Only the terms this Source Text mentions reach the model, so a Glossary of three hundred rows
    // never turns into three hundred instructions about words nobody is translating.
    private static string? BuildInstructions(Project project, string sourceText, bool hasContextTail)
    {
        var parts = new List<string>();

        if (!string.IsNullOrWhiteSpace(project.SystemPrompt))
        {
            parts.Add(project.SystemPrompt.Trim());
        }

        var glossary = GlossaryText.Render(GlossaryFilter.ForSource(GlossaryText.Read(project.Glossary), sourceText));

        if (glossary is not null)
        {
            parts.Add("<glossary>\n" + glossary + "\n</glossary>\n\n" + GlossaryRule);
        }

        if (hasContextTail)
        {
            parts.Add(ContextTailRule);
        }

        return parts.Count == 0 ? null : string.Join("\n\n", parts);
    }
}
