using Sartlan.Application.Data.Providers;
using Sartlan.Application.Glossary;
using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Application.Prompting;

// How a Selection Rewrite is asked for. The whole ChainLink travels with the request — Source Text,
// Translation and the Context Tail of the link before it — and only the stretch the person selected
// is wrapped in <edit_this>, because a fragment rewritten in isolation comes back in another case,
// another address and sometimes another tense than the sentence it has to drop into.
public static class RewritePrompt
{
    private const string RewriteRule =
        "Правишь одну выделенную часть готового перевода. Перепиши только то, что обёрнуто в "
        + "<edit_this>. Остальной перевод и оригинал даны для того, чтобы фрагмент стыковался с ними: "
        + "падеж, число, род, время и обращение задай те же, что у слов вокруг. Верни один переписанный "
        + "фрагмент — без остального перевода, без кавычек вокруг него и без пояснений.";

    private const string DirectionRule =
        "<direction> — чего ждёт от правки человек, который её заказал.";

    public static IReadOnlyList<LlmMessage> Build(
        Project project,
        ChainLink? predecessor,
        string sourceText,
        SelectionRewrite rewrite,
        int contextTailBudgetChars)
    {
        var contextTail = ContextTail.Render(predecessor, contextTailBudgetChars);
        var hasDirection = !string.IsNullOrWhiteSpace(rewrite.Direction);

        var body = new List<string>();

        if (contextTail is not null)
        {
            body.Add(contextTail);
        }

        body.Add("<source_text>\n" + sourceText.Trim() + "\n</source_text>");

        body.Add("<translation>\n" + Marked(rewrite) + "\n</translation>");

        if (hasDirection)
        {
            body.Add("<direction>\n" + rewrite.Direction!.Trim() + "\n</direction>");
        }

        var tried = AlreadyTried(rewrite.AlreadyTried);

        if (tried is not null)
        {
            body.Add(tried);
        }

        return
        [
            new LlmMessage("system", BuildInstructions(project, sourceText, contextTail is not null, hasDirection)),
            new LlmMessage("user", string.Join("\n\n", body))
        ];
    }

    // The Translation with the selected stretch wrapped, everything around it left exactly as it is.
    private static string Marked(SelectionRewrite rewrite)
        => rewrite.Translation[..rewrite.Start]
           + "<edit_this>" + rewrite.Selected + "</edit_this>"
           + rewrite.Translation[rewrite.End..];

    // The Variants already produced for this selection. A model that is not told what it already
    // answered produces the same sentence again.
    private static string? AlreadyTried(IReadOnlyList<string>? variants)
    {
        var tried = variants?
            .Where(variant => !string.IsNullOrWhiteSpace(variant))
            .Select(variant => "«" + variant.Trim() + "»")
            .ToList();

        return tried is not { Count: > 0 }
            ? null
            : "<already_tried>\n"
              + string.Join("\n", tried)
              + "\nТак уже есть — нужно иначе, не повторяй это.\n</already_tried>";
    }

    // The same instructions a translation request carries: a rewrite is bound by the Project's style
    // and by its Glossary just as the first answer was.
    private static string BuildInstructions(
        Project project,
        string sourceText,
        bool hasContextTail,
        bool hasDirection)
    {
        var parts = new List<string>();

        if (!string.IsNullOrWhiteSpace(project.SystemPrompt))
        {
            parts.Add(project.SystemPrompt.Trim());
        }

        var glossary = GlossaryText.Render(GlossaryFilter.ForSource(GlossaryText.Read(project.Glossary), sourceText));

        if (glossary is not null)
        {
            parts.Add("<glossary>\n" + glossary + "\n</glossary>\n\n" + PromptRules.Glossary);
        }

        parts.Add(RewriteRule);

        if (hasContextTail)
        {
            parts.Add(PromptRules.ContextTail);
        }

        if (hasDirection)
        {
            parts.Add(DirectionRule);
        }

        return string.Join("\n\n", parts);
    }
}
