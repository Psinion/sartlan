namespace Sartlan.Application.DTOs.Projects;

// How far a Project's Glossary Map pass has got, read by the settings UI while the pass is still
// running in another request. Scanned and Total count ChainLinks, not requests (ADR 0014).
public class GlossaryScanProgressDto
{
    public int Scanned { get; set; }

    public int Total { get; set; }

    public bool Running { get; set; }
}
