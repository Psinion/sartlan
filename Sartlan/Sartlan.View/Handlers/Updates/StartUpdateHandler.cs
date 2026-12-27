using Sartlan.Application.Modules.Updates.Commands;
using Sartlan.Application.Modules.Updates.Commands.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Application.DTOs.Updates;
using Sartlan.View.Services.Update;

namespace Sartlan.View.Handlers.Updates;

// Unlike every other feature, updating touches no data at all — it talks to the daemon next to
// this process. So its handler lives with the composition root, not with EF; docs/adr/0018 says
// why, and the Application layer still owns the contract.
public class StartUpdateHandler : IStartUpdateHandler
{
    private readonly SelfUpdateService selfUpdate;

    public StartUpdateHandler(SelfUpdateService selfUpdate)
    {
        this.selfUpdate = selfUpdate;
    }

    public Task<OperationResult<UpdateRunDto>> Handle(StartUpdateCommand request, CancellationToken cancellationToken = default)
    {
        return selfUpdate.Start(request, cancellationToken);
    }
}
