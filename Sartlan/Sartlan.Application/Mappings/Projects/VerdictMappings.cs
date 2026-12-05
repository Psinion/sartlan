using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Validation;

namespace Sartlan.Application.Mappings.Projects;

// How a Verdict reaches the UI: the findings as they are, places included.
public static class VerdictMappings
{
    public static List<TranslationFindingDto> ToDto(this TranslationVerdict verdict)
        => verdict.Findings
            .Select(finding => new TranslationFindingDto
            {
                Code = finding.Code,
                Message = finding.Message,
                Severity = finding.Severity,
                Excerpts = finding.Excerpts?.ToList() ?? [],
            })
            .ToList();
}
