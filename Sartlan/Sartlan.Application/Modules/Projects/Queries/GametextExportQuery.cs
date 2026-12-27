using System.Text.Json.Serialization;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Queries;

// The whole Game Text Project in the game's entry order, ready to write back. Fail-closed: a
// Project that does not answer its own import shape exports nothing.
public record GametextExportQuery : IQuery<OperationResult<GametextExportResultDto>>
{
    [JsonIgnore]
    public long ProjectId { get; set; }

    public string Format { get; init; } = "faraway";
}
