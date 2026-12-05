using System.Text.Json.Serialization;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Commands;

// Translates one chain link with the current provider and writes the result back.
public record TranslateChainLinkCommand : ICommand<OperationResult<ChainLinkDto>>
{
    [JsonIgnore]
    public long ChainLinkId { get; set; }
}
