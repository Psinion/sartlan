using Sartlan.Domain.Enums;

namespace Sartlan.Application.DTOs.Projects;

public partial class ChainLinkDto
{
    public long Id { get; set; }
    public long ProjectId { get; set; }
    
    public int OrderIndex { get; set; }
    
    public string? Original { get; set; }
    public string? Translate { get; set; }
    
    public ChainLinkStatus Status { get; set; }
    
    public long? Duration { get; set; }

    public List<TranslationFindingDto> Verdict { get; set; } = [];

    public bool IsReviewed { get; set; }

    // The Translation came out of a Repair Pass, so the link belongs in Review.
    public bool Reattempted { get; set; }
    
    public DateTime CreatedAt { get; set; }
    
    public DateTime? UpdatedAt { get; set; }
}