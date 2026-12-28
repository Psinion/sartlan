using System.Text;
using System.Text.RegularExpressions;
using Sartlan.Application.Data.Providers;
using Sartlan.Application.GameText;
using Sartlan.Application.Glossary;
using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Application.Prompting;

// How an Entry Batch is asked for (ADR 0017): one system message with the Project's instructions
// and the structure rule, one user message carrying the previous Translations, the numbered lines
// and, when the Project has one, the Reference Texts under the same numbers. The answer has to
// come back as the same numbered tags, and Parse is the strict reader that decides whether it did.
public static partial class GametextPrompt
{
    public static IReadOnlyList<LlmMessage> BuildBatch(
        Project project,
        IReadOnlyList<TextEntry> batch,
        IReadOnlyList<TextEntry> contextPrevious,
        int contextTailBudgetChars)
    {
        var lines = new StringBuilder();
        var references = new StringBuilder();
        var hasReference = false;

        for (var at = 0; at < batch.Count; at += 1)
        {
            var entry = batch[at];
            var sources = GametextSources.Read(entry.Sources);
            var source = GametextSources.Of(sources, project.SourceLanguage) ?? string.Empty;
            var who = entry.Speaker is null ? string.Empty : $" who=\"{entry.Speaker}\"";

            lines.Append("<l n=\"").Append(at + 1).Append('"').Append(who).Append('>')
                .Append(source.Trim()).Append("</l>\n");

            var reference = GametextSources.Of(sources, project.ReferenceLanguage);

            if (!string.IsNullOrWhiteSpace(reference))
            {
                hasReference = true;
                references.Append("<l n=\"").Append(at + 1).Append('>')
                    .Append(reference.Trim()).Append("</l>\n");
            }
        }

        var body = new List<string>();

        var tail = RenderContextTail(contextPrevious, contextTailBudgetChars);

        if (tail is not null)
        {
            body.Add(tail);
        }

        body.Add("<lines>\n" + lines.ToString().TrimEnd() + "\n</lines>");

        if (hasReference)
        {
            body.Add(
                $"<source_original lang=\"{project.ReferenceLanguage}\">\n"
                + references.ToString().TrimEnd()
                + "\n</source_original>");
        }

        return
        [
            new LlmMessage("system", BuildInstructions(project, batch, hasReference)),
            new LlmMessage("user", string.Join("\n\n", body)),
        ];
    }

    // The Repair Pass: the same request plus a complaint about what came back wrong, before the
    // answer is parsed again.
    public static IReadOnlyList<LlmMessage> WithComplaint(IReadOnlyList<LlmMessage> request, string complaint)
        => [.. request, new LlmMessage("user", complaint)];

    // The answer read back: expected numbered tags, each exactly once, none empty. Anything else is
    // no answer for this batch at all — half of it is never kept.
    public static (bool Ok, string[] Bodies) Parse(string? answer, int expected)
    {
        if (string.IsNullOrWhiteSpace(answer))
        {
            return (false, []);
        }

        var bodies = new string[expected];
        var seen = new bool[expected];

        foreach (Match match in LineTags().Matches(answer))
        {
            var number = int.Parse(match.Groups[1].Value);

            if (number < 1 || number > expected || seen[number - 1])
            {
                return (false, []);
            }

            var body = match.Groups[2].Value.Trim();

            if (body.Length == 0)
            {
                return (false, []);
            }

            bodies[number - 1] = body;
            seen[number - 1] = true;
        }

        return seen.All(used => used) ? (true, bodies) : (false, []);
    }

    private static string BuildInstructions(Project project, IReadOnlyList<TextEntry> batch, bool hasReference)
    {
        var parts = new List<string>();

        if (!string.IsNullOrWhiteSpace(project.SystemPrompt))
        {
            parts.Add(project.SystemPrompt.Trim());
        }

        // Every line of the batch is searched for terms: the Glossary still binds one row per term,
        // but a batch speaks with many voices, so filtering happens over the whole run of lines.
        var sources = string.Join("\n", batch.Select(entry =>
            GametextSources.Of(GametextSources.Read(entry.Sources), project.SourceLanguage) ?? string.Empty));

        var glossary = GlossaryText.Render(GlossaryFilter.ForSource(GlossaryText.Read(project.Glossary), sources));

        if (glossary is not null)
        {
            parts.Add("<glossary>\n" + glossary + "\n</glossary>\n\n" + PromptRules.Glossary);
        }

        parts.Add(
            "Каждая строка перевода — отдельный текст игры. Ответь ровно одним тегом <l n=\"N\"></l> "
            + "на каждую нумерованную строку: те же номера, тот же порядок, по одному тегу на строку. "
            + "Не объясняй, не комментируй, строки не объединяй и не разбивай.");

        if (hasReference)
        {
            parts.Add(
                $"<source_original lang=\"{project.ReferenceLanguage}\"> — оригинал игры. Переводи с нумерованных "
                + "строк <lines>, но где английский и оригинал расходятся — верь оригиналу: имена, обращения "
                + "и смысл спорных мест бери из него.");
        }

        return string.Join("\n\n", parts);
    }

    // The lines already translated just before the batch, as plain "Speaker: translation" lines —
    // context for continuity, never material to translate. Only the end of the run is worth
    // keeping, so an over-budget tail loses its beginning, line by line.
    private static string? RenderContextTail(IReadOnlyList<TextEntry> contextPrevious, int budgetChars)
    {
        if (contextPrevious.Count == 0 || budgetChars <= 0)
        {
            return null;
        }

        var lines = new List<string>();
        var chars = 0;

        for (var at = contextPrevious.Count - 1; at >= 0; at -= 1)
        {
            var translation = contextPrevious[at].Translation;

            if (string.IsNullOrWhiteSpace(translation))
            {
                continue;
            }

            var speaker = contextPrevious[at].Speaker;
            var line = speaker is null ? translation.Trim() : $"{speaker}: {translation.Trim()}";

            if (chars + line.Length > budgetChars)
            {
                break;
            }

            lines.Insert(0, line);
            chars += line.Length;
        }

        return lines.Count == 0
            ? null
            : "<context_previous>\n" + string.Join("\n", lines) + "\n</context_previous>\n\n"
              + "Не переводи <context_previous> — это уже готовые строки перед текущими, они нужны "
              + "только для рода, имён, обращения и стиля.";
    }

    [GeneratedRegex(@"<l\s+n=""(\d+)""[^>]*>(.*?)</l>", RegexOptions.Singleline)]
    private static partial Regex LineTags();
}
