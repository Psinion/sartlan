namespace Sartlan.Domain.Enums;

// Where a Translation Run stands. A Run outlives the request that started it and the browser tab
// that watched it: only a person stopping it or an empty Chain ends it.
public enum TranslationRunStatus
{
    Running,
    Stopped,
    Completed
}
