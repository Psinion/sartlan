using Sartlan.Application.Data.Providers;
using Sartlan.Application.DTOs.Llm;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Enums;

namespace Sartlan.Llm.Access;

// The client wrapped in its own memory: every completion that leaves for a model server is written
// to the call journal with its answer and its cost in time, so the reader can see the black box
// thinking. The wrapper never changes what is sent or what comes back.
public class JournalingLlmClient : ILLMClient
{
    private readonly ILLMClient inner;
    private readonly ILlmCallJournal journal;

    public JournalingLlmClient(ILLMClient inner, ILlmCallJournal journal)
    {
        this.inner = inner;
        this.journal = journal;
    }

    public bool Supports(LlmProviderType type) => inner.Supports(type);

    public async Task<OperationResult<LlmCompletion>> CompleteAsync(
        LlmCompletionRequest request,
        CancellationToken cancellationToken = default)
    {
        var startedAt = DateTime.UtcNow;
        var clock = System.Diagnostics.Stopwatch.StartNew();

        var answer = await inner.CompleteAsync(request, cancellationToken);

        clock.Stop();

        journal.Log(new LlmCallEntryDto
        {
            At = startedAt,
            ProjectId = request.ProjectId,
            Label = request.Label ?? LlmCallLabels.Unlabeled,
            Provider = request.Provider.ToString(),
            Model = request.Model,
            Messages = request.Messages,
            Success = answer.IsSuccess,
            Response = answer.IsSuccess ? answer.Value!.Text : null,
            ErrorCode = answer.IsSuccess ? null : answer.Error.Code,
            ErrorDescription = answer.IsSuccess ? null : answer.Error.Description,
            DurationMs = clock.ElapsedMilliseconds,
            FinishReason = answer.IsSuccess ? answer.Value!.FinishReason : null
        });

        return answer;
    }

    // The model list is a peek at the server, not a translation attempt: the journal keeps the
    // translations and repairs, not this.
    public Task<OperationResult<IReadOnlyList<string>>> ListModelsAsync(
        LlmModelsRequest request,
        CancellationToken cancellationToken = default)
        => inner.ListModelsAsync(request, cancellationToken);
}
