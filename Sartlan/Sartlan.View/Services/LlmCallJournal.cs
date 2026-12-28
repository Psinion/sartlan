using Sartlan.Application.Data.Providers;
using Sartlan.Application.DTOs.Llm;

namespace Sartlan.View.Services;

// The journal in the shape the running process keeps it: a ring of the newest calls, held under a
// lock because every Run thread writes into it, and forgotten the moment the container restarts —
// the journal is a window onto tonight's translation, not a record of it.
public class LlmCallJournal : ILlmCallJournal
{
    public const int Capacity = 100;

    private readonly object gate = new();
    private readonly LinkedList<LlmCallEntryDto> entries = new();

    public void Log(LlmCallEntryDto entry)
    {
        lock (gate)
        {
            entries.AddFirst(entry);

            while (entries.Count > Capacity)
            {
                entries.RemoveLast();
            }
        }
    }

    public IReadOnlyList<LlmCallEntryDto> Recent(int limit, long? projectId = null)
    {
        lock (gate)
        {
            return entries
                .Where(entry => projectId == null || entry.ProjectId == projectId)
                .Take(limit < 1 ? 1 : limit)
                .ToList();
        }
    }

    public void Clear()
    {
        lock (gate)
        {
            entries.Clear();
        }
    }
}
