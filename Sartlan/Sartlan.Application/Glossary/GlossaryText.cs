using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sartlan.Application.Glossary;

// A Project's Glossary is one text column, and it holds either JSON entries — what the UI writes — or
// the plain `термин = вариант | вариант # оговорка` lines a person pastes. Reading accepts both, so
// rows that predate entries keep working.
public static class GlossaryText
{
    private const char TermSeparator = '=';
    private const char RenderingSeparator = '|';

    // A Note hangs off the end of an entry line, after the renderings, because that is where a person
    // writing the line by hand has already stopped caring about the terms.
    private const char NoteSeparator = '#';

    // The Reference Language form of a term rides right behind the term, after `@`, because it belongs
    // to the term and not to its renderings. Like the Note, only the model reads it.
    private const char ReferenceSeparator = '@';

    // A Note is one line of advice, not an essay; a longer one stops being read by the model and
    // turns the Glossary into prose nobody scans.
    public const int MaxNoteChars = 200;

    // A Reference form is a name, not a sentence.
    private const int MaxReferenceChars = 100;

    private static readonly char[] LineSeparators = ['\r', '\n'];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static IReadOnlyList<GlossaryEntry> Read(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored))
        {
            return [];
        }

        var text = stored.Trim();

        if (text.StartsWith('['))
        {
            return FromJson(text);
        }

        var entries = new List<GlossaryEntry>();

        foreach (var line in text.Split(LineSeparators, StringSplitOptions.RemoveEmptyEntries))
        {
            Add(entries, line);
        }

        return entries;
    }

    // The Glossary as a prompt sees it: one term per line, in the same shape a person would paste
    // back, its Note on the same line so the advice stays attached to the term it is about. Terms
    // nobody approved are left out — a proposal binds neither the model nor the checks.
    public static string? Render(IEnumerable<GlossaryEntry> entries)
    {
        var lines = entries
            .Where(entry => entry.Approved
                            && !string.IsNullOrWhiteSpace(entry.Term)
                            && entry.Renderings.Count > 0)
            .Select(entry =>
                entry.Term + (entry.ReferenceForm is null ? "" : $" {ReferenceSeparator}{entry.ReferenceForm}")
                + " = " + string.Join(" | ", entry.Renderings)
                + (entry.Note is null ? "" : " " + NoteSeparator + " " + entry.Note))
            .ToList();

        return lines.Count == 0 ? null : string.Join("\n", lines);
    }

    // The Glossary as it is stored: JSON, and every entry in it — a proposed one has to survive the
    // round trip, or the only place a person could confirm it in would be the same text box that
    // carries the terms they already agreed to.
    public static string? Write(IEnumerable<GlossaryEntry> entries)
    {
        var kept = entries
            .Where(entry => !string.IsNullOrWhiteSpace(entry.Term) && entry.Renderings.Count > 0)
            .ToList();

        return kept.Count == 0 ? null : JsonSerializer.Serialize(kept, JsonOptions);
    }

    private static IReadOnlyList<GlossaryEntry> FromJson(string text)
    {
        try
        {
            var stored = JsonSerializer.Deserialize<List<GlossaryEntry>>(text, JsonOptions) ?? [];

            var entries = new List<GlossaryEntry>();

            foreach (var entry in stored)
            {
                var term = entry.Term?.Trim();
                var renderings = Clean(entry.Renderings);

                if (term is { Length: > 0 } && renderings.Count > 0)
                {
                    Merge(entries, entry with
                    {
                        Term = term,
                        Renderings = renderings,
                        Note = CleanNote(entry.Note),
                        ReferenceForm = CleanReference(entry.ReferenceForm)
                    });
                }
            }

            return entries;
        }
        catch (JsonException)
        {
            // A column that stopped being readable is an empty Glossary, not a crashed run.
            return [];
        }
    }

    // One `термин @форма = вариант | вариант # оговорка` line. A line that does not read as a term is
    // simply left out here: showing a person which lines were not understood is the UI's job.
    private static void Add(List<GlossaryEntry> entries, string line)
    {
        var separator = line.IndexOf(TermSeparator);

        if (separator <= 0)
        {
            return;
        }

        // The Reference form is searched for only in the part before the `=`, so a rendering may
        // still carry the mark — the same deal a Note makes with the term.
        var termPart = line[..separator];
        var referenceAt = termPart.IndexOf(ReferenceSeparator);

        var term = (referenceAt < 0 ? termPart : termPart[..referenceAt]).Trim();
        var reference = referenceAt < 0 ? null : CleanReference(termPart[(referenceAt + 1)..]);
        var rest = line[(separator + 1)..];

        // Only the part after the term is searched for a Note, so a term may still contain the mark.
        var noteAt = rest.IndexOf(NoteSeparator);
        var renderings = Clean(
            (noteAt < 0 ? rest : rest[..noteAt]).Split(RenderingSeparator));

        if (term.Length == 0 || renderings.Count == 0)
        {
            return;
        }

        Merge(entries, new GlossaryEntry(
            term,
            renderings,
            true,
            noteAt < 0 ? null : CleanNote(rest[(noteAt + 1)..]),
            reference));
    }

    // A Note is one line of text kept to a length. Line breaks cannot reach it from a pasted Glossary,
    // but they can arrive from JSON, and a Note that spans lines stops being one line of an entry.
    private static string? CleanNote(string? note)
    {
        if (string.IsNullOrWhiteSpace(note))
        {
            return null;
        }

        var cleaned = note.Trim().Replace('\r', ' ').Replace('\n', ' ');

        return cleaned.Length == 0 ? null : cleaned[..Math.Min(cleaned.Length, MaxNoteChars)];
    }

    // A Reference form is one line of name kept to a length, cleaned the way a Note is.
    private static string? CleanReference(string? reference)
    {
        if (string.IsNullOrWhiteSpace(reference))
        {
            return null;
        }

        var cleaned = string.Join(' ', reference.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        return cleaned.Length == 0 ? null : cleaned[..Math.Min(cleaned.Length, MaxReferenceChars)];
    }

    private static List<string> Clean(IEnumerable<string> values)
        => values
            .Select(value => value.Trim())
            .Where(value => value.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    // The same term written twice adds its renderings to the ones already there rather than becoming
    // two entries.
    private static void Merge(List<GlossaryEntry> entries, GlossaryEntry entry)
    {
        var position = entries.FindIndex(
            stored => string.Equals(stored.Term, entry.Term, StringComparison.OrdinalIgnoreCase));

        if (position < 0)
        {
            entries.Add(entry);
            return;
        }

        var existing = entries[position];

        entries[position] = existing with
        {
            Renderings = Clean([.. existing.Renderings, .. entry.Renderings]),
            // The first Note written for a term is the one kept, the same way the first spelling of a
            // term wins its place in the list.
            Note = existing.Note ?? entry.Note,
            ReferenceForm = existing.ReferenceForm ?? entry.ReferenceForm
        };
    }
}
