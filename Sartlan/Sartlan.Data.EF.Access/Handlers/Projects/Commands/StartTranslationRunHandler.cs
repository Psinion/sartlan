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

// Starting a Run only writes the intent: the server's worker picks the Running row up and drives
// the Chain link by link. A Project has one Run going at most, so a second start is refused —
// two drivers over one Chain would race over the same links.
public class StartTranslationRunHandler : IStartTranslationRunHandler
{
    private readonly IUnitOfWork unitOfWork;
    private readonly IProjectsRepository projectsRepository;
    private readonly ITranslationRunsRepository translationRunsRepository;

    public StartTranslationRunHandler(
        IUnitOfWork unitOfWork,
        IProjectsRepository projectsRepository,
        ITranslationRunsRepository translationRunsRepository)
    {
        this.unitOfWork = unitOfWork;
        this.projectsRepository = projectsRepository;
        this.translationRunsRepository = translationRunsRepository;
    }

    public async Task<OperationResult<TranslationRunDto>> Handle(
        StartTranslationRunCommand request,
        CancellationToken cancellationToken = default)
    {
        var project = await projectsRepository.GetProject(request.ProjectId, cancellationToken);

        if (project == null)
        {
            return OperationError.NotFound("not_found", "Not found such project");
        }

        var running = await translationRunsRepository.GetRunningRunAsync(request.ProjectId, cancellationToken);

        if (running != null)
        {
            return OperationError.Failure("run_active", "Перевод цепочки уже идёт");
        }

        // A Re-check Run reads Text Entries, and a Chain has none (ADR 0019).
        if (request.Kind == TranslationRunKind.Recheck && project.Kind != ProjectKind.GameText)
        {
            return OperationError.Failure(
                "recheck_not_gametext",
                "Перепроверка по оригиналу есть только у строк игры");
        }

        var run = new TranslationRun
        {
            ProjectId = request.ProjectId,
            Status = TranslationRunStatus.Running,
            Kind = request.Kind,
            CreatedAt = DateTime.UtcNow
        };

        await translationRunsRepository.CreateAsync(run, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return run.ToDto();
    }
}
