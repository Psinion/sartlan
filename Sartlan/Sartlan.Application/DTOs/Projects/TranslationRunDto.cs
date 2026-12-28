using Sartlan.Domain.Enums;

namespace Sartlan.Application.DTOs.Projects;

public partial class TranslationRunDto
{
    public long Id { get; set; }
    public long ProjectId { get; set; }

    public TranslationRunStatus Status { get; set; }

    // Whether the Run translates entries or re-checks finished ones (ADR 0019).
    public TranslationRunKind Kind { get; set; }

    // Why the Run is waiting before it retries the same link again; empty when nothing failed since
    // the last translated link.
    public string? LastError { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
