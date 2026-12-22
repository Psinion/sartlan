using System.ComponentModel.DataAnnotations;
using Sartlan.Domain.Enums;

namespace Sartlan.Domain.Entities.Projects;

// One Translation Run of one Project: the server driving the Chain link by link on its own,
// so closing a browser tab stops nothing.
public class TranslationRun : Entity<long>
{
    [Required]
    public long ProjectId { get; set; }

    [Required]
    public TranslationRunStatus Status { get; set; } = TranslationRunStatus.Running;

    // The last failure the Run met, kept so the UI can say why it waits before retrying the same
    // link. Cleared when the link finally goes through.
    public string? LastError { get; set; }

    [Required]
    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public Project Project { get; set; } = null!;
}
