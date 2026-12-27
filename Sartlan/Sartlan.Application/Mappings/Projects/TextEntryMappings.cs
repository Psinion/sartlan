using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.GameText;
using Sartlan.Application.Validation;
using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Application.Mappings.Projects;

public static class TextEntryMappings
{
    public static TextEntryDto ToDto(this TextEntry entity)
    {
        return new TextEntryDto
        {
            Id = entity.Id,
            ProjectId = entity.ProjectId,
            ExternalId = entity.ExternalId,
            GroupLabel = entity.GroupLabel,
            Speaker = entity.Speaker,
            OrderIndex = entity.OrderIndex,
            Sources = GametextSources.Read(entity.Sources),
            Translation = entity.Translation,
            Status = entity.Status,
            Duration = entity.Duration,
            Verdict = TranslationVerdict.Read(entity.Verdict).ToDto(),
            IsReviewed = entity.IsReviewed,
            Reattempted = entity.Reattempted,
            DuplicateOfId = entity.DuplicateOfId,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt,
        };
    }
}
