namespace Sartlan.Llm.Access;

// Provider settings store the root of the server, e.g. "http://localhost:8080".
// Addresses saved earlier may carry a trailing slash or the OpenAI "/v1" prefix; both are
// accepted here so that those installations keep working.
public static class ServerRoot
{
    public static string ToRoot(string? apiUrl, string defaultRoot)
    {
        var root = string.IsNullOrWhiteSpace(apiUrl) ? defaultRoot : apiUrl.Trim();

        root = root.TrimEnd('/');

        if (root.EndsWith("/v1", StringComparison.OrdinalIgnoreCase))
        {
            root = root[..^3];
        }

        return root.TrimEnd('/');
    }
}
