using System.ComponentModel.DataAnnotations;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Commands;

// One Entry Batch through the Reference Re-check (ADR 0019): finished Translations read against the
// Source Text and the Reference Text. The command only names the batch; what lands on an entry is a
// Verdict finding, never a new Translation.
public record RecheckTextEntryBatchCommand : ICommand<OperationResult<List<TextEntryDto>>>
{
    [Required]
    public List<long> EntryIds { get; init; } = [];
}
