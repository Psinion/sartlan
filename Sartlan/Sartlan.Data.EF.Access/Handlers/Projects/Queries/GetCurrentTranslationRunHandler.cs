using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Mappings.Projects;
using Sartlan.Application.Modules.Projects.Queries;
using Sartlan.Application.Modules.Projects.Queries.Handlers;
using Sartlan.Application.OperationResults;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Queries;

// The newest Run of the Project, Running or not: a page that opens while a Run is going learns the
// same way a page that started it does.
public class GetCurrentTranslationRunHandler : IGetCurrentTranslationRunHandler
{
    private readonly ITranslationRunsRepository translationRunsRepository;

    public GetCurrentTranslationRunHandler(ITranslationRunsRepository translationRunsRepository)
    {
        this.translationRunsRepository = translationRunsRepository;
    }

    public async Task<OperationResult<TranslationRunDto>> Handle(
        GetCurrentTranslationRunQuery request,
        CancellationToken cancellationToken = default)
    {
        var run = await translationRunsRepository.GetLatestRunAsync(request.ProjectId, cancellationToken);

        if (run == null)
        {
            return OperationError.NotFound("not_found", "У проекта ещё не было Translation Run");
        }

        return run.ToDto();
    }
}
