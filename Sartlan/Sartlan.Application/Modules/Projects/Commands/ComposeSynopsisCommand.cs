using System.Text.Json.Serialization;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Commands;

// The card the person reads before deciding whether a book is worth translating: a map of notes
// over the Chain's Source Text and one reduce request following the Project's instruction. Only the
// finished Synopsis is stored; the notes live as long as the pass.
public record ComposeSynopsisCommand : ICommand<OperationResult<ProjectDto>>
{
    [JsonIgnore]
    public long ProjectId { get; set; }
}
