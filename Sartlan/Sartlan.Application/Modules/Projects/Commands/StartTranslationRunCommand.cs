using System.Text.Json.Serialization;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Commands;

// Starts a Translation Run: the server takes the Chain from here, one link at a time, and a closed
// browser tab stops nothing. One Project has at most one Run going at a time.
public record StartTranslationRunCommand : ICommand<OperationResult<TranslationRunDto>>
{
    [JsonIgnore]
    public long ProjectId { get; set; }
}
