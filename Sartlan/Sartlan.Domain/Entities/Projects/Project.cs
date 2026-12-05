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

    // Whether every finished Translation of this Project gets an Editing Pass: a second, blind request
    // that rereads the Russian. Off by default — it doubles the cost of a link.
    [Required]
    public bool UsesEditingPass { get; set; }
    
    public DateTime? UpdatedAt { get; set; }
    
    public List<ChainLink> ChainLinks { get; set; } = new();
}