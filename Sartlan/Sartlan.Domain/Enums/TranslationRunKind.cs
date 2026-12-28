namespace Sartlan.Domain.Enums;

// What a Translation Run does with the entries it takes (ADR 0019). Translate is the ordinary Run;
// Re-check reads finished Translations against the Reference Text and writes Verdict findings only,
// never a new Translation. A Run keeps one kind its whole life.
public enum TranslationRunKind
{
    Translate = 0,
    Recheck = 1
}
