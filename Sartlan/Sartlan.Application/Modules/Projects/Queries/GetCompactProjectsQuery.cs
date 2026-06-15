using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Queries;

public record GetCompactProjectsQuery : IQuery<OperationResult<List<ProjectCompactDto>>>
{
}