using System.Text.Json.Serialization;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Enums;

namespace Sartlan.Application.Modules.Projects.Commands;

// Starts a Translation Run: the server takes the Chain from here, one link at a time, and a closed
// browser tab stops nothing. One Project has at most one Run going at a time.
public record StartTranslationRunCommand : ICommand<OperationResult<TranslationRunDto>>
{
    [JsonIgnore]
    public long ProjectId { get; set; }

    // Translate or Re-check (ADR 0019); a Re-check Run is legal only over a Game Text Project.
    [JsonIgnore]
    public TranslationRunKind Kind { get; set; } = TranslationRunKind.Translate;
}
