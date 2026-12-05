using System.Text.Json.Serialization;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Commands;

// A Dismissed Verdict: a person has looked at what the Translation Checks found and accepts the
// Translation as it stands, so the ChainLink leaves Review without its text changing.
public record DismissVerdictCommand : ICommand<OperationResult<ChainLinkDto>>
{
    [JsonIgnore]
    public long ChainLinkId { get; set; }

    // False puts the ChainLink back into Review; the Verdict itself was never removed.
    [JsonIgnore]
    public bool Dismissed { get; set; } = true;
}
