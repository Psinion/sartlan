namespace Sartlan.Application.DTOs.Projects;

public partial class ProjectDto
{
    public long Id { get; set; }
    public string Title { get; set; } = "";
    public string? SystemPrompt { get; set; }
    public string? Glossary { get; set; }

    // The Translation Checks this Project switches off, by their code.
    public List<string> SwitchedOffChecks { get; set; } = [];
}