using Sartlan.Application.DTOs.Projects;

namespace Sartlan.Application.Modules.Projects;

// Shared, in-memory progress of a Project's Synopsis Pass, the same live readout the Glossary Map
// pass uses: the request running the pass writes it, a polling UI reads it, and a restart forgets it.
public interface ISynopsisProgressTracker
{
    // The pass begins over a Chain of this many links.
    void Start(long projectId, int total);

    // A batch finished: this many links have been read so far.
    void Advance(long projectId, int scanned);

    // The pass is over, whether it finished the Chain, stopped at a cancel or gave up on a batch.
    void Complete(long projectId);

    // Null while no pass for this Project has been seen.
    SynopsisProgressDto? Get(long projectId);
}
