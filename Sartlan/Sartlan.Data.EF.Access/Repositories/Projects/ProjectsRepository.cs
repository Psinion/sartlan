using Microsoft.EntityFrameworkCore;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Data.EF.Access.Contexts;
using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Data.EF.Access.Repositories.Projects;

public class ProjectsRepository : IProjectsRepository
{
    private MainDbContext context;
    
    public ProjectsRepository(MainDbContext context) 
    {
        this.context = context;
    }

    public IQueryable<Project> GetProjectsReadonly()
    {
        return context.Projects.AsNoTracking();
    }
    
    public Task<Project?> GetProject(long id, CancellationToken cancellationToken = default)
    {
        return context.Projects.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public Task<Project?> GetProjectWithChainLinks(long id, CancellationToken cancellationToken = default)
    {
        return context.Projects
            .Include(x => x.ChainLinks)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }
    
    public async Task<Project> CreateAsync(Project item, CancellationToken cancellationToken = default)
    {
        item.CreatedAt = DateTime.UtcNow;
        
        await context.AddAsync(item, cancellationToken);

        return item;
    }
    
    public void Update(Project item)
    {
        item.UpdatedAt = DateTime.UtcNow;
        
        context.Update(item);
    }
}