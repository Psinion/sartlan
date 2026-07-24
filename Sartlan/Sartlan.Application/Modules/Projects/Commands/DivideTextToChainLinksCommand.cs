using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Commands;

public record DivideTextToChainLinksCommand : ICommand<OperationResult<List<ChainLinkDto>>>
{
    [JsonIgnore]
    public long ProjectId { get; set; }

    [Required] public string Text { get; set; } = "";
}