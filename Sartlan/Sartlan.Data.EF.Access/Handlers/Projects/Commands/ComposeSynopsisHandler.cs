using Sartlan.Application.Data.Providers;
using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.Data.Repositories.Providers;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Mappings.Projects;
using Sartlan.Application.Modules.Projects;
using Sartlan.Application.Modules.Projects.Commands;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Application.Prompting;
using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Commands;

// The card a person reads before deciding whether a book is worth translating: a model reads each
// batch of the Chain and leaves one dry note, then one reduce request follows the Project's own
// instruction and composes the card from the notes. The notes are thrown away; only the finished
// Synopsis is stored, and a person may edit it by hand afterwards.
public class ComposeSynopsisHandler : IComposeSynopsisHandler
{
    private readonly IUnitOfWork unitOfWork;
    private readonly IProjectsRepository projectsRepository;
    private readonly IProvidersRepository providersRepository;
    private readonly ILLMClientFactory llmClientFactory;
    private readonly ISynopsisProgressTracker progressTracker;

    public ComposeSynopsisHandler(
        IUnitOfWork unitOfWork,
        IProjectsRepository projectsRepository,
        IProvidersRepository providersRepository,
        ILLMClientFactory llmClientFactory,
        ISynopsisProgressTracker progressTracker)
    {
        this.unitOfWork = unitOfWork;
        this.projectsRepository = projectsRepository;
        this.providersRepository = providersRepository;
        this.llmClientFactory = llmClientFactory;
        this.progressTracker = progressTracker;
    }

    public async Task<OperationResult<ProjectDto>> Handle(
        ComposeSynopsisCommand request,
        CancellationToken cancellationToken = default)
    {
        var project = await projectsRepository.GetProjectWithChainLinks(request.ProjectId, cancellationToken);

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
            return new OperationResult<ProjectDto>(client.Error);
        }

        var readable = project.ChainLinks
            .OrderBy(link => link.OrderIndex)
            .Select(link => link.Original)
            .Where(original => !string.IsNullOrWhiteSpace(original))
            .Select(original => original!)
            .ToList();

        if (readable.Count == 0)
        {
            return OperationError.Failure("empty_chain", "В книге ещё нет текста");
        }

        progressTracker.Start(project.Id, readable.Count);

        try
        {
            var notes = await ReadChainAsync(client.Value!, provider, readable, project.Id, cancellationToken);

            if (notes.Count == 0)
            {
                return OperationError.Failure("no_notes", "Модель не прочитала ни одного фрагмента");
            }

            // The card itself is one request over the gathered notes; like the Glossary render half, it
            // finishes even after a stopped Map, so a pass the reader stopped still yields what it read.
            var instruction = string.IsNullOrWhiteSpace(project.SynopsisPrompt)
                ? SynopsisPrompt.DefaultInstruction
                : project.SynopsisPrompt!;

            var card = await client.Value!.CompleteAsync(
                new LlmCompletionRequest(
                    provider.Type,
                    provider.ApiUrl,
                    provider.Model,
                    SynopsisPrompt.BuildReduceRequest(notes, instruction),
                    // Never Thinking: the card is prose to read, not a decision to show work for.
                    provider.Parameters with { Thinking = false })
                {
                    Label = LlmCallLabels.Synopsis,
                    ProjectId = project.Id
                },
                CancellationToken.None);

            if (!card.IsSuccess)
            {
                return new OperationResult<ProjectDto>(card.Error);
            }

            project.Synopsis = card.Value!.Text.Trim();

            projectsRepository.Update(project);
            await unitOfWork.SaveChangesAsync(CancellationToken.None);

            return project.ToDto();
        }
        finally
        {
            progressTracker.Complete(project.Id);
        }
    }

    // The Map half, one request per batch of Provider.GlossaryScanBatchSize — the same batch the
    // Glossary scan honours, so one honest window figure sizes both passes. An answer a batch fails
    // simply leaves no note; the card is written from what was read.
    private async Task<List<string>> ReadChainAsync(
        ILLMClient client,
        Sartlan.Domain.Entities.Providers.Provider provider,
        IReadOnlyList<string> readable,
        long projectId,
        CancellationToken cancellationToken)
    {
        var batchSize = provider.GlossaryScanBatchSize < 1 ? 1 : provider.GlossaryScanBatchSize;
        var notes = new List<string>();
        var scanned = 0;

        foreach (var batch in readable.Chunk(batchSize))
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            var answer = await client.CompleteAsync(
                new LlmCompletionRequest(
                    provider.Type,
                    provider.ApiUrl,
                    provider.Model,
                    SynopsisPrompt.BuildMapRequest(batch),
                    // Never Thinking: a note is raw material for one later request.
                    provider.Parameters with { Thinking = false })
                {
                    Label = LlmCallLabels.Synopsis,
                    ProjectId = projectId
                },
                cancellationToken);

            scanned += batch.Length;
            progressTracker.Advance(projectId, scanned);

            if (answer.IsSuccess && !string.IsNullOrWhiteSpace(answer.Value!.Text))
            {
                notes.Add(answer.Value!.Text.Trim());
            }
        }

        return notes;
    }
}
