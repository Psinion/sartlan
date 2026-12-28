using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Llm;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.LlmLog.Queries.Handlers;

public interface IGetLlmLogHandler : IQueryHandler<GetLlmLogQuery, OperationResult<IReadOnlyList<LlmCallEntryDto>>>
{
}
