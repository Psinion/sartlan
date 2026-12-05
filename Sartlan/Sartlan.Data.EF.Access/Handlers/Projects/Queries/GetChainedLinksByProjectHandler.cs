using Microsoft.EntityFrameworkCore;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Modules.Projects.Queries;
using Sartlan.Application.Modules.Projects.Queries.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Application.QueryObjects.Projects;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Queries;

public class GetChainedLinksByProjectHandler : IGetChainedLinksByProjectHandler
{
    private readonly IChainLinksRepository chainLinksRepository;
    
    public GetChainedLinksByProjectHandler(IChainLinksRepository chainLinksRepository)
    {
        this.chainLinksRepository = chainLinksRepository;
    }
    
    public async Task<OperationResult<List<ChainLinkDto>>> Handle(GetChainedLinksByProjectQuery request, CancellationToken cancellationToken = default)
    {
        var chainLinks = await chainLinksRepository.GetChainLinksReadonly()
            .Where(x => x.ProjectId == request.ProjectId)
            .OrderBy(x => x.OrderIndex)
            .ThenBy(x => x.Id)
            .MapChainLinkToDtos()
            .ToListAsync(cancellationToken);

        return chainLinks;
    }
}