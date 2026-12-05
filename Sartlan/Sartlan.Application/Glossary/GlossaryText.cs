using System.Text.Json;

namespace Sartlan.Application.Glossary;

// A Project's Glossary is one text column, and it holds either JSON entries — what the UI writes — or
// the plain `термин = вариант | вариант` lines a person pastes. Reading accepts both, so rows that
// predate entries keep working.
public static class GlossaryText
{
    private const char TermSeparator = '=';
    private const char RenderingSeparator = '|';

    private static readonly char[] LineSeparators = ['\r', '\n'];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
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
    // back. Terms nobody approved are left out — a proposal binds neither the model nor the checks.
    public static string? Render(IEnumerable<GlossaryEntry> entries)
    {
        var lines = entries
            .Where(entry => entry.Approved
                            && !string.IsNullOrWhiteSpace(entry.Term)
                            && entry.Renderings.Count > 0)
            .Select(entry => entry.Term + " = " + string.Join(" | ", entry.Renderings))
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
                    Merge(entries, entry with { Term = term, Renderings = renderings });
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

    // One `термин = вариант | вариант` line. A line that does not read as a term is simply left out
    // here: showing a person which lines were not understood is the UI's job.
    private static void Add(List<GlossaryEntry> entries, string line)
    {
        var separator = line.IndexOf(TermSeparator);

        if (separator <= 0)
        {
            return;
        }

        var term = line[..separator].Trim();
        var renderings = Clean(line[(separator + 1)..].Split(RenderingSeparator));

        if (term.Length == 0 || renderings.Count == 0)
        {
            return;
        }

        Merge(entries, new GlossaryEntry(term, renderings));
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
            Renderings = Clean([.. existing.Renderings, .. entry.Renderings])
        };
    }
}
