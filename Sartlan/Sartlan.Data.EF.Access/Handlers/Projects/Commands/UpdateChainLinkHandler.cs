using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.Data.Repositories.Translationese;
using Sartlan.Application.DTOs.Projects;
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

public class UpdateChainLinkHandler : IUpdateChainLinkHandler
{
    private readonly IUnitOfWork unitOfWork;
    private readonly IChainLinksRepository chainLinksRepository;
    private readonly IProjectsRepository projectsRepository;
    private readonly ITranslationeseRepository translationeseRepository;
    
    public UpdateChainLinkHandler(
        IUnitOfWork unitOfWork, 
        IChainLinksRepository chainLinksRepository,
        IProjectsRepository projectsRepository,
        ITranslationeseRepository translationeseRepository)
    {
        this.unitOfWork = unitOfWork;
        this.chainLinksRepository = chainLinksRepository;
        this.projectsRepository = projectsRepository;
        this.translationeseRepository = translationeseRepository;
    }

    public async Task<OperationResult<ChainLinkDto>> Handle(UpdateChainLinkCommand request, CancellationToken cancellationToken = default)
    {
        var chain = await chainLinksRepository.GetChainLinkAsync(request.Id, cancellationToken);

        if (chain == null)
        {
            return OperationError.NotFound();
        }
        
        // A hand-edited Translation is a Translation: it is checked again, and a Dismissed Verdict
        // stops covering it because it no longer describes what is on the page.
        var translationChanged = request.Translate != chain.Translate;

        // The first hand edit over a Model's answer keeps that answer: once a person rewords a link,
        // the pair draft → edit is the only evidence of what the Model habitually gets wrong, and
        // without it the difference is lost forever. A re-translation overwrites both.
        if (translationChanged && chain.DraftTranslation is null && !string.IsNullOrWhiteSpace(chain.Translate))
        {
            chain.DraftTranslation = chain.Translate;
        }

        chain.OrderIndex = request.OrderIndex;
        chain.Original = request.Original;
        chain.Translate = request.Translate;

        if (translationChanged)
        {
            // An edited link moves its own state: no Translation means it is waiting again, and a
            // Duration only exists for the Translation that produced it.
            chain.Status = string.IsNullOrWhiteSpace(chain.Translate)
                ? ChainLinkStatus.Pending
                : ChainLinkStatus.Completed;

            chain.Duration = string.IsNullOrWhiteSpace(chain.Translate) ? null : chain.Duration;
            chain.IsReviewed = false;
            chain.UpdatedAt = DateTime.UtcNow;
            chain.Verdict = await VerdictOfEdited(chain, cancellationToken);
        }
        
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return chain.ToDto();
    }

    // The finished translation of the link before this one is what the edited text has to agree
    // with, so the checks run over an edit exactly as they run over a model answer.
    private async Task<string?> VerdictOfEdited(ChainLink chain, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(chain.Translate))
        {
            return null;
        }

        var predecessor = await chainLinksRepository.GetPredecessorAsync(
            chain.ProjectId,
            chain.OrderIndex,
            cancellationToken);

        var project = await projectsRepository.GetProject(chain.ProjectId, cancellationToken);

        // A hand edit is checked against the same global Watchlist a model answer is.
        var watchlist = (await translationeseRepository.GetEnabledAsync(TranslationeseWatchlist.TargetLanguage, cancellationToken))
            .Select(entry => entry.ToConstruction())
            .ToList();

        var verdict = TranslationChecks.Verify(
            new TranslationSubject(
                chain.Original ?? string.Empty,
                chain.Translate,
                predecessor?.Translate,
                null,
                GlossaryText.Read(project?.Glossary),
                watchlist),
            SwitchedOffChecks.Read(project?.SwitchedOffChecks));

        return verdict.IsEmpty ? null : verdict.ToJson();
    }
}
