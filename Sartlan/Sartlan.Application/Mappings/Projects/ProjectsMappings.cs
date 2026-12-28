using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Validation;
using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Application.Mappings.Projects;


public static class ProjectsMappings
{
    public static ProjectDto ToDto(this Project entity)
    {
        return new ProjectDto()
        {
            Id = entity.Id,
            Title = entity.Title,
            Kind = entity.Kind,
            SystemPrompt = entity.SystemPrompt,
            Glossary = entity.Glossary,
            SwitchedOffChecks = SwitchedOffChecks.Read(entity.SwitchedOffChecks).ToList(),
            UsesEditingPass = entity.UsesEditingPass,
            Synopsis = entity.Synopsis,
            SynopsisPrompt = entity.SynopsisPrompt,
            SourceLanguage = entity.SourceLanguage,
            ReferenceLanguage = entity.ReferenceLanguage,
        };
    }
}