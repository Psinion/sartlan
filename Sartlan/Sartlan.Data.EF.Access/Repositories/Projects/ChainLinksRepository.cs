using Microsoft.EntityFrameworkCore;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Data.EF.Access.Contexts;
using Sartlan.Domain.Entities.Projects;
using Sartlan.Domain.Enums;

namespace Sartlan.Data.EF.Access.Repositories.Projects;

public class ChainLinksRepository : IChainLinksRepository
{
    private MainDbContext context;
    
    public ChainLinksRepository(MainDbContext context) 
    {
        this.context = context;
    }
    
    public IQueryable<ChainLink> GetChainLinksReadonly()
    {
        return context.ChainLinks.AsNoTracking();
    }

    public Task<ChainLink?> GetChainLinkAsync(long id, CancellationToken cancellationToken = default)
    {
        return context.ChainLinks.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task<ChainLink?> GetPredecessorAsync(
        long projectId,
        int orderIndex,
        CancellationToken cancellationToken = default)
    {
        return context.ChainLinks
            .Where(x => x.ProjectId == projectId && x.OrderIndex < orderIndex)
            .OrderByDescending(x => x.OrderIndex)
            .ThenBy(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }
    
    public Task<ChainLink?> GetNextPendingLinkAsync(long projectId, CancellationToken cancellationToken = default)
    {
        return context.ChainLinks
            .Where(x => x.ProjectId == projectId
                        && x.Status == ChainLinkStatus.Pending
                        && x.Original != null
                        && x.Original.Trim() != "")
            .OrderBy(x => x.OrderIndex)
            .ThenBy(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<ChainLink> CreateAsync(ChainLink item, CancellationToken cancellationToken = default)
    {
        await context.AddAsync(item, cancellationToken);

        return item;
    }

    public Task Delete(ChainLink item)
    {
        context.ChainLinks.Remove(item);
        return Task.CompletedTask;
    }
}