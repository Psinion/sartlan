using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Mappings.Projects;
using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Application.QueryObjects.Projects;

public static class ChainLinksQueryObjects
{
    public static IQueryable<ChainLinkDto> MapChainLinkToDtos(this IQueryable<ChainLink> projects)    
    {
        return projects.Select(entity => entity.ToDto());
    }
}