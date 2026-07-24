using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Mappings.Projects;
using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Application.QueryObjects.Projects;

public static class ChainLinksQueryObjects
{
    public static IQueryable<ChainLinkDto> MapChainLinkToDtos(this IQueryable<ChainLink> chainLinks)    
    {
        return chainLinks.Select(entity => entity.ToDto());
    }
    
    public static List<ChainLinkDto> MapChainLinkToDtos(this List<ChainLink> chainLinks)    
    {
        return chainLinks.Select(entity => entity.ToDto()).ToList();
    }
}