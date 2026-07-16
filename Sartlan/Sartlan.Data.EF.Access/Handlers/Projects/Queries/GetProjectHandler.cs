using Microsoft.EntityFrameworkCore;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Mappings.Projects;
using Sartlan.Application.Modules.Projects.Queries;
using Sartlan.Application.Modules.Projects.Queries.Handlers;
using Sartlan.Application.OperationResults;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Queries;

public class GetProjectHandler : IGetProjectHandler
{
    private readonly IProjectsRepository projectsRepository;
    
    public GetProjectHandler(IProjectsRepository projectsRepository)
    {
        this.projectsRepository = projectsRepository;
    }
    
    public async Task<OperationResult<ProjectDto>> Handle(GetProjectQuery request, CancellationToken cancellationToken = default)
    {
        var project = await projectsRepository.GetProjectsReadonly()
            .FirstOrDefaultAsync(x => x.Id == request.ProjectId, cancellationToken);
        
        if (project == null)
        {
            return OperationError.NotFound("Not found");
        }

        return project.ToDto();
    }
}