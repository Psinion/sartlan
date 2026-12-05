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
    
    public DateTime CreatedAt { get; set; }
    
    public DateTime? UpdatedAt { get; set; }
}