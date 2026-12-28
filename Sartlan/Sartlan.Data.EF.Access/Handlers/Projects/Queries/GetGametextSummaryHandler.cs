using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Modules.Projects.Queries;
using Sartlan.Application.Modules.Projects.Queries.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Enums;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Queries;

// The Game Text table counted at the table itself, not out of a loaded page: a Run moves hundreds
// of lines behind the reader, and the page only ever sees its own five hundred.
public class GetGametextSummaryHandler : IGetGametextSummaryHandler
{
    private readonly IProjectsRepository projectsRepository;
    private readonly ITextEntriesRepository textEntriesRepository;

    public GetGametextSummaryHandler(
        IProjectsRepository projectsRepository,
        ITextEntriesRepository textEntriesRepository)
    {
        this.projectsRepository = projectsRepository;
        this.textEntriesRepository = textEntriesRepository;
    }

    public async Task<OperationResult<GametextSummaryDto>> Handle(
        GetGametextSummaryQuery request,
        CancellationToken cancellationToken = default)
    {
        var project = await projectsRepository.GetProject(request.ProjectId, cancellationToken);

        if (project == null)
        {
            return OperationError.NotFound("not_found", "Not found such project");
        }

        if (project.Kind != ProjectKind.GameText)
        {
            return OperationError.Failure("not_gametext", "Этот проект — не набор строк игры");
        }

        var (total, translated, needsReview, recheckPending) =
            await textEntriesRepository.GetSummaryCountsAsync(request.ProjectId, cancellationToken);

        return new GametextSummaryDto
        {
            Total = total,
            Translated = translated,
            Untranslated = total - translated,
            NeedsReview = needsReview,
            RecheckPending = recheckPending
        };
    }
}
