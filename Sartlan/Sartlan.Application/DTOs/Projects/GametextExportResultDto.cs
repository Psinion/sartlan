namespace Sartlan.Application.DTOs.Projects;

// A whole Game Text Project ready to write back to the game, in the game's own entry order.
public partial class GametextExportResultDto
{
    public List<GametextEntryDto> Entries { get; set; } = [];

    // Lines a Translation is not obviously done for — empty, or equal to the Source Text. The
    // source comparison is a signal, never a verdict: a name can legitimately come back unchanged.
    public List<string> Candidates { get; set; } = [];
}
