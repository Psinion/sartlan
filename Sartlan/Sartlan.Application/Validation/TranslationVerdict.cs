using System.Text.Json;

namespace Sartlan.Application.Validation;

// What the Translation Checks found on one ChainLink. It is stored on the link so Review can walk
// the Chain without asking the model again, and it is thrown away as soon as the Translation changes.
public sealed record TranslationVerdict(IReadOnlyList<TranslationFinding> Findings)
{
    public static TranslationVerdict Empty { get; } = new([]);

    public bool IsEmpty => Findings.Count == 0;

    // Something the checks call wrong, not merely odd. An Editing Pass is thrown away when its own
    // answer has one of these: a rewrite that breaks a term is worse than the text it replaced.
    public bool HasViolation
        => Findings.Any(finding => finding.Severity == TranslationCheckSeverity.Violation);

    // Something the model can still fix by answering once more.
    public bool NeedsRepair
        => Findings.Any(finding => finding.Severity == TranslationCheckSeverity.Violation && finding.Repairable);

    // What a Repair Pass is told, in words. A finding that can point at the text it found names the
    // place too: a model that has to guess which of its sentences was meant fixes the wrong one.
    public IEnumerable<string> Complaints
        => Findings.Select(
            finding => finding.Excerpts is not { Count: > 0 }
                ? finding.Message
                : finding.Message
                  + " Вот как это выглядит в переводе: "
                  + string.Join("; ", finding.Excerpts.Select(excerpt => "«" + excerpt + "»")) + ".");

    public string ToJson() => JsonSerializer.Serialize(Findings);

    // A stored Verdict is read back to build a DTO, never to decide anything, so unreadable JSON is
    // treated as no findings rather than an exception.
    public static TranslationVerdict Read(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Empty;
        }

        try
        {
            var findings = JsonSerializer.Deserialize<List<TranslationFinding>>(json);

            return findings is null or { Count: 0 } ? Empty : new TranslationVerdict(findings);
        }
        catch (JsonException)
        {
            return Empty;
        }
    }
}
