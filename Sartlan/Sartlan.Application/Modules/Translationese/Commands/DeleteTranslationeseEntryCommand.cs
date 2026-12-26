using Sartlan.Application.Data;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Translationese.Commands;

// Deletes a Watchlist entry. The findings it left in stored Verdicts keep their row id and simply
// stop being counted — deleting never rewrites history.
public record DeleteTranslationeseEntryCommand : ICommand<OperationResult>
{
    [System.Text.Json.Serialization.JsonIgnore]
    public long Id { get; set; }
}
