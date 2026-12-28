using Sartlan.Application.DTOs.Projects;
using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Application.Mappings.Projects;

public static class TranslationRunsMappings
{
    public static TranslationRunDto ToDto(this TranslationRun entity)
    {
        return new TranslationRunDto()
        {
            Id = entity.Id,
            ProjectId = entity.ProjectId,
            Status = entity.Status,
            Kind = entity.Kind,
            LastError = entity.LastError,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt,
        };
    }
}
