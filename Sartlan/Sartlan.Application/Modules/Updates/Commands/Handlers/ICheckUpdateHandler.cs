using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Updates;
using Sartlan.Application.Modules.Updates.Commands;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Updates.Commands.Handlers;

public interface ICheckUpdateHandler : ICommandHandler<CheckUpdateCommand, OperationResult<UpdateStatusDto>>
{
}
