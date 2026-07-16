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
    
    public virtual async Task<Project> CreateAsync(Project item, CancellationToken cancellationToken = default)
    {
        await context.AddAsync(item, cancellationToken);

        return item;
    }
}