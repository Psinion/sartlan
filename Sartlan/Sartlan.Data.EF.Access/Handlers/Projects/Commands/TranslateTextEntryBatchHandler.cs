using System.Text;
using Sartlan.Application.Data.Providers;
using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.Data.Repositories.Providers;
using Sartlan.Application.Data.Repositories.Translationese;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.GameText;
using Sartlan.Application.Glossary;
using Sartlan.Application.Mappings.Projects;
using Sartlan.Application.Mappings.Translationese;
using Sartlan.Application.Modules.Projects.Commands;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Application.OperationResults.Base;
using Sartlan.Application.Prompting;
using Sartlan.Application.Validation;
using Sartlan.Domain.Entities.Projects;
using Sartlan.Domain.Enums;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Commands;

// One Entry Batch: a run of game lines through a single request and back out again, all of the
// batch or none of it (ADR 0017). The line discipline is the point — an answer that does not split
// back into exactly these lines is thrown away whole, because a half-filled table is worse than an
// empty one. When a Model Translation lands on a representative, its duplicates are filled right
// here, in front of the reader, not at export.
public class TranslateTextEntryBatchHandler : ITranslateTextEntryBatchHandler
{
    private const int Attempts = 3;

    // How far back the finished lines behind a batch are carried: the lines a conversation needs,
    // cut to the Provider's tail budget inside the prompt.
    private const int ContextEntries = 40;

    private readonly IUnitOfWork unitOfWork;
    private readonly ITextEntriesRepository textEntriesRepository;
    private readonly IProjectsRepository projectsRepository;
    private readonly IProvidersRepository providersRepository;
    private readonly ITranslationeseRepository translationeseRepository;
    private readonly ILLMClientFactory llmClientFactory;

    public TranslateTextEntryBatchHandler(
        IUnitOfWork unitOfWork,
        ITextEntriesRepository textEntriesRepository,
        IProjectsRepository projectsRepository,
        IProvidersRepository providersRepository,
        ITranslationeseRepository translationeseRepository,
        ILLMClientFactory llmClientFactory)
    {
        this.unitOfWork = unitOfWork;
        this.textEntriesRepository = textEntriesRepository;
        this.projectsRepository = projectsRepository;
        this.providersRepository = providersRepository;
        this.translationeseRepository = translationeseRepository;
        this.llmClientFactory = llmClientFactory;
    }

    public async Task<OperationResult<List<TextEntryDto>>> Handle(
        TranslateTextEntryBatchCommand request,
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

        foreach (var entry in batch.Where(entry => entry.ProjectId != project.Id))
        {
            return OperationError.Failure("mixed_projects", "Пачка не может брать строки из разных проектов");
        }

        var sources = batch.ToDictionary(
            entry => entry.Id,
            entry => GametextSources.Of(GametextSources.Read(entry.Sources), project.SourceLanguage));

        if (batch.Any(entry => string.IsNullOrWhiteSpace(sources[entry.Id])))
        {
            return OperationError.Failure("empty_source", "У строки нет исходного текста");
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

        var switchedOff = SwitchedOffChecks.Read(project.SwitchedOffChecks);

        var watchlist = (await translationeseRepository.GetEnabledAsync(
                TranslationeseWatchlist.TargetLanguage, cancellationToken))
            .Select(item => item.ToConstruction())
            .ToList();

        // Persisted before the request: entries left Translating say a pass was interrupted, not
        // that these lines were never started.
        foreach (var entry in batch)
        {
            entry.Status = TextEntryStatus.Translating;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var startedAt = DateTime.UtcNow;

        var contextPrevious = (await textEntriesRepository.GetCompletedBeforeAsync(
                project.Id, batch[0].OrderIndex, ContextEntries, cancellationToken))
            .OrderBy(entry => entry.OrderIndex)
            .ToList();

        // Built once: every Attempt sends a byte-identical request, so a repeated failure means the
        // model, not the wording. Thinking is off from the start: a batch answer lives or dies by
        // its tags, and an essay inside the answer is what breaks them.
        var messages = GametextPrompt.BuildBatch(
            project, batch, contextPrevious, provider.ContextTailBudgetChars);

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
                    Label = LlmCallLabels.GametextBatch,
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
                return await GiveUpAll(batch, answer.Error);
            }
        }

        var (ok, bodies) = GametextPrompt.Parse(ModelAnswer.Clean(answer.Value!.Text), batch.Count);

        // The line discipline failed: the answer is not this batch's, and half of it is never kept.
        // The batch goes back whole — retrying is what a Run does with the reported reason.
        if (!ok)
        {
            return await GiveUpAll(
                batch,
                OperationError.Failure("lines_mismatch", "Ответ не разложился на строки пачки"));
        }

        var verdicts = Verify(project, batch, sources, bodies, contextPrevious, answer.Value!.FinishReason, switchedOff, watchlist);

        // One Repair Pass for the whole batch: every finding named by its line number, so the model
        // fixes the fifth line without being handed fifty new small requests.
        var reattempted = false;

        if (verdicts.Any(verdict => verdict.NeedsRepair) && !cancellationToken.IsCancellationRequested)
        {
            var repair = await client.Value!.CompleteAsync(
                new LlmCompletionRequest(
                    provider.Type,
                    provider.ApiUrl,
                    provider.Model,
                    GametextPrompt.WithComplaint(messages, Complaints(batch, verdicts)),
                    provider.Parameters with { Thinking = false })
                {
                    Label = LlmCallLabels.GametextRepair,
                    ProjectId = project.Id
                },
                cancellationToken);

            // A Repair Pass that cannot be read back leaves the first answer in place rather than
            // losing both, exactly as a link keeps its Translation.
            if (repair.IsSuccess)
            {
                var (repaired, repairedBodies) =
                    GametextPrompt.Parse(ModelAnswer.Clean(repair.Value!.Text), batch.Count);

                if (repaired)
                {
                    reattempted = true;
                    bodies = repairedBodies;
                    verdicts = Verify(
                        project, batch, sources, bodies, contextPrevious, repair.Value!.FinishReason, switchedOff, watchlist);
                }
            }
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return await GiveUpAll(batch, OperationError.Failure(CompletionFailure.Cancelled, "Перевод прерван"));
        }

        for (var at = 0; at < batch.Count; at += 1)
        {
            var entry = batch[at];

            entry.Translation = bodies[at];
            entry.DraftTranslation = bodies[at];
            entry.Verdict = verdicts[at].IsEmpty ? null : verdicts[at].ToJson();
            entry.IsReviewed = false;
            // The whole batch came out of the second pass: every line in it belongs in Review even
            // where the checks found nothing.
            entry.Reattempted = reattempted;
            entry.Status = TextEntryStatus.Completed;
            // Fresh words from the Model: a Reference Re-check (ADR 0019) has not read them yet.
            entry.ReferenceChecked = false;
            entry.Duration = (long)(DateTime.UtcNow - startedAt).TotalMilliseconds;
            entry.UpdatedAt = DateTime.UtcNow;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // The fill (ADR 0017): the Model Translation of a representative lands on every duplicate
        // nobody has touched yet. A duplicate a person already edited has its DuplicateOfId cleared
        // and is not in this query at all.
        var filled = await textEntriesRepository.GetDuplicatesOfAsync(
            batch.Select(entry => entry.Id), cancellationToken);

        foreach (var duplicate in filled.Where(duplicate => string.IsNullOrWhiteSpace(duplicate.Translation)))
        {
            GametextDedup.Fill(duplicate, batch.First(entry => entry.Id == duplicate.DuplicateOfId!.Value));
            duplicate.UpdatedAt = DateTime.UtcNow;
        }

        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        return batch.Select(entry => entry.ToDto()).ToList();
    }

    // One Verdict per line, run like over any Translation: this line's Source Text, the line before
    // it as context — the previous line of the batch, or the last carried one at the batch's edge.
    private static TranslationVerdict[] Verify(
        Project project,
        IReadOnlyList<TextEntry> batch,
        IReadOnlyDictionary<long, string?> sources,
        IReadOnlyList<string> bodies,
        IReadOnlyList<TextEntry> contextPrevious,
        string? finishReason,
        IReadOnlyCollection<string> switchedOff,
        IReadOnlyList<WatchedConstruction> watchlist)
    {
        var glossary = GlossaryText.Read(project.Glossary);
        var verdicts = new TranslationVerdict[batch.Count];

        for (var at = 0; at < batch.Count; at += 1)
        {
            var tail = at > 0 ? bodies[at - 1] : contextPrevious.LastOrDefault()?.Translation;

            verdicts[at] = TranslationChecks.Verify(
                new TranslationSubject(
                    sources[batch[at].Id] ?? string.Empty,
                    bodies[at],
                    string.IsNullOrWhiteSpace(tail) ? null : tail,
                    finishReason,
                    glossary,
                    watchlist),
                switchedOff);
        }

        return verdicts;
    }

    // Findings named by line number, the only coordinates the batch answer understands.
    private static string Complaints(IReadOnlyList<TextEntry> batch, IReadOnlyList<TranslationVerdict> verdicts)
    {
        var complaint = new StringBuilder("В предыдущем ответе найдено: ");

        for (var at = 0; at < batch.Count; at += 1)
        {
            if (!verdicts[at].NeedsRepair)
            {
                continue;
            }

            complaint.Append($"строка {at + 1}: {string.Join(" ", verdicts[at].Complaints)} ");
        }

        complaint.Append(
            "Переведи все строки заново, исправляя это, теми же тегами <l n>, "
            + "и не добавляй пояснений.");

        return complaint.ToString();
    }

    // A batch that gives up goes back whole: every line returns to Pending with the Translation it
    // already had, and the reason is the error the caller reads, never a state on the entries.
    private async Task<OperationResult<List<TextEntryDto>>> GiveUpAll(
        List<TextEntry> batch,
        IOperationError error)
    {
        foreach (var entry in batch)
        {
            entry.Status = TextEntryStatus.Pending;
        }

        // The caller's token is the one a stopped Run cancelled; this write still has to land.
        await unitOfWork.SaveChangesAsync(CancellationToken.None);

        return new OperationResult<List<TextEntryDto>>(error);
    }
}
