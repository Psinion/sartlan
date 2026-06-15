using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Queries;

public record GetProjectQuery : IQuery<OperationResult<ProjectDto>>
{
    public int ProjectId { get; init; }
    
    public GetProjectQuery(int projectId)
    {
        ProjectId = projectId;
    }
}