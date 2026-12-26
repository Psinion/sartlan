using System.ComponentModel.DataAnnotations;
using Sartlan.Domain.Enums;

namespace Sartlan.Domain.Entities.Projects;

public class ChainLink : Entity<long>
{
    [Required]
    public long ProjectId { get; set; }
        
    public string? Original { get; set; }
        
    public string? Translate { get; set; }

    // The Translation as the Model last produced it, kept when a person edits over it: the only
    // place where the difference between the draft and the finished text still exists, which is
    // what recurring constructions are mined from. The UI never shows it.
    public string? DraftTranslation { get; set; }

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

    // The Translation came out of a Repair Pass, so the link belongs in Review even with an empty
    // Verdict. Repeating a request that never reached the server does not set this.
    [Required]
    public bool Reattempted { get; set; }
    
    public Project Project { get; set; } = null!;
}