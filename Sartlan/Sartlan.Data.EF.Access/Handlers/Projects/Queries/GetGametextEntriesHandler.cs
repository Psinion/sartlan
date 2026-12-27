using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Mappings.Projects;
using Sartlan.Application.Modules.Projects.Queries;
using Sartlan.Application.Modules.Projects.Queries.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Enums;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Queries;

// One page of the Game Text table in reading order — the grid behind the SSE Edit-style view.
public class GetGametextEntriesHandler : IGetGametextEntriesHandler
{
    private readonly IProjectsRepository projectsRepository;
    private readonly ITextEntriesRepository textEntriesRepository;

    public GetGametextEntriesHandler(
        IProjectsRepository projectsRepository,
        ITextEntriesRepository textEntriesRepository)
    {
        this.projectsRepository = projectsRepository;
        this.textEntriesRepository = textEntriesRepository;
    }

    public async Task<OperationResult<TextEntryPageDto>> Handle(
        GetGametextEntriesQuery request,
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

        var (items, total) = await textEntriesRepository.GetPageAsync(
            request.ProjectId, request.Skip, request.Take, cancellationToken);

        return new TextEntryPageDto
        {
            Items = items.Select(entry => entry.ToDto()).ToList(),
            Total = total
        };
    }
}
