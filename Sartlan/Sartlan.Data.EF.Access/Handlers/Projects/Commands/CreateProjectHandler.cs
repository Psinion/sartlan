using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Mappings.Projects;
using Sartlan.Application.Modules.Projects.Commands;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Commands;

public class CreateProjectHandler : ICreateProjectHandler
{
    private readonly IUnitOfWork unitOfWork;
    private readonly IProjectsRepository projectsRepository;
    
    public CreateProjectHandler(IUnitOfWork unitOfWork, IProjectsRepository projectsRepository)
    {
        this.unitOfWork = unitOfWork;
        this.projectsRepository = projectsRepository;
    }

    public async Task<OperationResult<ProjectDto>> Handle(CreateProjectCommand request, CancellationToken cancellationToken = default)
    {
        var project = new Project()
        {
            Title = request.Title,
            CreatedAt = DateTime.UtcNow
        };

        var newProject = await projectsRepository.CreateAsync(project, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return newProject.ToDto();
    }
}