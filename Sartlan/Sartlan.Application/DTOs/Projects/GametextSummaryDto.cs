namespace Sartlan.Application.DTOs.Projects;

// The whole Game Text table counted in one place. A page of rows cannot tell the truth about a
// table bigger than the page, and a running Translation Run changes the table faster than any
// page reload — so the progress line asks the table itself.
public record GametextSummaryDto
{
    public int Total { get; init; }

    // Lines carrying a Translation, duplicates included: what the person reads as «переведено».
    public int Translated { get; init; }

    public int Untranslated { get; init; }

    // Lines a reader still owes a look at: a stored Verdict or a Translation rewritten by a Repair
    // Pass, and not dismissed.
    public int NeedsReview { get; init; }

    // Completed representatives a Reference Re-check Run has not read yet (ADR 0019).
    public int RecheckPending { get; init; }
}
