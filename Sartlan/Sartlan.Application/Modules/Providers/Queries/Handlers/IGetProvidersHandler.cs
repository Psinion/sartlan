using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Providers;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Providers.Queries.Handlers;

public interface IGetProvidersHandler : IQueryHandler<GetProvidersQuery, OperationResult<List<ProviderDto>>>
{
}
