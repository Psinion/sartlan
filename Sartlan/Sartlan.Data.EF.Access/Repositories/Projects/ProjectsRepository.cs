using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Data.EF.Access.Contexts;
using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Data.EF.Access.Repositories.Projects;

public class ProjectsRepository : GenericRepository<Project, long>, IProjectsRepository
{
    public ProjectsRepository(MainDbContext dbLocalContext) 
        : base(dbLocalContext)
    {
    }
}