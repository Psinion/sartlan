using Sartlan.Application.DTOs.Updates;
using Sartlan.Application.Modules.Updates.Commands;
using Sartlan.Application.Modules.Updates.Commands.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.View.Services.Update;

namespace Sartlan.View.Handlers.Updates;

// Same reason as StartUpdateHandler: the check talks to the daemon, not to the data, so it lives
// with the composition root (docs/adr/0018).
public class CheckUpdateHandler : ICheckUpdateHandler
{
    private readonly SelfUpdateService selfUpdate;

    public CheckUpdateHandler(SelfUpdateService selfUpdate)
    {
        this.selfUpdate = selfUpdate;
    }

    public Task<OperationResult<UpdateStatusDto>> Handle(CheckUpdateCommand request, CancellationToken cancellationToken = default)
    {
        return selfUpdate.Check(request, cancellationToken);
    }
}
