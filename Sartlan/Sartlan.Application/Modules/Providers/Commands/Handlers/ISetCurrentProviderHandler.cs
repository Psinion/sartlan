using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Providers;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Providers.Commands.Handlers;

public interface ISetCurrentProviderHandler : ICommandHandler<SetCurrentProviderCommand, OperationResult<ProviderDto>>
{
}
