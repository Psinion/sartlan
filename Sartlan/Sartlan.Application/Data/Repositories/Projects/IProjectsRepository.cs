using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Application.Data.Repositories.Projects;

public interface IProjectsRepository
{
    IQueryable<Project> GetProjectsReadonly();

    Task<Project?> GetProject(long id, CancellationToken cancellationToken = default);
    
    Task<Project?> GetProjectWithChainLinks(long id, CancellationToken cancellationToken = default);
    
    Task<Project> CreateAsync(Project item, CancellationToken cancellationToken = default);
    
    void Update(Project item);
}