using Sartlan.Domain.Enums;

namespace Sartlan.Application.DTOs.Projects;

// One line of a Game Text Project, as the table view sees it (ADR 0017).
public partial class TextEntryDto
{
    public long Id { get; set; }
    public long ProjectId { get; set; }

    // The game's own key; Export writes back by it.
    public string ExternalId { get; set; } = string.Empty;

    // Adapter-supplied labels; null when the format had nothing to say.
    public string? GroupLabel { get; set; }
    public string? Speaker { get; set; }

    public long OrderIndex { get; set; }

    // The source texts by language, as a plain map.
    public Dictionary<string, string> Sources { get; set; } = new();

    public string? Translation { get; set; }

    public TextEntryStatus Status { get; set; }

    public long? Duration { get; set; }

    public List<TranslationFindingDto> Verdict { get; set; } = [];

    public bool IsReviewed { get; set; }

    public bool Reattempted { get; set; }

    // Set when this entry repeats another's Source Text and was filled from it; a hand edit clears it.
    public long? DuplicateOfId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
