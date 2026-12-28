using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Mappings.Projects;
using Sartlan.Application.Modules.Projects.Commands;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Application.Validation;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Commands;

public class UpdateProjectHandler : IUpdateProjectHandler
{
    private readonly IUnitOfWork unitOfWork;
    private readonly IProjectsRepository projectsRepository;
    
    public UpdateProjectHandler(IUnitOfWork unitOfWork, IProjectsRepository projectsRepository)
    {
        this.unitOfWork = unitOfWork;
        this.projectsRepository = projectsRepository;
    }

    public async Task<OperationResult<ProjectDto>> Handle(UpdateProjectCommand request, CancellationToken cancellationToken = default)
    {
        var project = await projectsRepository.GetProject(request.Id, cancellationToken);
        if (project == null)
        {
            return OperationError.NotFound("Project not found");
        }
        
        project.Title = request.Title;
        project.SystemPrompt = request.SystemPrompt;
        project.Glossary = request.Glossary;
        project.SwitchedOffChecks = SwitchedOffChecks.Write(request.SwitchedOffChecks);
        project.UsesEditingPass = request.UsesEditingPass;
        project.Synopsis = request.Synopsis;
        project.SynopsisPrompt = request.SynopsisPrompt;
        // The languages ride the settings form like every other field; a blank Source Language is
        // not a blank — it is the default the shipped adapter files its texts under.
        project.SourceLanguage = string.IsNullOrWhiteSpace(request.SourceLanguage)
            ? "en"
            : request.SourceLanguage.Trim();
        project.ReferenceLanguage = string.IsNullOrWhiteSpace(request.ReferenceLanguage)
            ? null
            : request.ReferenceLanguage.Trim();
        
        projectsRepository.Update(project);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return project.ToDto();
    }
}