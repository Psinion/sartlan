using Sartlan.Application.DTOs.Projects;

namespace Sartlan.Application.Modules.Projects;

// Shared, in-memory progress of a Project's Glossary Map pass. The pass runs in the request that
// started it; a polling UI reads the same state from a different request through this single tracker
// (it is registered as a singleton). It is a live UI readout, not durable state: a restart forgets it.
public interface IGlossaryScanProgressTracker
{
    // The pass begins over a Chain of this many links.
    void Start(long projectId, int total);

    // A batch finished: this many links have been scanned so far.
    void Advance(long projectId, int scanned);

    // The pass is over, whether it finished the Chain, stopped at a cancel or gave up on a link.
    void Complete(long projectId);

    // Null while no pass for this Project has been seen.
    GlossaryScanProgressDto? Get(long projectId);
}
