using System.Collections.Concurrent;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Modules.Projects;

namespace Sartlan.View.Services;

// The single in-memory progress readout every Synopsis Pass writes and the polling UI reads — the
// same shape as the Glossary scan tracker: a singleton, forgotten on restart.
public sealed class SynopsisProgressTracker : ISynopsisProgressTracker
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

    public SynopsisProgressDto? Get(long projectId)
        => states.TryGetValue(projectId, out var state)
            ? new SynopsisProgressDto
            {
                Scanned = state.Scanned,
                Total = state.Total,
                Running = state.Running,
            }
            : null;
}
