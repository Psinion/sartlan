using System.ComponentModel.DataAnnotations;
using Sartlan.Domain.Enums;

namespace Sartlan.Domain.Entities.Projects;

public class ChainLink : Entity<long>
{
    [Required]
    public long ProjectId { get; set; }
        
    public string? Original { get; set; }
        
    public string? Translate { get; set; }

    [Required] public ChainLinkStatus Status { get; set; } = ChainLinkStatus.pending;
        
    [Required]
    public int OrderIndex { get; set; }
        
    [Required]
    public DateTime CreatedAt { get; set; }
        
    [Required]
    public DateTime UpdatedAt { get; set; }
        
    public long? Duration { get; set; }
    
    public Project Project { get; set; } = null!;
}