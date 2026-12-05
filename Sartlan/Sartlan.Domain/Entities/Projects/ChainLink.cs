using System.ComponentModel.DataAnnotations;
using Sartlan.Domain.Enums;

namespace Sartlan.Domain.Entities.Projects;

public class ChainLink : Entity<long>
{
    [Required]
    public long ProjectId { get; set; }
        
    public string? Original { get; set; }
        
    public string? Translate { get; set; }

    [Required] public ChainLinkStatus Status { get; set; } = ChainLinkStatus.Pending;
        
    [Required]
    public int OrderIndex { get; set; }
        
    [Required]
    public DateTime CreatedAt { get; set; }
    
    public DateTime? UpdatedAt { get; set; }
        
    public long? Duration { get; set; }

    // What the Translation Checks found, stored as findings; null when they found nothing.
    public string? Verdict { get; set; }

    // A Dismissed Verdict: someone looked at the findings and accepted them, so the link leaves
    // Review while its Translation stays as it is.
    [Required]
    public bool IsReviewed { get; set; }
    
    public Project Project { get; set; } = null!;
}