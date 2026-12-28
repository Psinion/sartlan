using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.Data.Repositories.Translationese;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.GameText;
using Sartlan.Application.Glossary;
using Sartlan.Application.Mappings.Projects;
using Sartlan.Application.Mappings.Translationese;
using Sartlan.Application.Modules.Projects.Commands;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Application.Validation;
using Sartlan.Domain.Entities.Projects;
using Sartlan.Domain.Enums;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Commands;

// A hand edit over one game line. Only the Translation and the Speaker are the person's to change:
// the Source Text is the game's own words and Export matches on it. The edit runs the checks again
// like any model answer, and it detaches the entry from its duplicate group — a hand Translation
// belongs to its line alone, and filling duplicates from a model answer must never overwrite it.
public class UpdateTextEntryHandler : IUpdateTextEntryHandler
{
    private readonly IUnitOfWork unitOfWork;
    private readonly ITextEntriesRepository textEntriesRepository;
    private readonly IProjectsRepository projectsRepository;
    private readonly ITranslationeseRepository translationeseRepository;

    public UpdateTextEntryHandler(
        IUnitOfWork unitOfWork,
        ITextEntriesRepository textEntriesRepository,
        IProjectsRepository projectsRepository,
        ITranslationeseRepository translationeseRepository)
    {
        this.unitOfWork = unitOfWork;
        this.textEntriesRepository = textEntriesRepository;
        this.projectsRepository = projectsRepository;
        this.translationeseRepository = translationeseRepository;
    }

    public async Task<OperationResult<TextEntryDto>> Handle(
        UpdateTextEntryCommand request,
        CancellationToken cancellationToken = default)
    {
        var entry = await textEntriesRepository.GetTextEntryAsync(request.EntryId, cancellationToken);

        if (entry == null)
        {
            return OperationError.NotFound();
        }

        var project = await projectsRepository.GetProject(entry.ProjectId, cancellationToken);

        if (project == null)
        {
            return OperationError.NotFound("not_found", "Not found such project");
        }

        if (request.Translation != null && request.Translation != entry.Translation)
        {
            // The first hand edit over a Model's answer keeps that answer, the same pair draft →
            // edit the Watchlist is mined from on a ChainLink.
            if (entry.DraftTranslation is null && !string.IsNullOrWhiteSpace(entry.Translation))
            {
                entry.DraftTranslation = entry.Translation;
            }

            entry.Translation = request.Translation;
            entry.Status = string.IsNullOrWhiteSpace(entry.Translation)
                ? TextEntryStatus.Pending
                : TextEntryStatus.Completed;
            entry.Duration = string.IsNullOrWhiteSpace(entry.Translation) ? null : entry.Duration;
            entry.IsReviewed = false;
            // A hand-edited Translation is new words nobody has read against the original (ADR 0019).
            entry.ReferenceChecked = false;
            entry.Verdict = await VerdictOfEdited(project, entry, cancellationToken);
            // Detached: the copy now answers for itself, and no fill from any representative will
            // touch it again.
            entry.DuplicateOfId = null;
        }

        if (request.Speaker != null)
        {
            entry.Speaker = string.IsNullOrWhiteSpace(request.Speaker) ? null : request.Speaker;
        }

        // The Dismissed Verdict of one entry, the same move the ChainLinks endpoints offer.
        if (request.Reviewed.HasValue)
        {
            entry.IsReviewed = request.Reviewed.Value;
        }

        entry.UpdatedAt = DateTime.UtcNow;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return entry.ToDto();
    }

    // The checks run over a hand edit exactly as over a model answer: against the Source Language
    // text, with the Translation of the entry before it as the context.
    private async Task<string?> VerdictOfEdited(Project project, TextEntry entry, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(entry.Translation))
        {
            return null;
        }

        var before = await textEntriesRepository.GetCompletedBeforeAsync(
            project.Id, entry.OrderIndex, 1, cancellationToken);

        var watchlist = (await translationeseRepository.GetEnabledAsync(
                TranslationeseWatchlist.TargetLanguage, cancellationToken))
            .Select(item => item.ToConstruction())
            .ToList();

        var verdict = TranslationChecks.Verify(
            new TranslationSubject(
                GametextSources.Of(GametextSources.Read(entry.Sources), project.SourceLanguage) ?? string.Empty,
                entry.Translation,
                before.FirstOrDefault()?.Translation,
                null,
                GlossaryText.Read(project.Glossary),
                watchlist),
            SwitchedOffChecks.Read(project.SwitchedOffChecks));

        return verdict.IsEmpty ? null : verdict.ToJson();
    }
}
