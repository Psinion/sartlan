namespace Sartlan.Application.Glossary;

// One term of a Glossary and the renderings that term is allowed to take.
//
// Approved marks a term a human vouched for. Only approved entries are put in front of the model and
// enforced by the Translation Checks; a proposed one is stored and shown but binds nobody, which is
// where terms extracted by a model will land before a person confirms them.
//
// The Note says what a rendering cannot say — gender, whether a name declines, when an abbreviation is
// spelled out. It is advice to the model and travels into the prompt; no Translation Check reads it.
//
// The ReferenceForm is the same term in the Project's Reference Language — the Chinese name behind
// a Romanized one. The model reads it to tie a Reference Text to a term; no check reads it either.
public sealed record GlossaryEntry(
    string Term,
    IReadOnlyList<string> Renderings,
    bool Approved = true,
    string? Note = null,
    string? ReferenceForm = null);
