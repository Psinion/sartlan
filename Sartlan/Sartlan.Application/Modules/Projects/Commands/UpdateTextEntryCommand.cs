using System.Text.Json.Serialization;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Commands;

// A hand edit over one game line. The Source Text of an entry is never edited by hand — it is the
// game's text and Export matches on it. A hand Translation never propagates to duplicates and
// detaches the entry from its group; Reviewed is the Dismissed Verdict of one entry.
public record UpdateTextEntryCommand : ICommand<OperationResult<TextEntryDto>>
{
    [JsonIgnore]
    public long EntryId { get; set; }

    public string? Translation { get; init; }

    public string? Speaker { get; init; }

    // null leaves IsReviewed alone; true dismisses the Verdict, false returns the entry to Review.
    public bool? Reviewed { get; init; }
}
