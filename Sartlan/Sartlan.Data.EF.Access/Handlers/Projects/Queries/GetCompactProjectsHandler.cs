using Microsoft.EntityFrameworkCore;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Modules.Projects.Queries;
using Sartlan.Application.Modules.Projects.Queries.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Application.QueryObjects.Projects;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Queries;

public class GetCompactProjectsHandler : IGetCompactProjectsHandler
{
    private readonly IProjectsRepository projectsRepository;
    
    public GetCompactProjectsHandler(IProjectsRepository projectsRepository)
    {
        this.projectsRepository = projectsRepository;
    }
    
    public async Task<OperationResult<List<ProjectCompactDto>>> Handle(GetCompactProjectsQuery request, CancellationToken cancellationToken = default)
    {
        var projects = await projectsRepository.GetProjectsReadonly()
            .OrderByDescending(x => x.UpdatedAt ?? x.CreatedAt)
            .MapProjectToCompactDto()
            .ToListAsync(cancellationToken);
        
        return projects;
    }
}