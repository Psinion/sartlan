using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.GameText;
using Sartlan.Application.Modules.Projects.Queries;
using Sartlan.Application.Modules.Projects.Queries.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Entities.Projects;
using Sartlan.Domain.Enums;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Queries;

// The whole Game Text table written back to the game (ADR 0017). Export answers entries, in the
// reading order the import established; the format adapter puts them back into the game's own file
// order. Nothing is written that the table does not actually hold, and a line whose Translation is
// missing or suspiciously equal to its Source Text is reported as a candidate — a signal for the
// person, never a verdict, because a name may legitimately come back unchanged.
public class GametextExportHandler : IGametextExportHandler
{
    private readonly IProjectsRepository projectsRepository;
    private readonly ITextEntriesRepository textEntriesRepository;

    public GametextExportHandler(
        IProjectsRepository projectsRepository,
        ITextEntriesRepository textEntriesRepository)
    {
        this.projectsRepository = projectsRepository;
        this.textEntriesRepository = textEntriesRepository;
    }

    public async Task<OperationResult<GametextExportResultDto>> Handle(
        GametextExportQuery request,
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

        if (!GametextFormats.Supports(request.Format))
        {
            return OperationError.Failure("unknown_format", $"Неизвестный формат '{request.Format}'");
        }

        var entries = await textEntriesRepository.GetAllByProjectAsync(project.Id, cancellationToken);

        var result = new GametextExportResultDto();

        foreach (var entry in entries)
        {
            result.Entries.Add(new GametextEntryDto
            {
                ExternalId = entry.ExternalId,
                GroupLabel = entry.GroupLabel,
                Speaker = entry.Speaker,
                Sources = GametextSources.Read(entry.Sources),
                Translation = entry.Translation
            });

            if (IsCandidate(project, entry))
            {
                result.Candidates.Add(entry.ExternalId);
            }
        }

        return result;
    }

    private static bool IsCandidate(Project project, TextEntry entry)
    {
        if (string.IsNullOrWhiteSpace(entry.Translation))
        {
            return true;
        }

        var source = GametextSources.Of(GametextSources.Read(entry.Sources), project.SourceLanguage);

        return source is not null
               && string.Equals(entry.Translation.Trim(), source.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
