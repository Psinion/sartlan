using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Updates;
using Sartlan.Application.Modules.Updates.Queries;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Updates.Queries.Handlers;

public interface IGetUpdateStatusHandler : IQueryHandler<GetUpdateStatusQuery, OperationResult<UpdateStatusDto>>
{
}
