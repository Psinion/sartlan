using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Providers;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Providers.Commands.Handlers;

public interface IUpdateProviderHandler : ICommandHandler<UpdateProviderCommand, OperationResult<ProviderDto>>
{
}
