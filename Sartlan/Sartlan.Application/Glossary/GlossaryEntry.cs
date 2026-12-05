namespace Sartlan.Application.Glossary;

// One term of a Glossary and the renderings that term is allowed to take.
//
// Approved marks a term a human vouched for. Only approved entries are put in front of the model and
// enforced by the Translation Checks; a proposed one is stored and shown but binds nobody, which is
// where terms extracted by a model will land before a person confirms them.
public sealed record GlossaryEntry(
    string Term,
    IReadOnlyList<string> Renderings,
    bool Approved = true);
