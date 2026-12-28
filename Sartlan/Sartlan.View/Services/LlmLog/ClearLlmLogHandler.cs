using Sartlan.Application.Data.Providers;
using Sartlan.Application.Modules.LlmLog.Commands;
using Sartlan.Application.Modules.LlmLog.Commands.Handlers;
using Sartlan.Application.OperationResults;

namespace Sartlan.View.Services.LlmLog;

// Forgets what the process remembered; how many lines it forgets is the answer.
public class ClearLlmLogHandler : IClearLlmLogHandler
{
    private readonly ILlmCallJournal journal;

    public ClearLlmLogHandler(ILlmCallJournal journal)
    {
        this.journal = journal;
    }

    public Task<OperationResult<int>> Handle(
        ClearLlmLogCommand request,
        CancellationToken cancellationToken = default)
    {
        var remembered = journal.Recent(LlmCallJournal.Capacity).Count;

        journal.Clear();

        return Task.FromResult<OperationResult<int>>(remembered);
    }
}
