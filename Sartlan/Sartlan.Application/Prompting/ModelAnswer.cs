namespace Sartlan.Application.Prompting;

// What a model server answered, stripped of everything that is not the answer.
public static class ModelAnswer
{
    private const string ChannelMarker = "<channel|>";

    // Reasoning models emit their chain of thought before the answer; everything up to the last
    // channel marker is not part of the answer.
    public static string Clean(string text)
    {
        var markerIndex = text.LastIndexOf(ChannelMarker, StringComparison.Ordinal);

        return markerIndex < 0
            ? text.Trim()
            : text[(markerIndex + ChannelMarker.Length)..].Trim();
    }
}
