using System.ComponentModel.DataAnnotations;

namespace Sartlan.Domain.Entities.Projects;

public class Project : Entity<long>
{
    [Required]
    public string Title { get; set; } = string.Empty;
        
    public string? SystemPrompt { get; set; }
        
    public string? Glossary { get; set; }

    // The Translation Checks this Project switches off, kept as a JSON array of check codes.
    public string? SwitchedOffChecks { get; set; }
        
    [Required]
    public DateTime CreatedAt { get; set; }
    
    public DateTime? UpdatedAt { get; set; }
    
    public List<ChainLink> ChainLinks { get; set; } = new();
}