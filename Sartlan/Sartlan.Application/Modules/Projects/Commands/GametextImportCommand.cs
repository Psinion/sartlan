using System.Text.Json.Serialization;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Commands;

// A game's keyed lines arriving in Sartlan (ADR 0017). The format adapter names the shape
// ("faraway" today); order, labels and duplicates are its business, the core's is only the
// ExternalId round trip. Re-import keeps every Translation already made.
public record GametextImportCommand : ICommand<OperationResult<GametextImportResultDto>>
{
    [JsonIgnore]
    public long ProjectId { get; set; }

    public string Format { get; init; } = "faraway";

    // The game file as it is on disk; the format adapter reads the shape, the transport here is
    // just text, so an extraction script can POST the file it wrote without reparsing it.
    public string FileJson { get; init; } = string.Empty;
}
