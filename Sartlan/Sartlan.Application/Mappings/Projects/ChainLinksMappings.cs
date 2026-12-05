using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Validation;
using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Application.Mappings.Projects;


public static class ChainLinksMappings
{
    public static ChainLinkDto ToDto(this ChainLink entity)
    {
        return new ChainLinkDto()
        {
            Id = entity.Id,
            ProjectId = entity.ProjectId,
            OrderIndex =  entity.OrderIndex,
            Original = entity.Original,
            Translate = entity.Translate,
            Status = entity.Status,
            Duration = entity.Duration,
            Verdict = TranslationVerdict.Read(entity.Verdict)
                .Findings
                .Select(finding => new TranslationFindingDto
                {
                    Code = finding.Code,
                    Message = finding.Message,
                    Severity = finding.Severity
                })
                .ToList(),
            IsReviewed = entity.IsReviewed,
            Reattempted = entity.Reattempted,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt,
        };
    }
}