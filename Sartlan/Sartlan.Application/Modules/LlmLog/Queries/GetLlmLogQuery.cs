using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Llm;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.LlmLog.Queries;

// The newest model calls the process remembers, newest first.
public record GetLlmLogQuery : IQuery<OperationResult<IReadOnlyList<LlmCallEntryDto>>>
{
    public int Limit { get; init; } = 100;

    public long? ProjectId { get; init; }
}
