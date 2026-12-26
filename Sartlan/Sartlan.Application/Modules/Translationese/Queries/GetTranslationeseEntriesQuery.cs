using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Translationese;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Translationese.Queries;

// The whole Watchlist, each entry with how often it fired across every Project — the page where a
// person keeps the list short and current.
public record GetTranslationeseEntriesQuery : IQuery<OperationResult<List<TranslationeseEntryDto>>>
{
}
