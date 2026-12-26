using System.Text.Json;
using Sartlan.Application.Data.Providers;
using Sartlan.Application.Glossary;

namespace Sartlan.Application.Prompting;

// The Map half of the Extraction Pass: read one ChainLink and write down the entities it names and
// what a translator needs to know about them that a rendering cannot say — gender, whether a name
// declines, who is speaking, the register a word carries, a pun that will not survive.
//
// This is not the renderings pass. Code already picks which terms exist (GlossaryCandidates) and a
// model is never asked to list them, because it invents plausible ones on request (ADR 0008). Here the
// model is asked only what it can see in this one chunk about terms it is shown in passing — and about
// the ones code cannot see at all, like a first-person voice or a slang register. The answers become
// the Note of a proposal (ADR 0014), never a Translation.
public static class GlossaryScanPrompt
{
    // A scanned term the length of a clause is the model restating the request, not naming an entity.
    private const int MaxTermChars = 64;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    public static IReadOnlyList<LlmMessage> Build(string sourceText, string? projectSystemPrompt)
        => Build(new[] { sourceText }, projectSystemPrompt);

    // A batch of ChainLinks scanned in one request (ADR 0014): fewer model calls over a book, each
    // passage kept in its own <passage> block so the entities still carry the context they came from.
    public static IReadOnlyList<LlmMessage> Build(IReadOnlyList<string> sourceTexts, string? projectSystemPrompt)
    {
        var body = new List<string>();

        if (!string.IsNullOrWhiteSpace(projectSystemPrompt))
        {
            body.Add("<project_instructions>\n" + projectSystemPrompt.Trim() + "\n</project_instructions>");
        }

        body.Add(
            "Прочитай фрагменты перевода, каждый в своём <passage>. Выпиши сущности, которые в них "
            + "названы: имена, виды, места, артефакты, сленг, устойчивые термины. По каждой напиши "
            + "короткую заметку на языке перевода о том, что важно переводчику и чего не видно из самого "
            + "слова: род и число, склоняется ли имя, кто говорит от первого лица, какой регистр или "
            + "сленг, есть ли игра слов. Термин пиши точно так, как он стоит в тексте. Если сказать "
            + "нечего — пропусти сущность. Об одного и того же термина из разных <passage> напиши одну "
            + "строку.\n\n"
            + "Не переводи текст и не объясняй себя. Ответь одним JSON-массивом объектов «term», «note», "
            + "без пояснений вне массива.");

        var index = 1;

        foreach (var sourceText in sourceTexts)
        {
            body.Add($"<passage n=\"{index++}\">\n" + sourceText.Trim() + "\n</passage>");
        }

        return [new LlmMessage("user", string.Join("\n\n", body))];
    }

    // The entities a scan named, with their notes. Everything the model wrapped around the array — a
    // sentence of apology, a code fence, a stray comma — is dropped here rather than stored: only a
    // pair with both a term and a note is worth carrying into the Reduce step, and an empty note adds a
    // row that says nothing.
    public static IReadOnlyList<GlossaryCandidate> ReadAnswer(string? answer)
    {
        if (string.IsNullOrWhiteSpace(answer))
        {
            return [];
        }

        var candidates = new List<GlossaryCandidate>();

        foreach (var region in ObjectRegions(answer))
        {
            ScannedTerm? scanned;

            try
            {
                scanned = JsonSerializer.Deserialize<ScannedTerm>(region, JsonOptions);
            }
            catch (JsonException)
            {
                // A broken object costs only itself, never the good terms written beside it in the array.
                continue;
            }

            if (scanned is null)
            {
                continue;
            }

            var term = scanned.Term?.Trim();
            var note = CleanNote(scanned.Note);

            if (term is not { Length: > 0 } || term.Length > MaxTermChars || note is null)
            {
                continue;
            }

            candidates.Add(new GlossaryCandidate(term, 0, [], note));
        }

        return candidates;
    }

    // Each balanced «{...}» in the answer, one object at a time. A ```json fence and a stray bad byte
    // inside the array then cost the one object they broke, not the whole scan: parsing every object on
    // its own is what lets a real server that writes one malformed row still hand back the rest.
    private static IEnumerable<string> ObjectRegions(string text)
    {
        var depth = 0;
        var start = -1;

        for (var i = 0; i < text.Length; i++)
        {
            switch (text[i])
            {
                case '{':
                    if (depth++ == 0)
                    {
                        start = i;
                    }

                    break;
                case '}' when depth > 0:
                    if (--depth == 0 && start >= 0)
                    {
                        yield return text[start..(i + 1)];
                        start = -1;
                    }

                    break;
            }
        }
    }

    private static string? CleanNote(string? note)
    {
        if (string.IsNullOrWhiteSpace(note))
        {
            return null;
        }

        var cleaned = note.Trim().Replace('\r', ' ').Replace('\n', ' ');

        return cleaned.Length == 0
            ? null
            : cleaned[..Math.Min(cleaned.Length, GlossaryText.MaxNoteChars)];
    }

    private sealed record ScannedTerm(string? Term, string? Note);
}
