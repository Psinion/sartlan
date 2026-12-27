using System.Text.Json.Serialization;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Commands;

// One Entry Batch: consecutive pending lines of a Game Text Project translated by a single request
// and read back line by line, all of the batch or none of it (ADR 0017).
public record TranslateTextEntryBatchCommand : ICommand<OperationResult<List<TextEntryDto>>>
{
    [JsonIgnore]
    public List<long> EntryIds { get; init; } = [];
}
