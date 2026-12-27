using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Enums;

namespace Sartlan.Application.Modules.Projects.Commands;

public record CreateProjectCommand : ICommand<OperationResult<ProjectDto>>
{
    [Required]
    [StringLength(64)] 
    public string Title { get; init; } = "";

    // Chosen once, at creation: what kind of material the Project will carry. The Update command
    // never touches it — a Chain never becomes a table of game lines.
    public ProjectKind Kind { get; init; } = ProjectKind.Prose;
}

public record UpdateProjectCommand : ICommand<OperationResult<ProjectDto>>
{
    [JsonIgnore]
    public long Id { get; set; }
    
    [Required]
    [StringLength(64)] 
    public string Title { get; init; } = "";
    
    public string? SystemPrompt { get; init; }
    
    public string? Glossary { get; init; }

    // The Translation Checks this Project switches off, by their code.
    public List<string> SwitchedOffChecks { get; init; } = [];

    // Whether every finished Translation of this Project gets an Editing Pass.
    public bool UsesEditingPass { get; init; }

    // The hand-editable card about the story; the Synopsis Pass rewrites it wholesale.
    public string? Synopsis { get; init; }

    // The instruction for the Synopsis Pass; empty selects the built-in template.
    public string? SynopsisPrompt { get; init; }
}