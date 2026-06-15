using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Application.Data.DbAccesses;

public interface IProjectsDbAccess
{
    IQueryable<Project> GetProjects();
}