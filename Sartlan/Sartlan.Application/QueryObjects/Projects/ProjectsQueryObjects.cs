using Sartlan.Application.DTOs.Projects;
using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Application.QueryObjects.Projects;

public static class ProjectsQueryObjects
{
    public static IQueryable<ProjectCompactDto> MapProjectToCompactDto(this IQueryable<Project> projects)    
    {
        return projects.Select(entity => new ProjectCompactDto()
        {
            Id = entity.Id,
            Title = entity.Title,
        });
    }
}