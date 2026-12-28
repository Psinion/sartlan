using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Queries.Handlers;

public interface IGetGametextSummaryHandler : IQueryHandler<GetGametextSummaryQuery, OperationResult<GametextSummaryDto>>
{
}
