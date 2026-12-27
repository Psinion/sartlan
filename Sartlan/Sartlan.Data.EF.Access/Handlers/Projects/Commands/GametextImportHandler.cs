using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.GameText;
using Sartlan.Application.Mappings.Projects;
using Sartlan.Application.Modules.Projects.Commands;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Entities.Projects;
using Sartlan.Domain.Enums;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Commands;

// A game's keyed lines arriving in Sartlan (ADR 0017). The format adapter decides reading order and
// labels; this handler only merges by ExternalId: a line the game still has keeps everything the
// person made for it, a re-extracted line whose Source Text changed is kept but reported as stale,
// and fresh lines enter the table Pending. Duplicate groups are (re)assigned over the whole table:
// a fresh copy of a line translated last week is filled at import, not at the next pass.
public class GametextImportHandler : IGametextImportHandler
{
    // OrderIndex arrives in whole numbers with a gap, so a line inserted between two imported ones
    // by hand still has room.
    private const int OrderGap = 10;

    private readonly IUnitOfWork unitOfWork;
    private readonly IProjectsRepository projectsRepository;
    private readonly ITextEntriesRepository textEntriesRepository;

    public GametextImportHandler(
        IUnitOfWork unitOfWork,
        IProjectsRepository projectsRepository,
        ITextEntriesRepository textEntriesRepository)
    {
        this.unitOfWork = unitOfWork;
        this.projectsRepository = projectsRepository;
        this.textEntriesRepository = textEntriesRepository;
    }

    public async Task<OperationResult<GametextImportResultDto>> Handle(
        GametextImportCommand request,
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

        List<GametextEntryDto> incoming;

        try
        {
            incoming = GametextFormats.Read(request.Format, request.FileJson);
        }
        catch (ArgumentException)
        {
            return OperationError.Failure("unknown_format", $"Неизвестный формат '{request.Format}'");
        }
        catch (System.Text.Json.JsonException)
        {
            return OperationError.Failure("bad_file", "Файл не читается как строки игры");
        }

        if (incoming.Count == 0)
        {
            return OperationError.Failure("empty_file", "В файле нет ни одной строки");
        }

        var stored = await textEntriesRepository.GetAllByProjectAsync(project.Id, cancellationToken);
        var byExternalId = stored.ToDictionary(entry => entry.ExternalId, StringComparer.Ordinal);

        var result = new GametextImportResultDto();

        for (var at = 0; at < incoming.Count; at += 1)
        {
            var line = incoming[at];
            var sources = GametextSources.Write(line.Sources);
            var orderIndex = (at + 1) * OrderGap;

            if (byExternalId.TryGetValue(line.ExternalId, out var existing))
            {
                var changedSource = existing.Sources != sources;

                existing.Sources = sources;
                existing.Speaker = line.Speaker;
                existing.GroupLabel = line.GroupLabel;
                existing.OrderIndex = orderIndex;
                existing.UpdatedAt = DateTime.UtcNow;

                // Re-extract moved the words under a finished Translation: the Translation stays,
                // the person hears about it and decides. Silently retranslating or discarding are
                // both the wrong answer.
                if (changedSource && existing.Status == TextEntryStatus.Completed)
                {
                    existing.IsReviewed = false;
                    result.Stale += 1;
                }

                textEntriesRepository.Update(existing);
                result.Updated += 1;
                continue;
            }

            await textEntriesRepository.CreateAsync(new TextEntry
            {
                ProjectId = project.Id,
                ExternalId = line.ExternalId,
                GroupLabel = line.GroupLabel,
                Speaker = line.Speaker,
                OrderIndex = orderIndex,
                Sources = sources,
                // A format that carries an existing Translation (a half-done table coming back)
                // arrives Completed right away: the person already made those words.
                Translation = line.Translation,
                Status = string.IsNullOrWhiteSpace(line.Translation) ? TextEntryStatus.Pending : TextEntryStatus.Completed,
                CreatedAt = DateTime.UtcNow
            }, cancellationToken);

            result.Added += 1;
        }

        // Duplicates are assigned after the insert, so the fresh rows have ids to point at. The
        // entities are tracked from the load: Assign and Fill changed them in place, and the save
        // below writes every one of those changes.
        var all = await textEntriesRepository.GetAllByProjectAsync(project.Id, cancellationToken);
        var dedup = GametextDedup.Assign(all, project.SourceLanguage, project.ReferenceLanguage);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        result.Duplicates = dedup.Collapsed;

        return result;
    }
}
