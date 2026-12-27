using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Queries;

// How far the Synopsis Pass for this Project has got, for the settings UI to poll while it waits.
public record GetSynopsisProgressQuery : IQuery<OperationResult<SynopsisProgressDto>>
{
    public long ProjectId { get; init; }

    public GetSynopsisProgressQuery(long projectId)
    {
        ProjectId = projectId;
    }
}
