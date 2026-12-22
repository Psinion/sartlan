using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Mappings.Projects;
using Sartlan.Application.Modules.Projects.Commands;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Enums;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Commands;

// Stopping writes the decision; interrupting the request that is in flight is the caller's doing,
// because only the View holds the worker's cancellation. The link being translated goes back to
// Pending the way any interrupted translation does — the Run stores no failure for it.
public class StopTranslationRunHandler : IStopTranslationRunHandler
{
    private readonly IUnitOfWork unitOfWork;
    private readonly ITranslationRunsRepository translationRunsRepository;

    public StopTranslationRunHandler(
        IUnitOfWork unitOfWork,
        ITranslationRunsRepository translationRunsRepository)
    {
        this.unitOfWork = unitOfWork;
        this.translationRunsRepository = translationRunsRepository;
    }

    public async Task<OperationResult<TranslationRunDto>> Handle(
        StopTranslationRunCommand request,
        CancellationToken cancellationToken = default)
    {
        var run = await translationRunsRepository.GetRunningRunAsync(request.ProjectId, cancellationToken);

        if (run == null)
        {
            return OperationError.NotFound("not_found", "У проекта нет идущего перевода цепочки");
        }

        run.Status = TranslationRunStatus.Stopped;
        run.UpdatedAt = DateTime.UtcNow;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return run.ToDto();
    }
}
