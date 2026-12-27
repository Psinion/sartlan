using Sartlan.Application.DTOs.Updates;
using Sartlan.Application.Modules.Updates.Queries;
using Sartlan.Application.Modules.Updates.Queries.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.View.Services.Update;

namespace Sartlan.View.Handlers.Updates;

public class GetUpdateStatusHandler : IGetUpdateStatusHandler
{
    private readonly SelfUpdateService selfUpdate;

    public GetUpdateStatusHandler(SelfUpdateService selfUpdate)
    {
        this.selfUpdate = selfUpdate;
    }

    public Task<OperationResult<UpdateStatusDto>> Handle(GetUpdateStatusQuery request, CancellationToken cancellationToken = default)
    {
        return selfUpdate.GetStatus(request, cancellationToken);
    }
}
