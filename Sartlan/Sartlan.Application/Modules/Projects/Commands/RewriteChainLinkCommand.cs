using System.Text.Json.Serialization;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Commands;

// A person selected a stretch of a Translation and asks for that stretch to be rewritten. Nothing is
// stored: the answer is a Variant, and only applying it — an ordinary hand edit — changes the link.
public record RewriteChainLinkCommand : ICommand<OperationResult<RewriteResultDto>>
{
    [JsonIgnore]
    public long ChainLinkId { get; set; }

    // The Translation the person is looking at, which may already differ from the stored one because
    // they typed something and has not saved it yet. Empty means the stored Translation.
    public string? Translation { get; init; }

    // The selected stretch, exactly as it stands in that Translation.
    public string Selection { get; init; } = "";

    // Where the selection was made, when the UI knows: the same words may appear twice.
    public int? SelectionStart { get; init; }

    // What the person wants instead, in their own words; may be empty.
    public string? Direction { get; init; }

    // The Variants already produced for this selection, oldest first.
    public List<string> AlreadyTried { get; init; } = [];
}
