using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Application.GameText;

// How pending lines become Entry Batches (ADR 0017): a run of reading-order lines small enough for
// one request, never crossing a group the adapter named. The batch is transport only — the answer
// has to split back into exactly these entries.
public static class GametextBatchPacker
{
    // A batch ceiling in entries and in Source Text characters. 40 short lines is already a long
    // prompt for a 31B; the character ceiling is what a real request budget actually measures.
    public const int MaxEntries = 40;
    public const int MaxChars = 1500;

    public static List<List<TextEntry>> Pack(IReadOnlyList<TextEntry> pending, string sourceLanguage)
    {
        var batches = new List<List<TextEntry>>();
        var batch = new List<TextEntry>();
        var chars = 0;

        foreach (var entry in pending.OrderBy(entry => entry.OrderIndex))
        {
            var length = (GametextSources.Of(GametextSources.Read(entry.Sources), sourceLanguage) ?? string.Empty).Length;

            // A group starts a fresh batch: a scene boundary is worth one small batch, and a mixed
            // batch gives the model a seam to stumble over.
            var crossesGroup = batch.Count > 0 &&
                               !string.Equals(batch[^1].GroupLabel, entry.GroupLabel, StringComparison.Ordinal);

            if (batch.Count > 0 && (crossesGroup || batch.Count >= MaxEntries || chars + length > MaxChars))
            {
                batches.Add(batch);
                batch = [];
                chars = 0;
            }

            batch.Add(entry);
            chars += length;
        }

        if (batch.Count > 0)
        {
            batches.Add(batch);
        }

        return batches;
    }
}
