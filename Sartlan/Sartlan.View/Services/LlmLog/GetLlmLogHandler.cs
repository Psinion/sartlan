using Sartlan.Application.Data.Providers;
using Sartlan.Application.DTOs.Llm;
using Sartlan.Application.Modules.LlmLog.Queries;
using Sartlan.Application.Modules.LlmLog.Queries.Handlers;
using Sartlan.Application.OperationResults;

namespace Sartlan.View.Services.LlmLog;

// The journal read out for the page: it touches no data, so this handler lives in the View,
// beside the journal itself.
public class GetLlmLogHandler : IGetLlmLogHandler
{
    private readonly ILlmCallJournal journal;

    public GetLlmLogHandler(ILlmCallJournal journal)
    {
        this.journal = journal;
    }

    public Task<OperationResult<IReadOnlyList<LlmCallEntryDto>>> Handle(
        GetLlmLogQuery request,
        CancellationToken cancellationToken = default)
        => Task.FromResult<OperationResult<IReadOnlyList<LlmCallEntryDto>>>(
            journal.Recent(request.Limit, request.ProjectId).ToList());
}
