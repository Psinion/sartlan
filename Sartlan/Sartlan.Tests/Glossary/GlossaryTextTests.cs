using Sartlan.Application.Glossary;

namespace Sartlan.Tests.Glossary;

public class GlossaryTextTests
{
    [Fact]
    public void Reads_the_lines_a_person_pastes()
    {
        var entries = GlossaryText.Read("сигма = сигма\nСтранник = Странник | Скиталец");

        Assert.Equal(2, entries.Count);
        Assert.Equal("Странник", entries[1].Term);
        Assert.Equal(["Странник", "Скиталец"], entries[1].Renderings);
        Assert.True(entries[1].Approved);
    }

    [Fact]
    public void Reads_nothing_from_lines_that_are_not_terms()
    {
        var entries = GlossaryText.Read("""
            без разделителя
            = только вариант
            термин =
            """);

        Assert.Empty(entries);
    }

    [Fact]
    public void Merges_a_term_written_twice()
    {
        var entries = GlossaryText.Read("странник = скиталец\nСтранник = странник | скиталец");

        Assert.Single(entries);
        Assert.Equal("странник", entries[0].Term);
        Assert.Equal(["скиталец", "странник"], entries[0].Renderings);
    }

    [Fact]
    public void Reads_a_json_column_the_ui_wrote()
    {
        var entries = GlossaryText.Read(
            """
            [{"term":"сигма","renderings":["сигма","сигм-волна"],"approved":false}]
            """);

        Assert.Single(entries);
        Assert.Equal(["сигма", "сигм-волна"], entries[0].Renderings);
        Assert.False(entries[0].Approved);
    }

    [Fact]
    public void Reads_a_column_that_stopped_being_json_as_an_empty_glossary()
    {
        Assert.Empty(GlossaryText.Read("[{\"term\": \"сигма\""));
    }

    [Fact]
    public void Renders_only_the_terms_a_person_approved()
    {
        var rendered = GlossaryText.Render([
            new GlossaryEntry("странник", ["скиталец", "бродяга"]),
            new GlossaryEntry("сигма", ["сигма"], Approved: false)
        ]);

        Assert.Equal("странник = скиталец | бродяга", rendered);
        Assert.Null(GlossaryText.Render([]));
    }

    [Fact]
    public void Writes_every_entry_back_including_the_unapproved_ones()
    {
        var written = GlossaryText.Write([
            new GlossaryEntry("странник", ["скиталец"]),
            new GlossaryEntry("сигма", ["сигма"], Approved: false)
        ])!;

        var entries = GlossaryText.Read(written);

        Assert.Equal(2, entries.Count);
        Assert.False(entries[1].Approved);
        Assert.Equal(["сигма"], entries[1].Renderings);
    }

    [Fact]
    public void Writes_nothing_for_a_Glossary_with_no_terms_in_it()
    {
        Assert.Null(GlossaryText.Write([new GlossaryEntry("сигма", [])]));
    }
}
