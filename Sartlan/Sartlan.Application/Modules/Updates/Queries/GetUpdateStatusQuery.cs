using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Updates;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Updates.Queries;

// The current state of the self-update machinery: the running commit, what GitVerse has on top,
// and the last updater container's report.
public record GetUpdateStatusQuery : IQuery<OperationResult<UpdateStatusDto>>
{
}
