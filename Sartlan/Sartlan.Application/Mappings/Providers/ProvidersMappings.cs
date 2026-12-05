using Sartlan.Application.DTOs.Providers;
using Sartlan.Domain.Entities.Providers;

namespace Sartlan.Application.Mappings.Providers;

public static class ProvidersMappings
{
    public static ProviderDto ToDto(this Provider entity)
    {
        return new ProviderDto()
        {
            Id = entity.Id,
            Type = entity.Type,
            ApiUrl = entity.ApiUrl,
            Model = entity.Model,
            IsCurrent = entity.IsCurrent,
        };
    }
}
