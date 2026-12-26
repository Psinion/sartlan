using System.Text.RegularExpressions;
using Sartlan.Application.Data.Providers;
using Sartlan.Application.Glossary;

namespace Sartlan.Application.Prompting;

// How a model is asked for the renderings of terms that code already found.
//
// The list of terms never comes from the model. Asked which terms a text has, a model produces a page
// of plausible abstractions, and a person has to read all of it; asked how to render a list it is
// given, a model answers in lines a person can skim. So the asking is narrow, and the Project's own
// instructions travel as a block in the same message — they say what kind of translation the renderings
// have to fit, but they must not swallow the format the answer is read back by.
public static class GlossaryProposalPrompt
{
    // One request per this many candidates: a long enough list for a model to settle into the format,
    // a short enough one that the last lines are still its own.
    public const int CandidatesPerRequest = 40;

    private const int MaxTermChars = 64;

    private static readonly Regex ListMarker = new(@"^[-*•]?\s*(?:\d+[.)]\s+)?", RegexOptions.Compiled);

    public static IReadOnlyList<LlmMessage> Build(
        IReadOnlyList<GlossaryCandidate> candidates,
        string? projectSystemPrompt)
    {
        var block = new List<string>();

        foreach (var candidate in candidates)
        {
            var lines = new List<string> { candidate.Term };

            // The Map pass note - gender, declension, register - is shown so the rendering the model
            // proposes agrees with the one the Translation pass will later have to keep consistent.
            if (!string.IsNullOrWhiteSpace(candidate.Note))
            {
                lines.Add("  - " + candidate.Note!);
            }

            lines.AddRange(candidate.Snippets.Select(snippet => "  " + snippet));

            block.Add(string.Join("\n", lines));
        }

        var body = new List<string>();

        if (!string.IsNullOrWhiteSpace(projectSystemPrompt))
        {
            body.Add("<project_instructions>\n" + projectSystemPrompt.Trim() + "\n</project_instructions>");
        }

        body.Add(
            "Для каждого термина из <candidates> предложи, как его переводить на язык перевода. "
            + "Термин и фрагменты, где он встречается, переводить не нужно — они только для смысла.\n\n"
            + "Формат ответа: одна строка на термин — «термин = вариант перевода». Только эти строки, без "
            + "пояснений, без кавычек, без разметки. Термин пиши точно так, как он дан в списке. Если термин "
            + "не требует особого перевода, просто пропусти его строку.");

        body.Add("<candidates>\n" + string.Join("\n\n", block) + "\n</candidates>");

        return [new LlmMessage("user", string.Join("\n\n", body))];
    }

    // The lines of an answer that read as a term. Everything else — a sentence of apology, a heading,
    // an empty line — is dropped here rather than stored: a person confirms proposals one by one, and
    // rows nobody can read waste the time they came to save.
    public static IReadOnlyList<GlossaryEntry> ReadAnswer(string? answer)
    {
        if (string.IsNullOrWhiteSpace(answer))
        {
            return [];
        }

        var lines = answer
            .Split('\n', '\r')
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && !line.StartsWith("```", StringComparison.Ordinal))
            .Select(line => ListMarker.Replace(line, string.Empty))
            .Select(line => line.Replace("*", string.Empty).Replace('`', ' ').Trim());

        // A "term" the length of a sentence is the model restating the request; a proposed entry that
        // no person recognizes as a term is not worth a row in the list.
        return GlossaryText.Read(string.Join("\n", lines))
            .Where(entry => entry.Term.Length <= MaxTermChars)
            .Select(entry => entry with { Approved = false })
            .ToList();
    }

    // The proposals are stored in the order a person reads them: the terms the Chain repeats most sit at
    // the top of the list, so answering a long run of them never starts with the one that matters least.
    // The frequency is code's own Occurrences count, never a number the model was asked to guess, and a
    // scanned term ranks by how many ChainLinks name it - the same measure the render prompt is ranked by
    // (ADR 0014). A proposal whose term is not among the candidates keeps the last place and is dropped
    // by the merge anyway.
    public static IReadOnlyList<GlossaryEntry> RankByFrequency(
        IEnumerable<GlossaryEntry> answered,
        IReadOnlyList<GlossaryCandidate> candidates)
    {
        var occurrences = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var candidate in candidates)
        {
            var term = TermMatch.Normalize(candidate.Term);

            if (term is not null)
            {
                occurrences[term] = candidate.Occurrences;
            }
        }

        return answered
            .OrderByDescending(entry => occurrences.GetValueOrDefault(TermMatch.Normalize(entry.Term) ?? string.Empty, 0))
            .ThenBy(entry => entry.Term, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
