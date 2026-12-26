using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Queries;

// How far the Glossary Map pass for this Project has got, for the settings UI to poll while it waits.
public record GetGlossaryScanProgressQuery : IQuery<OperationResult<GlossaryScanProgressDto>>
{
    public long ProjectId { get; init; }

    public GetGlossaryScanProgressQuery(long projectId)
    {
        ProjectId = projectId;
    }
}
