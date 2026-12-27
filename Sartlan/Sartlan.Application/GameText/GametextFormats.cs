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

    // Far Away's chunks: a JSON array of { id, speaker, src, ru }. The id is
    // "bundle|CAB|<number>|storyText", and within a file the numbers ascend against the game's
    // reading direction — the story is read bottom up — so reading order is the reversed file.
    private const string StoryText = "storyText";

    public static bool Supports(string? format) => format == Faraway;

    public static List<GametextEntryDto> Read(string? format, string fileJson)
    {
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
                Sources = new Dictionary<string, string> { ["en"] = row.Src! },
                Translation = string.IsNullOrWhiteSpace(row.Ru) ? null : row.Ru
            });
        }

        return entries;
    }

    // The faraway file rebuilt from entries, back in the game's own file order.
    public static string Write(string? format, IReadOnlyList<GametextEntryDto> entries)
    {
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

        [JsonPropertyName("ru")]
        public string? Ru { get; set; }
    }
}
