using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Updates;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Updates.Commands;

// Ask the server what its branch has on top of the running build. It runs the updater image in
// check mode — plain `git fetch` and `git log`, no GitVerse API and no token for a public repo —
// and answers the fresh status.
public record CheckUpdateCommand : ICommand<OperationResult<UpdateStatusDto>>
{
}
