namespace Sartlan.Application.Prompting;

// One Selection Rewrite: the Translation a person is looking at and the stretch of it they asked to
// have rewritten. The rest of the link travels with it as context and is never itself rewritten.
public sealed record SelectionRewrite(
    string Translation,
    int Start,
    int Length,
    string? Direction = null,
    IReadOnlyList<string>? AlreadyTried = null)
{
    public int End => Start + Length;

    public string Selected => Translation.Substring(Start, Length);

    // What the ChainLink would read as a whole if this Variant were accepted. The Translation Checks
    // are run over it so that a person sees, before applying, what the machine would say about the
    // text they are about to get.
    public string ComposedWith(string fragment) => Translation[..Start] + fragment + Translation[End..];
}
