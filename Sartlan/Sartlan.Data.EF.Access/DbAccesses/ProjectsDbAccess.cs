using Sartlan.Application.Data.DbAccesses;
using Sartlan.Data.EF.Access.Contexts;
using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Data.EF.Access.DbAccesses;

public class ProjectsDbAccess : IProjectsDbAccess
{
    private readonly MainDbContext context;

    public ProjectsDbAccess(MainDbContext context)
    {
        this.context = context;
    }
    
    public IQueryable<Project> GetProjects()
    {
        return context.Projects;
    }
}