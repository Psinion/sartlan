using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Modules.Projects;
using Sartlan.Application.Modules.Projects.Queries;
using Sartlan.Application.Modules.Projects.Queries.Handlers;
using Sartlan.Application.OperationResults;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Queries;

// Reads the live progress of a running Glossary Map pass from the shared tracker — no database is
// touched. Before any pass has run for the Project it answers a quiet zero, not an error.
public class GetGlossaryScanProgressHandler : IGetGlossaryScanProgressHandler
{
    private readonly IGlossaryScanProgressTracker tracker;

    public GetGlossaryScanProgressHandler(IGlossaryScanProgressTracker tracker)
    {
        this.tracker = tracker;
    }

    public Task<OperationResult<GlossaryScanProgressDto>> Handle(
        GetGlossaryScanProgressQuery request,
        CancellationToken cancellationToken = default)
    {
        GlossaryScanProgressDto progress = tracker.Get(request.ProjectId) ?? new GlossaryScanProgressDto();

        return Task.FromResult<OperationResult<GlossaryScanProgressDto>>(progress);
    }
}
