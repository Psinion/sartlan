using Sartlan.Application.Data;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.LlmLog.Commands;

// Forget everything the journal remembers; the next calls start the list from zero.
public record ClearLlmLogCommand : ICommand<OperationResult<int>>
{
}
