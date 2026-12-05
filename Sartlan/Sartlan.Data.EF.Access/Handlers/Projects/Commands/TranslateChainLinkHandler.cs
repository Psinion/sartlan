using Sartlan.Application.Data.Providers;
using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.Data.Repositories.Providers;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Mappings.Projects;
using Sartlan.Application.Modules.Projects.Commands;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Entities.Projects;
using Sartlan.Domain.Enums;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Commands;

// Translates one chain link with the current provider and stores the result, so the model
// server is only ever reached from the backend.
public class TranslateChainLinkHandler : ITranslateChainLinkHandler
{
    // Sampling inherited from the frontend implementation of the same flow.
    private const int MaxTokens = 32000;
    private const int MaxContextLength = 12288;
    private const double Temperature = 0.7;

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
                BuildMessages(project, chainLink.Original),
                MaxTokens,
                MaxContextLength,
                Temperature),
            cancellationToken);

        if (!completion.IsSuccess)
        {
            MarkAs(chainLink, ChainLinkStatus.Error);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            return new OperationResult<ChainLinkDto>(completion.Error);
        }

        chainLink.Translate = CleanTranslation(completion.Value!.Text);
        chainLink.Status = ChainLinkStatus.Completed;
        chainLink.Duration = (long)(DateTime.UtcNow - startedAt).TotalMilliseconds;
        chainLink.UpdatedAt = DateTime.UtcNow;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return chainLink.ToDto();
    }

    private static IReadOnlyList<LlmMessage> BuildMessages(Project project, string original)
    {
        var messages = new List<LlmMessage>();

        if (!string.IsNullOrWhiteSpace(project.SystemPrompt))
        {
            messages.Add(new LlmMessage("system", project.SystemPrompt));
        }

        if (!string.IsNullOrWhiteSpace(project.Glossary))
        {
            messages.Add(new LlmMessage("system", project.Glossary));
        }

        messages.Add(new LlmMessage("user", original));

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
