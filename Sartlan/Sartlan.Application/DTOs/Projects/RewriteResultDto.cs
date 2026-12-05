namespace Sartlan.Application.DTOs.Projects;

// What a Selection Rewrite offers: the rewritten fragment, and what the Translation Checks would say
// about the ChainLink if it were accepted. Neither is stored anywhere.
public class RewriteResultDto
{
    public string Fragment { get; set; } = "";

    public List<TranslationFindingDto> Verdict { get; set; } = [];
}
