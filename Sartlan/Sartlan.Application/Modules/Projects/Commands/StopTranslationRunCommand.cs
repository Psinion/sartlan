using System.Text.Json.Serialization;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Commands;

// Stops the Project's Running Translation Run: the link being translated rolls back to Pending the
// way any interrupted translation does, and the Run goes to Stopped.
public record StopTranslationRunCommand : ICommand<OperationResult<TranslationRunDto>>
{
    [JsonIgnore]
    public long ProjectId { get; set; }
}
