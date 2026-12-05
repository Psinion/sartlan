using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Commands;

// What a person may change by hand. Translation State and Duration belong to the backend: an edit
// moves them, it is never told what they are.
public record UpdateChainLinkCommand : ICommand<OperationResult<ChainLinkDto>>
{
    [JsonIgnore]
    public long Id { get; set; }
    
    [Required]
    public int OrderIndex { get; init; }
    
    public string? Original { get; init; }
    
    public string? Translate { get; init; }
}