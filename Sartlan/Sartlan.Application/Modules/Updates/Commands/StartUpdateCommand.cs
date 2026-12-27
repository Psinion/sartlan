using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Updates;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Updates.Commands;

// Pull the watched branch in the server's checkout and rebuild the service: carried out by a
// one-shot updater container, because the service being updated cannot rebuild itself.
public record StartUpdateCommand : ICommand<OperationResult<UpdateRunDto>>
{
}
