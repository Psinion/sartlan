using System.ComponentModel.DataAnnotations;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Enums;

namespace Sartlan.Application.Modules.Projects.Commands;

public record CreateChainLinkCommand : ICommand<OperationResult<ChainLinkDto>>
{
    [Required]
    public long ProjectId { get; init; }
    
    [Required]
    public int OrderIndex { get; init; }
    
    public string? Original { get; init; }
    
    public string? Translate { get; init; }

    public ChainLinkStatus Status { get; init; } = ChainLinkStatus.pending;
}