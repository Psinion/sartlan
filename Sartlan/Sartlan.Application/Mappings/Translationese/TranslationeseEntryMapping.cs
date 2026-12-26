using Sartlan.Application.DTOs.Translationese;
using Sartlan.Application.Validation;
using Sartlan.Domain.Entities.Translationese;

namespace Sartlan.Application.Mappings.Translationese;

public static class TranslationeseEntryMapping
{
    // HitCount is filled in only where the statistics were just counted — the list query; a command
    // answers with the entry as stored and lets the page re-read the counts.
    public static TranslationeseEntryDto ToDto(this TranslationeseEntry entry, int hitCount = 0)
        => new()
        {
            Id = entry.Id,
            Pattern = entry.Pattern,
            Kind = entry.Kind,
            Note = entry.Note,
            Language = entry.Language,
            IsEnabled = entry.IsEnabled,
            HitCount = hitCount
        };

    // What the row is compiled into for one request; the pattern itself is compiled by the record.
    public static WatchedConstruction ToConstruction(this TranslationeseEntry entry)
        => new(entry.Id, entry.Kind, entry.Pattern, entry.Note);
}
