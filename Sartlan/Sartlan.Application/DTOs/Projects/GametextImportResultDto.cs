namespace Sartlan.Application.DTOs.Projects;

// What one Game Text import did to the Project's table.
public partial class GametextImportResultDto
{
    public int Added { get; set; }
    public int Updated { get; set; }

    // Entries collapsed onto another entry's Source Text; they wait for the representative's fill.
    public int Duplicates { get; set; }

    // Completed entries whose Source Text changed at re-extract: kept, but the Translation is now
    // standing over different words and should be looked at again.
    public int Stale { get; set; }
}
