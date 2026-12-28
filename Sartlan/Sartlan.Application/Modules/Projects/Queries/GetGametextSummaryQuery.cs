using System.Text.Json.Serialization;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Queries;

// The whole Game Text table counted: the honest numbers behind the progress line and the buttons.
public record GetGametextSummaryQuery : IQuery<OperationResult<GametextSummaryDto>>
{
    [JsonIgnore]
    public long ProjectId { get; set; }
}
