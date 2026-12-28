using Sartlan.Domain.Enums;

namespace Sartlan.Application.DTOs.Projects;

public partial class ProjectDto
{
    public long Id { get; set; }
    public string Title { get; set; } = "";

    // What the Project carries: a Chain of prose links or a table of game lines. Chosen at creation,
    // never changed afterwards — the two kinds of material never mix inside one Project.
    public ProjectKind Kind { get; set; }
    public string? SystemPrompt { get; set; }
    public string? Glossary { get; set; }

    // The Translation Checks this Project switches off, by their code.
    public List<string> SwitchedOffChecks { get; set; } = [];

    // Whether every finished Translation of this Project gets an Editing Pass.
    public bool UsesEditingPass { get; set; }

    // The card about the story, composed by the Synopsis Pass; a person may edit it by hand.
    public string? Synopsis { get; set; }

    // The instruction the Synopsis Pass follows; empty means the built-in template.
    public string? SynopsisPrompt { get; set; }

    // The language a Game Text Project translates from; "en" when nothing was chosen.
    public string SourceLanguage { get; set; } = "en";

    // The language of the game's own original, when the Project works from another language's text.
    public string? ReferenceLanguage { get; set; }
}