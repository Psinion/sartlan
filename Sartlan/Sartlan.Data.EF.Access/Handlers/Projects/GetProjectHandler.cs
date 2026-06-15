using Microsoft.EntityFrameworkCore;
using Sartlan.Application.Data.DbAccesses;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Mappings.Projects;
using Sartlan.Application.Modules.Projects.Queries;
using Sartlan.Application.Modules.Projects.Queries.Handlers;
using Sartlan.Application.OperationResults;

namespace Sartlan.Data.EF.Access.Handlers.Projects;

public class GetProjectHandler : IGetProjectHandler
{
    private readonly IProjectsDbAccess projectsDbAccess;
    
    public GetProjectHandler(IProjectsDbAccess projectsDbAccess)
    {
        this.projectsDbAccess = projectsDbAccess;
    }
    
    public async Task<OperationResult<ProjectDto>> Handle(GetProjectQuery request, CancellationToken cancellationToken = default)
    {
        var project = await projectsDbAccess.GetProjects()
            .FirstOrDefaultAsync(x => x.Id == request.ProjectId, cancellationToken);
        
        if (project == null)
        {
            return OperationError.NotFound("Not found");
        }

        return project.ToDto();
    }
}