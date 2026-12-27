namespace Sartlan.Domain.Enums;

// What kind of material a Project translates: a running text carried by a Chain, or a game's
// separate lines carried by TextEntries (ADR 0017). The two never mix inside one Project.
public enum ProjectKind
{
    Prose,
    GameText
}
