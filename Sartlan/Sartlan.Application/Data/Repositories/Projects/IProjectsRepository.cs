using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Application.Data.Repositories.Projects;

public interface IProjectsRepository
{
    IQueryable<Project> GetProjectsReadonly();
    
    Task<Project> CreateAsync(Project item, CancellationToken cancellationToken = default);
}