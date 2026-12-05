using Sartlan.Application.Data;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Providers.Queries.Handlers;

public interface IGetProviderModelsHandler : IQueryHandler<GetProviderModelsQuery, OperationResult<List<string>>>
{
}
