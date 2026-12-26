using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Translationese;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Translationese.Queries;

// The candidate list mined from every hand-finished draft pair, filtered by the thresholds and the
// already-covered patterns. Computed on demand, never stored.
public record GetTranslationeseCandidatesQuery : IQuery<OperationResult<List<TranslationeseCandidateDto>>>
{
}
