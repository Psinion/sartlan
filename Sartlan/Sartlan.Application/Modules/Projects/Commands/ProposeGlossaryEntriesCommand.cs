using System.Text.Json.Serialization;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Commands;

// Terms this Project's Chain keeps repeating, offered to a person as a Glossary they did not have to
// write. What lands in the Project is unapproved: a proposal binds nobody until someone confirms it.
public record ProposeGlossaryEntriesCommand : ICommand<OperationResult<ProjectDto>>
{
    [JsonIgnore]
    public long ProjectId { get; set; }
}
