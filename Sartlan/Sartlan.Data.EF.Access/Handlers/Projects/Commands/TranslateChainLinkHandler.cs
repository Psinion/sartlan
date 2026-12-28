using Sartlan.Application.Data.Providers;
using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.Data.Repositories.Providers;
using Sartlan.Application.Data.Repositories.Translationese;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Glossary;
using Sartlan.Application.Mappings.Projects;
using Sartlan.Application.Mappings.Translationese;
using Sartlan.Application.Modules.Projects.Commands;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Application.OperationResults.Base;
using Sartlan.Application.Prompting;
using Sartlan.Application.Validation;
using Sartlan.Application.Validation.Checks;
using Sartlan.Domain.Entities.Projects;
using Sartlan.Domain.Enums;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Commands;

// Translates one chain link with the current provider and stores the result, so the model
// server is only ever reached from the backend.
public class TranslateChainLinkHandler : ITranslateChainLinkHandler
{
    // How often the very same request is sent when it never produced an answer.
    private const int Attempts = 3;

    private readonly IUnitOfWork unitOfWork;
    private readonly IChainLinksRepository chainLinksRepository;
    private readonly IProjectsRepository projectsRepository;
    private readonly IProvidersRepository providersRepository;
    private readonly ITranslationeseRepository translationeseRepository;
    private readonly ILLMClientFactory llmClientFactory;

    public TranslateChainLinkHandler(
        IUnitOfWork unitOfWork,
        IChainLinksRepository chainLinksRepository,
        IProjectsRepository projectsRepository,
        IProvidersRepository providersRepository,
        ITranslationeseRepository translationeseRepository,
        ILLMClientFactory llmClientFactory)
    {
        this.unitOfWork = unitOfWork;
        this.chainLinksRepository = chainLinksRepository;
        this.projectsRepository = projectsRepository;
        this.providersRepository = providersRepository;
        this.translationeseRepository = translationeseRepository;
        this.llmClientFactory = llmClientFactory;
    }

    public async Task<OperationResult<ChainLinkDto>> Handle(
        TranslateChainLinkCommand request,
        CancellationToken cancellationToken = default)
    {
        var chainLink = await chainLinksRepository.GetChainLinkAsync(request.ChainLinkId, cancellationToken);

        if (chainLink == null)
        {
            return OperationError.NotFound("not_found", "Not found such chain link");
        }

        if (string.IsNullOrWhiteSpace(chainLink.Original))
        {
            return OperationError.Failure("empty_source", "У звена нет исходного текста");
        }

        var sourceText = chainLink.Original;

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
            return new OperationResult<ChainLinkDto>(client.Error);
        }

        // One link back is enough: it is the only text the current one continues.
        var predecessor = await chainLinksRepository.GetPredecessorAsync(
            chainLink.ProjectId,
            chainLink.OrderIndex,
            cancellationToken);

        // What this Project does not want checked; read once and used for both Answers.
        var switchedOff = SwitchedOffChecks.Read(project.SwitchedOffChecks);

        // The global Watchlist, read once too: it belongs to no Project, but every check does.
        var watchlist = (await translationeseRepository.GetEnabledAsync(TranslationeseWatchlist.TargetLanguage, cancellationToken))
            .Select(entry => entry.ToConstruction())
            .ToList();

        // Persisted before the request: a link left in Translating tells the UI that a
        // translation was interrupted rather than never started.
        MarkAs(chainLink, ChainLinkStatus.Translating);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var startedAt = DateTime.UtcNow;

        // Built once: every Attempt sends a byte-identical request, so a repeated failure means the
        // model, not the wording, was the problem.
        var messages = TranslationPrompt.Build(project, predecessor, sourceText, provider.ContextTailBudgetChars);

        OperationResult<LlmCompletion> answer = default;

        for (var attempt = 1; ; attempt++)
        {
            answer = await client.Value!.CompleteAsync(
                new LlmCompletionRequest(
                    provider.Type,
                    provider.ApiUrl,
                    provider.Model,
                    messages,
                    provider.Parameters)
                {
                    Label = LlmCallLabels.ChainLink,
                    ProjectId = project.Id
                },
                cancellationToken);

            if (answer.IsSuccess)
            {
                break;
            }

            // A stopped run is not retried, and neither is a failure that repeating cannot cure.
            if (cancellationToken.IsCancellationRequested
                || attempt >= Attempts
                || !CompletionFailure.IsRetryable(answer.Error.Code))
            {
                return await GiveUp(chainLink, answer.Error);
            }
        }

        var translation = ModelAnswer.Clean(answer.Value!.Text);

        var verdict = TranslationChecks.Verify(
            Subject(project, sourceText, translation, predecessor, answer.Value!.FinishReason, watchlist),
            switchedOff);

        // One Repair Pass: the checks say in words what is wrong, and the model gets one more try at
        // it. A finding the model cannot fix by answering again — a cut-off answer — is not repeated.
        // A link whose Translation came out of this second pass is marked, because an answer the model
        // had to be told about twice belongs in Review even when the checks find nothing in it.
        var reattempted = false;

        if (verdict.NeedsRepair && !cancellationToken.IsCancellationRequested)
        {
            var repair = await client.Value!.CompleteAsync(
                new LlmCompletionRequest(
                    provider.Type,
                    provider.ApiUrl,
                    provider.Model,
                    RepairMessages(project, predecessor, sourceText, provider.ContextTailBudgetChars, verdict),
                    // Only Thinking is changed: the second answer is asked for plainly, while the token
                    // ceiling stays whatever the Provider set.
                    provider.Parameters with { Thinking = false })
                {
                    Label = LlmCallLabels.ChainRepair,
                    ProjectId = project.Id
                },
                cancellationToken);

            // A failed Repair Pass keeps the first Translation rather than losing both.
            if (repair.IsSuccess)
            {
                reattempted = true;

                translation = ModelAnswer.Clean(repair.Value!.Text);

                verdict = TranslationChecks.Verify(
                    Subject(project, sourceText, translation, predecessor, repair.Value!.FinishReason, watchlist),
                    switchedOff);
            }
        }

        // The Editing Pass: one blind request that rereads the Russian. A Project opts in, but the
        // trigger is the Translation itself — a Watched Construction the checks found. Text the
        // Watchlist is quiet about does not pay for a second request.
        var armedForEditing = verdict.Findings.Any(finding => finding.Code == TranslationeseCheck.FindingCode);

        if (project.UsesEditingPass && armedForEditing && !cancellationToken.IsCancellationRequested)
        {
            var edit = await client.Value!.CompleteAsync(
                new LlmCompletionRequest(
                    provider.Type,
                    provider.ApiUrl,
                    provider.Model,
                    EditingPrompt.Build(translation, PreviousTranslation(predecessor), EditorGlossary(project, translation)),
                    // Never Thinking: an editor that explains itself is not an editor.
                    provider.Parameters with { Thinking = false })
                {
                    Label = LlmCallLabels.ChainEditing,
                    ProjectId = project.Id
                },
                cancellationToken);

            if (edit.IsSuccess)
            {
                var edited = ModelAnswer.Clean(edit.Value!.Text);

                var verdictOfEdit = TranslationChecks.Verify(
                    Subject(project, sourceText, edited, predecessor, edit.Value!.FinishReason, watchlist),
                    switchedOff);

                // An edit the checks call wrong is thrown away, findings and all: the link keeps the
                // Translation it had and the Verdict that describes that Translation, because a
                // rewrite that broke a term must not be written into Review as if the model had.
                if (!verdictOfEdit.HasViolation)
                {
                    translation = edited;
                    verdict = verdictOfEdit;
                }
            }
        }

        // The run may have been stopped while the Repair Pass was running.
        if (cancellationToken.IsCancellationRequested)
        {
            return await GiveUp(chainLink, OperationError.Failure(CompletionFailure.Cancelled, "Перевод прерван"));
        }

        chainLink.Translate = translation;
        // The Model's own text, so the later hand edit can be measured against it; the Watchlist
        // grows out of exactly this difference.
        chainLink.DraftTranslation = translation;
        chainLink.Verdict = verdict.IsEmpty ? null : verdict.ToJson();
        chainLink.IsReviewed = false;
        chainLink.Reattempted = reattempted;
        chainLink.Status = ChainLinkStatus.Completed;
        chainLink.Duration = (long)(DateTime.UtcNow - startedAt).TotalMilliseconds;
        chainLink.UpdatedAt = DateTime.UtcNow;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return chainLink.ToDto();
    }

    // A run that gives up leaves the link Pending with the Translation it already had: the reason is
    // the error the caller reads as a toast, never a state stored on the link.
    private async Task<OperationResult<ChainLinkDto>> GiveUp(ChainLink chainLink, IOperationError error)
    {
        MarkAs(chainLink, ChainLinkStatus.Pending);

        // The caller's token is the one that was cancelled when a reader stopped the run, and this
        // write still has to land.
        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        return new OperationResult<ChainLinkDto>(error);
    }

    private static TranslationSubject Subject(
        Project project,
        string sourceText,
        string translation,
        ChainLink? predecessor,
        string? finishReason,
        IReadOnlyList<WatchedConstruction> watchlist)
        => new(
            sourceText,
            translation,
            predecessor?.Translate,
            finishReason,
            GlossaryText.Read(project.Glossary),
            watchlist);

    // The Editing Pass never sees the Source Text, so the terms it must not break are recognized by
    // their agreed renderings — the only form of them available in the text it is handed.
    private static string? EditorGlossary(Project project, string translation)
        => GlossaryText.Render(
            GlossaryFilter.ForTranslation(GlossaryText.Read(project.Glossary), translation));

    private static string? PreviousTranslation(ChainLink? predecessor)
        => string.IsNullOrWhiteSpace(predecessor?.Translate) ? null : predecessor!.Translate!.Trim();

    // The Repair Pass asks for the same Source Text again and says what was wrong with the answer.
    private static IReadOnlyList<LlmMessage> RepairMessages(
        Project project,
        ChainLink? predecessor,
        string sourceText,
        int contextTailBudgetChars,
        TranslationVerdict verdict)
    {
        var messages = TranslationPrompt
            .Build(project, predecessor, sourceText, contextTailBudgetChars)
            .ToList();

        var complaints = string.Join(" ", verdict.Complaints);

        messages.Add(new LlmMessage(
            "user",
            $"В предыдущем ответе найдено: {complaints} Переведи <source_text> заново, исправляя это, "
            + "и не добавляй пояснений."));

        return messages;
    }

    private static void MarkAs(ChainLink chainLink, ChainLinkStatus status)
    {
        chainLink.Status = status;
        chainLink.UpdatedAt = DateTime.UtcNow;
    }
}
