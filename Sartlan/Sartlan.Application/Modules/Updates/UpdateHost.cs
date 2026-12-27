using System.Text.RegularExpressions;

namespace Sartlan.Application.Modules.Updates;

// The pure rules of reading the host layout around the container: what a compose bind says
// about the host, and what must never leave the updater's log. The Docker conversation itself
// lives with the composition root; these rules are testable without a daemon.
public static class UpdateHost
{
    // A secret embedded in an https URL must not ride into the log the browser shows.
    private static readonly Regex CredentialInUrl = new("://[^/\\s@:]+:[^/\\s@]+@", RegexOptions.Compiled);

    // "src:dst[:mode]" — a host path never holds a colon here, so the split is honest.
    public static (string Source, string Destination)? ParseBind(string? bind)
    {
        if (string.IsNullOrEmpty(bind))
        {
            return null;
        }

        var parts = bind!.Split(':');
        return parts.Length switch
        {
            2 => (parts[0], parts[1]),
            >= 3 => (string.Join(':', parts[..^2]), parts[^2]),
            _ => null
        };
    }

    // The parent folder of the mounted data directory is the checkout compose was run from.
    public static string HostDirectoryOf(string mountedPath)
    {
        var trimmed = mountedPath.TrimEnd('/');
        var at = trimmed.LastIndexOf('/');
        return at <= 0 ? "/" : trimmed[..at];
    }

    public static string RedactCredentials(string text) => CredentialInUrl.Replace(text, "://***@");
}
