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

    // The language the Game Text Project translates from; the faraway adapter files its Source Text
    // under it. Empty means "en" — the only format that ships fills it by itself.
    public string? SourceLanguage { get; init; }

    // The language of the game's own original when the Project works from another language's text;
    // empty means there is none. It must be set before the first import: the duplicate collapsing
    // keys on it, and a collapsed duplicate is not re-keyed later.
    public string? ReferenceLanguage { get; init; }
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

    // The languages of a Game Text Project (ADR 0017). Set them before the first import: the
    // duplicate collapsing keys on them and a collapsed duplicate is not re-keyed afterwards.
    public string? SourceLanguage { get; init; }

    public string? ReferenceLanguage { get; init; }
}