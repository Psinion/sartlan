using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Providers;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Providers.Queries;

public record GetProvidersQuery : IQuery<OperationResult<List<ProviderDto>>>
{
}
