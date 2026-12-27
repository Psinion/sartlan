namespace Sartlan.Application.DTOs.Projects;

// A line as a Game Text format carries it: the game's key, the optional labels, the source texts
// by language, and the Translation on the way out.
public partial class GametextEntryDto
{
    public string ExternalId { get; set; } = string.Empty;

    public string? GroupLabel { get; set; }

    public string? Speaker { get; set; }

    public Dictionary<string, string> Sources { get; set; } = new();

    public string? Translation { get; set; }
}
