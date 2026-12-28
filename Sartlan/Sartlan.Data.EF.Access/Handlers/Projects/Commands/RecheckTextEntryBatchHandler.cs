using Sartlan.Application.Data.Providers;
using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.Data.Repositories.Providers;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.GameText;
using Sartlan.Application.Mappings.Projects;
using Sartlan.Application.Modules.Projects.Commands;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Application.OperationResults.Base;
using Sartlan.Application.Prompting;
using Sartlan.Application.Validation;
using Sartlan.Domain.Entities.Projects;
using Sartlan.Domain.Enums;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Commands;

// One Entry Batch through the Reference Re-check (ADR 0019): the model reads Source Text, Reference
// Text and finished Translation, and what lands on an entry is a Verdict finding only — the
// Translation is never rewritten and no Repair Pass runs. A batch whose answer does not split back
// into the same numbered lines is worth nothing, exactly as in a translating batch, but here nothing
// was touched to roll back: an entry stays unchecked until a clean answer covers it.
public class RecheckTextEntryBatchHandler : IRecheckTextEntryBatchHandler
{
    private const int Attempts = 3;

    private readonly IUnitOfWork unitOfWork;
    private readonly ITextEntriesRepository textEntriesRepository;
    private readonly IProjectsRepository projectsRepository;
    private readonly IProvidersRepository providersRepository;
    private readonly ILLMClientFactory llmClientFactory;

    public RecheckTextEntryBatchHandler(
        IUnitOfWork unitOfWork,
        ITextEntriesRepository textEntriesRepository,
        IProjectsRepository projectsRepository,
        IProvidersRepository providersRepository,
        ILLMClientFactory llmClientFactory)
    {
        this.unitOfWork = unitOfWork;
        this.textEntriesRepository = textEntriesRepository;
        this.projectsRepository = projectsRepository;
        this.providersRepository = providersRepository;
        this.llmClientFactory = llmClientFactory;
    }

    public async Task<OperationResult<List<TextEntryDto>>> Handle(
        RecheckTextEntryBatchCommand request,
        CancellationToken cancellationToken = default)
    {
        var batch = await textEntriesRepository.GetByIdsAsync(request.EntryIds, cancellationToken);

        if (batch.Count == 0 || batch.Count != request.EntryIds.Count)
        {
            return OperationError.NotFound("not_found", "Not found such text entries");
        }

        batch = batch.OrderBy(entry => entry.OrderIndex).ToList();

        var project = await projectsRepository.GetProject(batch[0].ProjectId, cancellationToken);

        if (project == null || project.Kind != ProjectKind.GameText)
        {
            return OperationError.NotFound("not_found", "Not found such Game Text project");
        }

        if (batch.Any(entry => entry.ProjectId != project.Id))
        {
            return OperationError.Failure("mixed_projects", "Пачка не может брать строки из разных проектов");
        }

        if (batch.Any(entry => entry.Status != TextEntryStatus.Completed
                               || string.IsNullOrWhiteSpace(entry.Translation)))
        {
            return OperationError.Failure("not_finished", "Перепроверять можно только готовые строки");
        }

        // A re-check Run over a Project that switched the check off would ask the model to write
        // findings that SwitchedOffChecks says must stop being written. Refuse at the batch instead
        // of silently doing nothing: the caller hears why.
        var switchedOff = SwitchedOffChecks.Read(project.SwitchedOffChecks);

        if (switchedOff.Contains(GametextRecheckPrompt.CheckCode))
        {
            return OperationError.Failure(
                "recheck_off",
                "Проверка по оригиналу выключена в настройках проекта");
        }

        var provider = await providersRepository.GetCurrentAsync(cancellationToken);

        if (provider == null || string.IsNullOrWhiteSpace(provider.ApiUrl))
        {
            return OperationError.Failure("no_provider", "Провайдер перевода не настроен");
        }

        var client = llmClientFactory.GetClient(provider.Type);

        if (!client.IsSuccess)
        {
            return new OperationResult<List<TextEntryDto>>(client.Error);
        }

        // Built once, Thinking off: the answer is read tag by tag, and a repeated failure means the
        // model, not the wording.
        var messages = GametextRecheckPrompt.Build(project, batch);

        OperationResult<LlmCompletion> answer = default;

        for (var attempt = 1; ; attempt++)
        {
            answer = await client.Value!.CompleteAsync(
                new LlmCompletionRequest(
                    provider.Type,
                    provider.ApiUrl,
                    provider.Model,
                    messages,
                    provider.Parameters with { Thinking = false })
                {
                    Label = LlmCallLabels.GametextRecheck,
                    ProjectId = project.Id
                },
                cancellationToken);

            if (answer.IsSuccess)
            {
                break;
            }

            if (cancellationToken.IsCancellationRequested
                || attempt >= Attempts
                || !CompletionFailure.IsRetryable(answer.Error.Code))
            {
                return new OperationResult<List<TextEntryDto>>(answer.Error);
            }
        }

        var (ok, notes) = GametextRecheckPrompt.Parse(ModelAnswer.Clean(answer.Value!.Text), batch.Count);

        if (!ok)
        {
            return OperationError.Failure("lines_mismatch", "Ответ не разложился на строки пачки");
        }

        for (var at = 0; at < batch.Count; at += 1)
        {
            Apply(batch[at], notes[at]);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // The same words carry the same verdict: an untouched duplicate of a re-checked line is done
        // too — its Translation is the representative's, so the finding describes it exactly. A copy
        // a person edited has left the group and is re-checked on its own; one whose words stopped
        // matching is left for a later pass rather than flagged over text nobody read.
        var duplicates = await textEntriesRepository.GetDuplicatesOfAsync(
            batch.Select(entry => entry.Id), cancellationToken);

        var byId = batch.ToDictionary(entry => entry.Id);

        foreach (var duplicate in duplicates)
        {
            if (duplicate.DuplicateOfId is not { } representativeId
                || !byId.TryGetValue(representativeId, out var representative)
                || string.IsNullOrWhiteSpace(duplicate.Translation)
                || duplicate.Translation != representative.Translation)
            {
                continue;
            }

            Apply(duplicate, notes[batch.IndexOf(representative)]);

            duplicate.UpdatedAt = DateTime.UtcNow;
        }

        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        return batch.Select(entry => entry.ToDto()).ToList();
    }

    // One entry's answer: the reference finding is added to whatever the translating checks already
    // left, and the entry remembers it was read. Nothing else about it moves.
    private static void Apply(TextEntry entry, string? note)
    {
        entry.ReferenceChecked = true;

        if (string.IsNullOrWhiteSpace(note))
        {
            return;
        }

        var finding = new TranslationFinding(
            GametextRecheckPrompt.CheckCode,
            note,
            TranslationCheckSeverity.Warning,
            // Asking the model again fixes nothing here: the Translation stands, and a person decides.
            Repairable: false,
            Excerpts: GametextRecheckPrompt.QuotedIn(note, entry.Translation));

        var findings = TranslationVerdict.Read(entry.Verdict).Findings.ToList();
        findings.Add(finding);
        entry.Verdict = new TranslationVerdict(findings).ToJson();
    }
}
