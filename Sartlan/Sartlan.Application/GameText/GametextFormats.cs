using System.Text.Json;
using System.Text.Json.Serialization;
using Sartlan.Application.DTOs.Projects;

namespace Sartlan.Application.GameText;

// The format adapters of Game Text import and export (ADR 0017). A format is the only place that
// knows a game file's shape and what its order means: reading order, labels, and how to write the
// lines back so they land where they came from. The core never sees a format, only entries.
public static class GametextFormats
{
    public const string Faraway = "faraway";

    // The neutral contract every extraction script can aim at: the entry as the service itself
    // stores it, in reading order, no game shape around it. `group` and `speaker` are labels,
    // `sources` is { language: text }, and a Translation may ride along on the way in.
    public const string Entries = "entries";

    // Far Away's chunks: a JSON array of { id, speaker, src, zh, ru }. The id is
    // "bundle|CAB|<number>|storyText", and within a file the numbers ascend against the game's
    // reading direction — the story is read bottom up — so reading order is the reversed file.
    // The Chinese original rides along as the Reference Text; a chunk without it is still a line.
    private const string StoryText = "storyText";

    public static bool Supports(string? format) => format is Faraway or Entries;

    public static List<GametextEntryDto> Read(string? format, string fileJson)
    {
        if (format == Entries)
        {
            return ReadEntries(fileJson);
        }

        if (format != Faraway)
        {
            throw new ArgumentException($"Unknown Game Text format '{format}'", nameof(format));
        }

        var rows = JsonSerializer.Deserialize<List<FarawayRow>>(fileJson, JsonOptions) ?? [];

        // Reversed once, here: after import the OrderIndex simply is reading order.
        var entries = new List<GametextEntryDto>();

        for (var at = rows.Count - 1; at >= 0; at -= 1)
        {
            var row = rows[at];

            if (string.IsNullOrWhiteSpace(row.Id) || string.IsNullOrWhiteSpace(row.Src))
            {
                continue;
            }

            entries.Add(new GametextEntryDto
            {
                ExternalId = row.Id!,
                // The scene the id names: "bundle|CAB". An adapter label, never interpreted.
                GroupLabel = GroupOf(row.Id),
                Speaker = string.IsNullOrWhiteSpace(row.Speaker) ? null : row.Speaker,
                Sources = SourcesOf(row.Src!, row.Zh),
                Translation = string.IsNullOrWhiteSpace(row.Ru) ? null : row.Ru
            });
        }

        return entries;
    }

    // The faraway file rebuilt from entries, back in the game's own file order.
    public static string Write(string? format, IReadOnlyList<GametextEntryDto> entries)
    {
        if (format == Entries)
        {
            return WriteEntries(entries);
        }

        if (format != Faraway)
        {
            throw new ArgumentException($"Unknown Game Text format '{format}'", nameof(format));
        }

        var rows = new List<FarawayRow>(entries.Count);

        for (var at = entries.Count - 1; at >= 0; at -= 1)
        {
            var entry = entries[at];

            rows.Add(new FarawayRow
            {
                Id = entry.ExternalId,
                Speaker = entry.Speaker ?? string.Empty,
                Src = GametextSources.Of(entry.Sources, "en") ?? string.Empty,
                Zh = GametextSources.Of(entry.Sources, "zh") ?? string.Empty,
                Ru = entry.Translation ?? string.Empty
            });
        }

        return JsonSerializer.Serialize(rows, JsonOptions);
    }

    // "bundle|CAB|3845|storyText" → "bundle|CAB": the two id segments before the number. An id in
    // another shape gets no label rather than a wrong one.
    private static string? GroupOf(string externalId)
    {
        var parts = externalId.Split('|');

        return parts.Length >= 3 && long.TryParse(parts[2], out _)
            ? $"{parts[0]}|{parts[1]}"
            : null;
    }

    // The line's texts by language: the English `src` is the Source Text, the Chinese `zh` joins
    // as the Reference Text when the chunk carries one — a blank `zh` is no text, not an empty one.
    private static Dictionary<string, string> SourcesOf(string src, string? zh)
    {
        var sources = new Dictionary<string, string> { ["en"] = src };

        if (!string.IsNullOrWhiteSpace(zh))
        {
            sources["zh"] = zh;
        }

        return sources;
    }

    // The contract file: { "entries": [...] } in reading order, kept as written — the service
    // never reverses or sorts this format. A line without an id or without any source text is out.
    private static List<GametextEntryDto> ReadEntries(string fileJson)
    {
        var file = JsonSerializer.Deserialize<EntriesFile>(fileJson, JsonOptions) ?? new EntriesFile();
        var entries = new List<GametextEntryDto>();

        foreach (var row in file.Entries ?? [])
        {
            if (string.IsNullOrWhiteSpace(row.ExternalId))
            {
                continue;
            }

            var sources = (row.Sources ?? [])
                .Where(pair => !string.IsNullOrWhiteSpace(pair.Key) && !string.IsNullOrWhiteSpace(pair.Value))
                .ToDictionary(pair => pair.Key, pair => pair.Value);

            if (sources.Count == 0)
            {
                continue;
            }

            entries.Add(new GametextEntryDto
            {
                ExternalId = row.ExternalId,
                GroupLabel = string.IsNullOrWhiteSpace(row.Group) ? null : row.Group,
                Speaker = string.IsNullOrWhiteSpace(row.Speaker) ? null : row.Speaker,
                Sources = sources,
                Translation = string.IsNullOrWhiteSpace(row.Translation) ? null : row.Translation
            });
        }

        return entries;
    }

    private static string WriteEntries(IReadOnlyList<GametextEntryDto> entries) => JsonSerializer.Serialize(
        new EntriesFile
        {
            Entries = entries.Select(entry => new EntriesRow
            {
                ExternalId = entry.ExternalId,
                Group = entry.GroupLabel,
                Speaker = entry.Speaker,
                Sources = entry.Sources,
                Translation = entry.Translation
            }).ToList()
        },
        JsonOptions);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private sealed class FarawayRow
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("speaker")]
        public string? Speaker { get; set; }

        [JsonPropertyName("src")]
        public string? Src { get; set; }

        [JsonPropertyName("zh")]
        public string? Zh { get; set; }

        [JsonPropertyName("ru")]
        public string? Ru { get; set; }
    }

    private sealed class EntriesFile
    {
        [JsonPropertyName("entries")]
        public List<EntriesRow>? Entries { get; set; }
    }

    private sealed class EntriesRow
    {
        [JsonPropertyName("externalId")]
        public string? ExternalId { get; set; }

        [JsonPropertyName("group")]
        public string? Group { get; set; }

        [JsonPropertyName("speaker")]
        public string? Speaker { get; set; }

        [JsonPropertyName("sources")]
        public Dictionary<string, string>? Sources { get; set; }

        [JsonPropertyName("translation")]
        public string? Translation { get; set; }
    }
}
