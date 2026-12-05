using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Application.Prompting;

// The Context Tail as it enters a request: the previous ChainLink's Translation and Source Text,
// shrunk to the budget. Only the tail is ever cut, never the Source Text being translated, and the
// part worth keeping is the end of it, so the cut happens at the beginning.
public static class ContextTail
{
    // The rendered block, or null when there is nothing to carry. The budget counts the carried
    // text, not the tags around it.
    public static string? Render(ChainLink? predecessor, int budgetChars)
    {
        if (predecessor is null || budgetChars <= 0)
        {
            return null;
        }

        // The Translation is what decides gender, register and style for the link after it, so it
        // takes the budget first. The Source Text of the previous link carries less — names and
        // terms mostly — so it is dropped whole rather than sent as a torn-off fragment.
        var translation = KeepTheEnd(predecessor.Translate, budgetChars);
        var source = FitsWhole(predecessor.Original, budgetChars - (translation?.Length ?? 0));

        if (translation is null && source is null)
        {
            return null;
        }

        var block = new List<string> { "<context_previous>" };

        if (source is not null)
        {
            block.Add("<previous_source>\n" + source + "\n</previous_source>");
        }

        if (translation is not null)
        {
            block.Add("<previous_translation>\n" + translation + "\n</previous_translation>");
        }

        block.Add("</context_previous>");

        return string.Join("\n", block);
    }

    // Keeps the end of the text, because that is the part adjacent to the current link, and lets the
    // remainder start at the next line rather than in the middle of a sentence.
    private static string? KeepTheEnd(string? text, int budgetChars)
    {
        if (string.IsNullOrWhiteSpace(text) || budgetChars <= 0)
        {
            return null;
        }

        var trimmed = text.Trim();

        if (trimmed.Length <= budgetChars)
        {
            return trimmed;
        }

        var tail = trimmed[^budgetChars..];
        var lineBreak = tail.IndexOf('\n');

        if (lineBreak >= 0 && lineBreak < tail.Length - 1)
        {
            tail = tail[(lineBreak + 1)..];
        }

        return tail.Trim();
    }

    private static string? FitsWhole(string? text, int budgetChars)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var trimmed = text.Trim();

        return trimmed.Length <= budgetChars ? trimmed : null;
    }
}
