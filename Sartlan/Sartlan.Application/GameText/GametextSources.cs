using System.Text.Json;

namespace Sartlan.Application.GameText;

// The source texts of one TextEntry, kept as a JSON map { language: text }. The Project's
// SourceLanguage picks what everything else reads; the rest are Reference Texts for the model.
public static class GametextSources
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public static Dictionary<string, string> Read(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored))
        {
            return [];
        }

        try
        {
            var map = JsonSerializer.Deserialize<Dictionary<string, string>>(stored, JsonOptions);

            return map is null
                ? []
                : map.Where(pair => !string.IsNullOrEmpty(pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value);
        }
        catch (JsonException)
        {
            return [];
        }
    }

    public static string Write(IReadOnlyDictionary<string, string> sources)
        => JsonSerializer.Serialize(sources, JsonOptions);

    // The one source text that carries meaning: the Source Language's. A missing key is no text.
    public static string? Of(IReadOnlyDictionary<string, string> sources, string? language)
        => language is not null && sources.TryGetValue(language, out var text) ? text : null;
}
