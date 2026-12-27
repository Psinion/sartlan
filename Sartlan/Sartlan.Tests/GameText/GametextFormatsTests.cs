using Sartlan.Application.GameText;
using Xunit;

namespace Sartlan.Tests.GameText;

public class GametextFormatsTests
{
    // Two lines of the real shape, file order: the reading order of this game is the file reversed.
    private const string TwoLines = """
        [
          { "id": "a_11.bundle|CAB-a|3839|storyText", "speaker": "", "src": "First read.", "ru": "" },
          { "id": "a_11.bundle|CAB-a|3841|storyText", "speaker": "Gein", "src": "Second read.", "ru": "" }
        ]
        """;

    [Fact]
    public void Reads_the_file_reversed_because_the_game_is_read_bottom_up()
    {
        var entries = GametextFormats.Read(GametextFormats.Faraway, TwoLines);

        Assert.Equal(2, entries.Count);
        Assert.Equal("a_11.bundle|CAB-a|3841|storyText", entries[0].ExternalId);
        Assert.Equal("Second read.", entries[0].Sources["en"]);
        Assert.Equal("Gein", entries[0].Speaker);
    }

    [Fact]
    public void Names_the_scene_the_id_carries_and_nothing_else()
    {
        var entries = GametextFormats.Read(GametextFormats.Faraway, TwoLines);

        Assert.Equal("a_11.bundle|CAB-a", entries[0].GroupLabel);
    }

    [Fact]
    public void Writes_the_lines_back_in_the_files_own_order()
    {
        var entries = GametextFormats.Read(GametextFormats.Faraway, TwoLines);

        entries[0].Translation = "Второе прочитанное.";

        var written = GametextFormats.Write(GametextFormats.Faraway, entries);
        var again = GametextFormats.Read(GametextFormats.Faraway, written);

        // Same file order in, same reading order back, the Translation in its place.
        Assert.Equal(2, again.Count);
        Assert.Equal("First read.", again[1].Sources["en"]);
        Assert.Equal("Второе прочитанное.", again[0].Translation);
    }

    [Fact]
    public void Refuses_a_format_it_does_not_know()
    {
        Assert.Throws<ArgumentException>(() => GametextFormats.Read("excel", "[]"));
    }

    [Fact]
    public void Leaves_out_lines_with_no_id_or_no_text()
    {
        var entries = GametextFormats.Read(GametextFormats.Faraway, """
            [
              { "id": "", "speaker": "", "src": "No id.", "ru": "" },
              { "id": "a_11.bundle|CAB-a|3839|storyText", "speaker": "", "src": "", "ru": "" }
            ]
            """);

        Assert.Empty(entries);
    }
}
