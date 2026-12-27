using System.Text.Json.Serialization;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Queries;

// One page of the Game Text table in reading order.
public record GetGametextEntriesQuery : IQuery<OperationResult<TextEntryPageDto>>
{
    [JsonIgnore]
    public long ProjectId { get; set; }

    public int Skip { get; init; }

    public int Take { get; init; } = 500;
}
