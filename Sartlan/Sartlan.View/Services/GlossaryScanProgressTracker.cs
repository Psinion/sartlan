using System.Collections.Concurrent;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Modules.Projects;

namespace Sartlan.View.Services;

// The single in-memory progress readout every Glossary Map pass writes and the polling UI reads.
// Registered as a singleton so the request that runs a pass and the request answering a progress GET
// see the same state. Nothing here survives a restart — a finished or abandoned pass is simply gone.
public sealed class GlossaryScanProgressTracker : IGlossaryScanProgressTracker
{
    private sealed record State(int Scanned, int Total, bool Running);

    private readonly ConcurrentDictionary<long, State> states = new();

    public void Start(long projectId, int total)
        => states[projectId] = new State(0, Math.Max(0, total), true);

    public void Advance(long projectId, int scanned)
        => states.AddOrUpdate(
            projectId,
            _ => new State(scanned, scanned, true),
            (_, state) => state with { Scanned = Math.Min(scanned, state.Total) });

    public void Complete(long projectId)
        => states.AddOrUpdate(
            projectId,
            _ => new State(0, 0, false),
            (_, state) => state with { Running = false });

    public GlossaryScanProgressDto? Get(long projectId)
        => states.TryGetValue(projectId, out var state)
            ? new GlossaryScanProgressDto
            {
                Scanned = state.Scanned,
                Total = state.Total,
                Running = state.Running,
            }
            : null;
}
