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

    // The Chinese original of a chunk is a Reference Text, not decoration: it rides into Sources
    // and comes back out, so re-extract and export never lose it.
    [Fact]
    public void Carries_the_chunks_Chinese_across_a_round_trip()
    {
        var entries = GametextFormats.Read(GametextFormats.Faraway, """
            [
              { "id": "a_11.bundle|CAB-a|3839|storyText", "speaker": "", "src": "Anything.", "zh": "\u4ec0\u4e48\u90fd\u6709\u53ef\u80fd", "ru": "" },
              { "id": "a_11.bundle|CAB-a|3841|storyText", "speaker": "", "src": "No original.", "zh": "", "ru": "" }
            ]
            """);

        Assert.Equal("\u4ec0\u4e48\u90fd\u6709\u53ef\u80fd", entries[1].Sources["zh"]);
        Assert.False(entries[0].Sources.ContainsKey("zh"));

        var written = GametextFormats.Write(GametextFormats.Faraway, entries);
        var again = GametextFormats.Read(GametextFormats.Faraway, written);

        Assert.Equal("\u4ec0\u4e48\u90fd\u6709\u53ef\u80fd", again[1].Sources["zh"]);
        Assert.False(again[0].Sources.ContainsKey("zh"));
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

    // The neutral contract: reading order as written, `group` as the adapter names it, every
    // language the extraction script could offer, and a Translation riding along when there is one.
    private const string ContractFile = """
        {
          "entries": [
            { "externalId": "ch1|1", "group": "chapter1", "speaker": "Gein",
              "sources": { "en": "Second read.", "zh": "\u7b2c\u4e8c\u904d" }, "translation": "\u0412\u0442\u043e\u0440\u043e\u0435." },
            { "externalId": "ch1|2", "sources": { "en": "First read.", "zh": "" } }
          ]
        }
        """;

    [Fact]
    public void Reads_the_contract_file_in_its_own_order()
    {
        var entries = GametextFormats.Read(GametextFormats.Entries, ContractFile);

        Assert.Equal(2, entries.Count);
        Assert.Equal("ch1|1", entries[0].ExternalId);
        Assert.Equal("chapter1", entries[0].GroupLabel);
        Assert.Equal("Gein", entries[0].Speaker);
        Assert.Equal("Second read.", entries[0].Sources["en"]);
        Assert.Equal("第二遍", entries[0].Sources["zh"]);
        Assert.Equal("Второе.", entries[0].Translation);
    }

    [Fact]
    public void Writes_the_contract_file_back_in_the_same_order()
    {
        var entries = GametextFormats.Read(GametextFormats.Entries, ContractFile);

        entries[1].Translation = "Первое прочитанное.";

        var written = GametextFormats.Write(GametextFormats.Entries, entries);
        var again = GametextFormats.Read(GametextFormats.Entries, written);

        Assert.Equal(2, again.Count);
        Assert.Equal("ch1|1", again[0].ExternalId);
        Assert.Equal("Первое прочитанное.", again[1].Translation);
        Assert.Equal("First read.", again[1].Sources["en"]);
        // The blank zh was left out on the way in, so it never comes back.
        Assert.False(again[1].Sources.ContainsKey("zh"));
    }

    [Fact]
    public void Leaves_contract_lines_without_id_or_any_source_text_out()
    {
        var entries = GametextFormats.Read(GametextFormats.Entries, """
            {
              "entries": [
                { "externalId": "", "sources": { "en": "No id." } },
                { "externalId": "ch1|3", "sources": { "en": "", "zh": "  " } }
              ]
            }
            """);

        Assert.Empty(entries);
    }
}
