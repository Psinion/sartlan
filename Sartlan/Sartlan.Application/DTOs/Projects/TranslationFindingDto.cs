using Sartlan.Application.Validation;

namespace Sartlan.Application.DTOs.Projects;

// One finding of a ChainLink's Verdict, as the UI shows it.
public class TranslationFindingDto
{
    public string Code { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public TranslationCheckSeverity Severity { get; set; }

    // Where in the Translation to look, quoted from it verbatim; empty when the finding has no place.
    public List<string> Excerpts { get; set; } = [];
}
