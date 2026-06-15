using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Queries.Handlers;

public interface IGetProjectHandler : IQueryHandler<GetProjectQuery, OperationResult<ProjectDto>>
{
}