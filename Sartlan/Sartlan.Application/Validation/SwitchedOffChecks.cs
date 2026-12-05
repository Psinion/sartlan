using System.Text.Json;

namespace Sartlan.Application.Validation;

// Which Translation Checks a Project has switched off: a JSON array of check codes kept in a column of
// its own. A column that cannot be read switches nothing off — a Project keeps every check rather than
// quietly losing the findings it would still earn.
public static class SwitchedOffChecks
{
    public static IReadOnlyList<string> Read(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored))
        {
            return [];
        }

        try
        {
            var codes = JsonSerializer.Deserialize<List<string>>(stored) ?? [];

            return codes.Where(code => !string.IsNullOrWhiteSpace(code)).ToList();
        }
        catch (JsonException)
        {
            return [];
        }
    }

    // No switched-off check is stored as no value at all, not as "[]".
    public static string? Write(IEnumerable<string>? codes)
    {
        var kept = (codes ?? [])
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .Distinct()
            .ToList();

        return kept.Count == 0 ? null : JsonSerializer.Serialize(kept);
    }
}
