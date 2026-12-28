using Sartlan.Application.DTOs.Llm;

namespace Sartlan.Application.Data.Providers;

// The trace of the model calls the process has made: the translation server is not allowed to be a
// black box, so every request and answer is held in memory — newest first — until the process
// restarts. Nothing of it belongs to the database.
public interface ILlmCallJournal
{
    void Log(LlmCallEntryDto entry);

    // The newest calls, newest first; an optional Project narrows the view.
    IReadOnlyList<LlmCallEntryDto> Recent(int limit, long? projectId = null);

    void Clear();
}
