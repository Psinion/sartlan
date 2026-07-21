using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Enums;

namespace Sartlan.Application.Modules.Projects.Commands;

public record UpdateChainLinkCommand : ICommand<OperationResult<ChainLinkDto>>
{
    [JsonIgnore]
    public long Id { get; set; }
    
    [Required]
    public int OrderIndex { get; init; }
    
    public string? Original { get; init; }
    
    public string? Translate { get; init; }

    public ChainLinkStatus Status { get; init; } = ChainLinkStatus.pending;
    
    public long? Duration { get; init; }
}