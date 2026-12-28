using Sartlan.Application.Data;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.LlmLog.Commands.Handlers;

public interface IClearLlmLogHandler : ICommandHandler<ClearLlmLogCommand, OperationResult<int>>
{
}
