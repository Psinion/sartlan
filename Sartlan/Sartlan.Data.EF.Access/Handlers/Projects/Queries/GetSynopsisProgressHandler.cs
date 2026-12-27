using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Modules.Projects;
using Sartlan.Application.Modules.Projects.Queries;
using Sartlan.Application.Modules.Projects.Queries.Handlers;
using Sartlan.Application.OperationResults;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Queries;

// Reads the live progress of a running Synopsis Pass from the shared tracker — no database is
// touched. Before any pass has run for the Project it answers a quiet zero, not an error.
public class GetSynopsisProgressHandler : IGetSynopsisProgressHandler
{
    private readonly ISynopsisProgressTracker tracker;

    public GetSynopsisProgressHandler(ISynopsisProgressTracker tracker)
    {
        this.tracker = tracker;
    }

    public Task<OperationResult<SynopsisProgressDto>> Handle(
        GetSynopsisProgressQuery request,
        CancellationToken cancellationToken = default)
    {
        SynopsisProgressDto progress = tracker.Get(request.ProjectId) ?? new SynopsisProgressDto();

        return Task.FromResult<OperationResult<SynopsisProgressDto>>(progress);
    }
}
