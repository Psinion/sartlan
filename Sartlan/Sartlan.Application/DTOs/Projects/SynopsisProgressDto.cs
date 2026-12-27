namespace Sartlan.Application.DTOs.Projects;

// How far a Project's Synopsis Pass has got, read by the settings UI while the pass runs in another
// request. Scanned and Total count ChainLinks, not requests.
public class SynopsisProgressDto
{
    public int Scanned { get; set; }

    public int Total { get; set; }

    public bool Running { get; set; }
}
