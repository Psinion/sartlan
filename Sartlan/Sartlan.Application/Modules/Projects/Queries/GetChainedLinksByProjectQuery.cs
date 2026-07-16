using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Queries;

public record GetChainedLinksByProjectQuery : IQuery<OperationResult<List<ChainLinkDto>>>
{
    public int ProjectId { get; init; }
    
    public GetChainedLinksByProjectQuery(int projectId)
    {
        ProjectId = projectId;
    }
}