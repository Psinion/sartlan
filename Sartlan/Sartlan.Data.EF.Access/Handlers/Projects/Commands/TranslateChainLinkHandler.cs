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
using Sartlan.Domain.Entities.Projects;
using Sartlan.Domain.Enums;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Commands;

// Translates one chain link with the current provider and stores the result, so the model
// server is only ever reached from the backend.
public class TranslateChainLinkHandler : ITranslateChainLinkHandler
{
    private readonly IUnitOfWork unitOfWork;
    private readonly IChainLinksRepository chainLinksRepository;
    private readonly IProjectsRepository projectsRepository;
    private readonly IProvidersRepository providersRepository;
    private readonly ILLMClientFactory llmClientFactory;

    public TranslateChainLinkHandler(
        IUnitOfWork unitOfWork,
        IChainLinksRepository chainLinksRepository,
        IProjectsRepository projectsRepository,
        IProvidersRepository providersRepository,
        ILLMClientFactory llmClientFactory)
    {
        this.unitOfWork = unitOfWork;
        this.chainLinksRepository = chainLinksRepository;
        this.projectsRepository = projectsRepository;
        this.providersRepository = providersRepository;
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

        // Persisted before the request: a link left in Translating tells the UI that a
        // translation was interrupted rather than never started.
        MarkAs(chainLink, ChainLinkStatus.Translating);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var startedAt = DateTime.UtcNow;

        var completion = await client.Value!.CompleteAsync(
            new LlmCompletionRequest(
                provider.Type,
                provider.ApiUrl,
                provider.Model,
                TranslationPrompt.Build(project, predecessor, sourceText, provider.ContextTailBudgetChars),
                provider.Parameters),
            cancellationToken);

        if (!completion.IsSuccess)
        {
            MarkAs(chainLink, ChainLinkStatus.Error);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            return new OperationResult<ChainLinkDto>(completion.Error);
        }

        var translation = CleanTranslation(completion.Value!.Text);

        var verdict = TranslationChecks.Verify(
            Subject(project, sourceText, translation, predecessor, completion.Value!.FinishReason),
            switchedOff);

        // One Repair Pass: the checks say in words what is wrong, and the model gets one more try at
        // it. A finding the model cannot fix by answering again — a cut-off answer — is not repeated.
        if (verdict.NeedsRepair)
        {
            var repair = await client.Value!.CompleteAsync(
                new LlmCompletionRequest(
                    provider.Type,
                    provider.ApiUrl,
                    provider.Model,
                    RepairMessages(project, predecessor, sourceText, provider.ContextTailBudgetChars, verdict),
                    // Only Thinking is changed: the second answer is asked for plainly, while the token
                    // ceiling stays whatever the Provider set.
                    provider.Parameters with { Thinking = false }),
                cancellationToken);

            // A failed Repair Pass keeps the first Translation rather than losing both.
            if (repair.IsSuccess)
            {
                translation = CleanTranslation(repair.Value!.Text);

                verdict = TranslationChecks.Verify(
                    Subject(project, sourceText, translation, predecessor, repair.Value!.FinishReason),
                    switchedOff);
            }
        }

        chainLink.Translate = translation;
        chainLink.Verdict = verdict.IsEmpty ? null : verdict.ToJson();
        chainLink.IsReviewed = false;
        chainLink.Status = ChainLinkStatus.Completed;
        chainLink.Duration = (long)(DateTime.UtcNow - startedAt).TotalMilliseconds;
        chainLink.UpdatedAt = DateTime.UtcNow;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return chainLink.ToDto();
    }

    private static TranslationSubject Subject(
        Project project,
        string sourceText,
        string translation,
        ChainLink? predecessor,
        string? finishReason)
        => new(
            sourceText,
            translation,
            predecessor?.Translate,
            finishReason,
            GlossaryText.Read(project.Glossary));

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

    // Reasoning models emit their chain of thought before the answer; everything up to the
    // last channel marker is not part of the translation.
    private static string CleanTranslation(string text)
    {
        var markerIndex = text.LastIndexOf("<channel|>", StringComparison.Ordinal);

        return markerIndex < 0
            ? text.Trim()
            : text[(markerIndex + "<channel|>".Length)..].Trim();
    }

    private static void MarkAs(ChainLink chainLink, ChainLinkStatus status)
    {
        chainLink.Status = status;
        chainLink.UpdatedAt = DateTime.UtcNow;
    }
}
