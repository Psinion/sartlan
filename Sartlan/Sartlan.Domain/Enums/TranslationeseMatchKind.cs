namespace Sartlan.Domain.Enums;

// How a Watched Construction is matched: a Phrase is a plain phrase whose words may end in `*`
// (a stem), which is safe to type into a form; a Regex is the whole mechanism, for constructions
// no phrase can describe.
public enum TranslationeseMatchKind
{
    Phrase = 0,
    Regex = 1
}
