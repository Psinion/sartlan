using Sartlan.Application.Data.Providers;
using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.Data.Repositories.Providers;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Glossary;
using Sartlan.Application.Mappings.Projects;
using Sartlan.Application.Modules.Projects.Commands;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Application.Prompting;
using Sartlan.Application.Validation;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Commands;

// Rewrites one selected stretch of a ChainLink's Translation and offers the result back. It writes
// nothing: the answer is a Variant, and a person applies it as an ordinary hand edit if they want it.
public class RewriteChainLinkHandler : IRewriteChainLinkHandler
{
    // Past this the selection is not a stretch of a sentence any more. A whole link is re-translated,
    // not rewritten, and re-translating is a different command with a different cost.
    public const int MaxSelectionChars = 1500;

    private readonly IChainLinksRepository chainLinksRepository;
    private readonly IProjectsRepository projectsRepository;
    private readonly IProvidersRepository providersRepository;
    private readonly ILLMClientFactory llmClientFactory;

    public RewriteChainLinkHandler(
        IChainLinksRepository chainLinksRepository,
        IProjectsRepository projectsRepository,
        IProvidersRepository providersRepository,
        ILLMClientFactory llmClientFactory)
    {
        this.chainLinksRepository = chainLinksRepository;
        this.projectsRepository = projectsRepository;
        this.providersRepository = providersRepository;
        this.llmClientFactory = llmClientFactory;
    }

    public async Task<OperationResult<RewriteResultDto>> Handle(
        RewriteChainLinkCommand request,
        CancellationToken cancellationToken = default)
    {
        var chainLink = await chainLinksRepository.GetChainLinkAsync(request.ChainLinkId, cancellationToken);

        if (chainLink == null)
        {
            return OperationError.NotFound("not_found", "Not found such chain link");
        }

        var project = await projectsRepository.GetProject(chainLink.ProjectId, cancellationToken);

        if (project == null)
        {
            return OperationError.NotFound("not_found", "Not found such project");
        }

        var provider = await providersRepository.GetCurrentAsync(cancellationToken);

        if (provider == null || string.IsNullOrWhiteSpace(provider.ApiUrl))
        {
            return OperationError.Failure("no_provider", "Провайдер перевода не настроен");
        }

        var client = llmClientFactory.GetClient(provider.Type);

        if (!client.IsSuccess)
        {
            return new OperationResult<RewriteResultDto>(client.Error);
        }

        if (string.IsNullOrWhiteSpace(request.Selection))
        {
            return OperationError.Failure("empty_selection", "Не выделено ничего");
        }

        if (request.Selection.Length > MaxSelectionChars)
        {
            return OperationError.Failure(
                "selection_too_long",
                "Выделено слишком много: переделку просят для фрагмента, звено целиком переводят заново");
        }

        // The Translation the person is looking at, which may already carry an unsaved edit — asking
        // about text they cannot see would offer a fragment that does not fit their screen.
        var translation = string.IsNullOrWhiteSpace(request.Translation)
            ? chainLink.Translate
            : request.Translation;

        if (string.IsNullOrWhiteSpace(translation))
        {
            return OperationError.Failure("empty_translation", "У звена нет перевода");
        }

        var start = Locate(translation!, request.Selection, request.SelectionStart);

        if (start < 0)
        {
            return OperationError.Failure("selection_not_found", "Выделенного фрагмента нет в этом переводе");
        }

        var rewrite = new SelectionRewrite(
            translation!,
            start,
            request.Selection.Length,
            request.Direction,
            request.AlreadyTried);

        // The link before this one decides gender and address for the sentence being rewritten, so a
        // rewrite carries the same Context Tail a translation does.
        var predecessor = await chainLinksRepository.GetPredecessorAsync(
            chainLink.ProjectId,
            chainLink.OrderIndex,
            cancellationToken);

        // One request per Variant: «Ещё» is a person asking again, not the backend repeating itself.
        var answer = await client.Value!.CompleteAsync(
            new LlmCompletionRequest(
                provider.Type,
                provider.ApiUrl,
                provider.Model,
                RewritePrompt.Build(
                    project,
                    predecessor,
                    chainLink.Original ?? string.Empty,
                    rewrite,
                    provider.ContextTailBudgetChars),
                // Never Thinking: an answer that explains itself is not a fragment to put in its place.
                provider.Parameters with { Thinking = false })
            {
                Label = LlmCallLabels.Rewrite,
                ProjectId = project.Id
            },
            cancellationToken);

        if (!answer.IsSuccess)
        {
            return new OperationResult<RewriteResultDto>(answer.Error);
        }

        var fragment = ModelAnswer.Clean(answer.Value!.Text);

        if (string.IsNullOrWhiteSpace(fragment))
        {
            return OperationError.Failure("empty_fragment", "Модель вернула пустой фрагмент");
        }

        // The checks are run over the ChainLink as it would read with this Variant in it, so a person
        // sees what accepting it costs before accepting it. The Verdict of the link itself is left
        // alone: applying is a hand edit, which recomputes it.
        var verdict = TranslationChecks.Verify(
            new TranslationSubject(
                chainLink.Original ?? string.Empty,
                rewrite.ComposedWith(fragment),
                predecessor?.Translate,
                answer.Value!.FinishReason,
                GlossaryText.Read(project.Glossary)),
            SwitchedOffChecks.Read(project.SwitchedOffChecks));

        return new RewriteResultDto
        {
            Fragment = fragment,
            Verdict = verdict.ToDto()
        };
    }

    // Where the selection stands. The UI's own position is trusted when it matches, because the same
    // words can appear twice in one link and the person selected one of them.
    private static int Locate(string translation, string selection, int? hint)
    {
        if (hint is >= 0
            && hint + selection.Length <= translation.Length
            && string.CompareOrdinal(translation.Substring(hint.Value, selection.Length), selection) == 0)
        {
            return hint.Value;
        }

        return translation.IndexOf(selection, StringComparison.Ordinal);
    }
}
