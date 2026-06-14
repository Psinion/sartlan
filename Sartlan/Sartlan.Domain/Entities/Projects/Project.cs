using System.ComponentModel.DataAnnotations;

namespace Sartlan.Domain.Entities.Projects;

public class Project : Entity<long>
{
    [Required]
    public string Title { get; set; } = string.Empty;
        
    public string? SystemPrompt { get; set; }
        
    public string? Glossary { get; set; }
        
    [Required]
    public DateTime CreatedAt { get; set; }
        
    [Required]
    public DateTime UpdatedAt { get; set; }
    
    public List<ChainLink> ChainLinks { get; set; } = new();
}