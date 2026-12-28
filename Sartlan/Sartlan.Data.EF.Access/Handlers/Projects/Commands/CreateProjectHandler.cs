using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Mappings.Projects;
using Sartlan.Application.Modules.Projects.Commands;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Entities.Projects;
using Sartlan.Domain.Enums;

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
            Kind = request.Kind,
        };

        // A Game Text Project's languages ride in at creation; blank Source Language is the default
        // the shipped faraway adapter files its texts under. They also live in the settings, but the
        // duplicate collapsing keys on them and never re-keys, so creation is the right moment.
        if (project.Kind == ProjectKind.GameText)
        {
            project.SourceLanguage = string.IsNullOrWhiteSpace(request.SourceLanguage)
                ? "en"
                : request.SourceLanguage.Trim();
            project.ReferenceLanguage = string.IsNullOrWhiteSpace(request.ReferenceLanguage)
                ? null
                : request.ReferenceLanguage.Trim();
        }

        var newProject = await projectsRepository.CreateAsync(project, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return newProject.ToDto();
    }
}