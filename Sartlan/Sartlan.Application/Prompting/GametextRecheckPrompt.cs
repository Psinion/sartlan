using System.Text;
using System.Text.RegularExpressions;
using Sartlan.Application.Data.Providers;
using Sartlan.Application.GameText;
using Sartlan.Application.Glossary;
using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Application.Prompting;

// How a Reference Re-check asks its question (ADR 0019). The model is handed the Source Text, the
// finished Translation and, when the Project has one, the Reference Text — and may only say what is
// wrong with the Translation: an empty tag means the line passed, a body is the reason. The answer
// never carries a replacement translation, and Parse reads it with the same line discipline as a
// translating batch.
public static partial class GametextRecheckPrompt
{
    // The finding this pass writes; the Project switches it off by this code like any other check.
    public const string CheckCode = "reference_mismatch";

    // A reason is one sentence of advice, not an essay; a longer one buries the point.
    public const int MaxNoteChars = 300;

    public static IReadOnlyList<LlmMessage> Build(
        Project project,
        IReadOnlyList<TextEntry> batch)
    {
        var lines = new StringBuilder();
        var translations = new StringBuilder();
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

            translations.Append("<translation n=\"").Append(at + 1).Append('>')
                .Append((entry.Translation ?? string.Empty).Trim()).Append("</translation>\n");

            var reference = GametextSources.Of(sources, project.ReferenceLanguage);

            if (!string.IsNullOrWhiteSpace(reference))
            {
                hasReference = true;
                references.Append("<original n=\"").Append(at + 1).Append('>')
                    .Append(reference.Trim()).Append("</original>\n");
            }
        }

        var body = new List<string>
        {
            "<lines>\n" + lines.ToString().TrimEnd() + "\n</lines>",
            "<translation>\n" + translations.ToString().TrimEnd() + "\n</translation>"
        };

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

    // The answer read back: every numbered tag exactly once — an empty body is a clean line, a body
    // is the reason to flag it. A missing or repeated tag is no answer for this batch at all.
    public static (bool Ok, string?[] Notes) Parse(string? answer, int expected)
    {
        if (string.IsNullOrWhiteSpace(answer))
        {
            return (false, []);
        }

        var notes = new string?[expected];
        var seen = new bool[expected];

        foreach (Match match in LineTags().Matches(answer))
        {
            var number = int.Parse(match.Groups[1].Value);

            if (number < 1 || number > expected || seen[number - 1])
            {
                return (false, []);
            }

            seen[number - 1] = true;

            var body = match.Groups[2].Value.Trim();

            notes[number - 1] = body.Length == 0 ? null : body[..Math.Min(body.Length, MaxNoteChars)];
        }

        return seen.All(used => used) ? (true, notes) : (false, []);
    }

    // The pieces of the Translation the reason quotes in «»; a quote only counts when the Translation
    // actually contains it, so a model that re-wraps the words points at nothing.
    public static IReadOnlyList<string> QuotedIn(string note, string? translation)
    {
        if (string.IsNullOrWhiteSpace(translation))
        {
            return [];
        }

        var excerpts = new List<string>();

        foreach (Match match in Quotation().Matches(note))
        {
            var quote = match.Groups[1].Value.Trim();

            if (quote.Length == 0
                || !translation.Contains(quote, StringComparison.OrdinalIgnoreCase)
                || excerpts.Contains(quote, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            excerpts.Add(quote[..Math.Min(quote.Length, 120)]);

            if (excerpts.Count == 3)
            {
                break;
            }
        }

        return excerpts;
    }

    private static string BuildInstructions(Project project, IReadOnlyList<TextEntry> batch, bool hasReference)
    {
        var parts = new List<string>
        {
            "Ты вычитчик: сверь каждый перевод <translation> с исходными строками <lines>"
            + (hasReference ? " и с оригиналом <source_original>" : string.Empty)
            + ". Сообщай только о явном расхождении: искажённый смысл, перепутанное имя, обращение "
            + "или факт, противоречие оригиналу. Не придирайся к стилю."
        };

        // The Glossary names the renderings the translation is held to; a term rendered differently
        // from the approved one is exactly a mismatch worth flagging.
        var sources = string.Join("\n", batch.Select(entry =>
            GametextSources.Of(GametextSources.Read(entry.Sources), project.SourceLanguage) ?? string.Empty));

        var glossary = GlossaryText.Render(GlossaryFilter.ForSource(GlossaryText.Read(project.Glossary), sources));

        if (glossary is not null)
        {
            parts.Add("<glossary>\n" + glossary + "\n</glossary>\n\n" + PromptRules.Glossary);
        }

        parts.Add(
            "На каждую строку — ровно один тег <l n=\"N\"></l> с тем же номером. Строка в порядке — "
            + "пустой тег. Нашёл расхождение — внутри тега одно короткое пояснение и дословная цитата "
            + "из перевода в «». Свой перевод не предлагай, перефразируй цитаты не давай — цитируй "
            + "перевод слово в слово.");

        return string.Join("\n\n", parts);
    }

    [GeneratedRegex(@"<l\s+n=""(\d+)""[^>]*>(.*?)</l>", RegexOptions.Singleline)]
    private static partial Regex LineTags();

    [GeneratedRegex("«([^»]+)»")]
    private static partial Regex Quotation();
}
