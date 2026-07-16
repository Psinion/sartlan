using Microsoft.EntityFrameworkCore;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Data.EF.Access.Contexts;
using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Data.EF.Access.Repositories.Projects;

public class ChainLinksRepository : IChainLinksRepository
{
    private MainDbContext context;
    
    public ChainLinksRepository(MainDbContext context) 
    {
        this.context = context;
    }
    
    public IQueryable<ChainLink> GetChainLinks()
    {
        return context.ChainLinks.AsNoTracking();
    }
    
    public virtual async Task<ChainLink> CreateAsync(ChainLink item, CancellationToken cancellationToken = default)
    {
        await context.AddAsync(item, cancellationToken);

        return item;
    }
}