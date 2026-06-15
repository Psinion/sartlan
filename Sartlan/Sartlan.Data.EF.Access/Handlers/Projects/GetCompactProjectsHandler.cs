using Microsoft.EntityFrameworkCore;
using Sartlan.Application.Data.DbAccesses;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Modules.Projects.Queries;
using Sartlan.Application.Modules.Projects.Queries.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Application.QueryObjects.Projects;

namespace Sartlan.Data.EF.Access.Handlers.Projects;

public class GetCompactProjectsHandler : IGetCompactProjectsHandler
{
    private readonly IProjectsDbAccess projectsDbAccess;
    
    public GetCompactProjectsHandler(IProjectsDbAccess projectsDbAccess)
    {
        this.projectsDbAccess = projectsDbAccess;
    }
    
    public async Task<OperationResult<List<ProjectCompactDto>>> Handle(GetCompactProjectsQuery request, CancellationToken cancellationToken = default)
    {
        var projects = await projectsDbAccess.GetProjects()
            .OrderByDescending(x => x.UpdatedAt ?? x.CreatedAt)
            .MapProjectToCompactDto()
            .ToListAsync(cancellationToken);
        
        return projects;
    }
}