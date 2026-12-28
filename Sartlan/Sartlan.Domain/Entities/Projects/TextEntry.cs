using System.ComponentModel.DataAnnotations;
using Sartlan.Domain.Enums;

namespace Sartlan.Domain.Entities.Projects;

// One line of a Game Text Project (ADR 0017): an opaque string at a fixed reading position, under
// the game's own key, with its Translation and its place in a duplicate group. The core never knows
// what the line is — Speaker and GroupLabel are labels an adapter attached, nothing reads them as
// meaning; only the Project's System Prompt tells the model what kind of text it translates.
public class TextEntry : Entity<long>
{
    [Required]
    public long ProjectId { get; set; }

    // The game's own key ("bundle|CAB|3845|storyText"). Unique per Project; Export writes back by
    // it, so a line always returns to the place it came from.
    [Required]
    public string ExternalId { get; set; } = string.Empty;

    // An optional label from the format adapter — the file, the scene, the table. It groups the
    // table view and keeps an Entry Batch from crossing groups; it is not interpreted.
    public string? GroupLabel { get; set; }

    // The voice the game gives the line, when its format says one. Never translated.
    public string? Speaker { get; set; }

    // Position in the game's reading order, fixed once at import.
    [Required]
    public long OrderIndex { get; set; }

    // The source texts by language, JSON: { "en": "...", "zh": "..." }. The Project's
    // SourceLanguage key is what everything else reads; the rest ride to the model as Reference
    // Texts for disambiguation and are never translated from.
    [Required]
    public string Sources { get; set; } = string.Empty;

    public string? Translation { get; set; }

    // The Translation as the Model last produced it, kept when a person edits over it — the same
    // meaning it has on a ChainLink.
    public string? DraftTranslation { get; set; }

    [Required] public TextEntryStatus Status { get; set; } = TextEntryStatus.Pending;

    // What the Translation Checks found, as findings JSON; null when they found nothing.
    public string? Verdict { get; set; }

    // A Dismissed Verdict: someone looked and accepted, so the entry leaves Review unchanged.
    [Required]
    public bool IsReviewed { get; set; }

    // The Translation came out of a Repair Pass, so the entry belongs in Review either way.
    [Required]
    public bool Reattempted { get; set; }

    // A Reference Re-check Run has read this Translation against the Reference Text once (ADR 0019).
    // It stops the entry from being re-checked again; a hand edit to the Translation clears it, and
    // the entry goes back into the re-check queue.
    [Required]
    public bool ReferenceChecked { get; set; }

    // The entry whose Source Text this one repeats; null for a group's representative. Only the
    // representative is ever sent to the model, and the Model Translation fills the untouched
    // duplicates. A hand edit clears this: the copy then belongs to itself alone.
    public long? DuplicateOfId { get; set; }

    public long? Duration { get; set; }

    [Required]
    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public Project Project { get; set; } = null!;
}
