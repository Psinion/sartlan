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

    [Fact]
    public void Reads_the_note_a_person_writes_after_the_renderings()
    {
        var entries = GlossaryText.Read("Странник = Странник | Скиталец # он, не склоняется");

        Assert.Equal("он, не склоняется", entries[0].Note);
        Assert.Equal(["Странник", "Скиталец"], entries[0].Renderings);
    }

    [Fact]
    public void Reads_no_note_for_an_entry_that_carries_none()
    {
        Assert.Null(GlossaryText.Read("Странник = Странник")[0].Note);
        Assert.Null(GlossaryText.Read("Странник = Странник #")[0].Note);
    }

    [Fact]
    public void Keeps_a_note_written_as_json_and_writes_it_back()
    {
        var entries = GlossaryText.Read(
            """
            [{"term":"Странник","renderings":["Странник"],"note":"он, персонаж мужского пола"}]
            """);

        Assert.Equal("он, персонаж мужского пола", entries[0].Note);

        var written = GlossaryText.Write(entries)!;

        Assert.Equal("он, персонаж мужского пола", GlossaryText.Read(written)[0].Note);
    }

    [Fact]
    public void Renders_the_note_on_the_same_line_as_the_term()
    {
        var rendered = GlossaryText.Render([
            new GlossaryEntry("Странник", ["Странник", "Скиталец"], true, "он, не склоняется")
        ]);

        Assert.Equal("Странник = Странник | Скиталец # он, не склоняется", rendered);
    }

    [Fact]
    public void Keeps_a_note_to_one_line_of_advice()
    {
        var entries = GlossaryText.Read(
            "[{\"term\":\"сигма\",\"renderings\":[\"сигма\"],\"note\":\"первая\\nвторая\"}]");

        Assert.Equal("первая вторая", entries[0].Note);

        var longNote = new string('с', GlossaryText.MaxNoteChars + 50);

        entries = GlossaryText.Read($"сигма = сигма # {longNote}");

        Assert.Equal(GlossaryText.MaxNoteChars, entries[0].Note!.Length);
    }

    [Fact]
    public void Keeps_the_first_note_when_a_term_is_written_twice()
    {
        var entries = GlossaryText.Read("странник = скиталец # он\nстранник = бродяга # она");

        Assert.Single(entries);
        Assert.Equal(["скиталец", "бродяга"], entries[0].Renderings);
        Assert.Equal("он", entries[0].Note);
    }

    // The Reference form is the term's name in the Project's Reference Language — the Chinese
    // "Gein" behind the Romanized one. The model reads it, no check does.
    [Fact]
    public void Reads_the_reference_form_riding_behind_the_term()
    {
        var entries = GlossaryText.Read("Gein @凯恩 = Гейн");

        Assert.Equal("Gein", entries[0].Term);
        Assert.Equal("凯恩", entries[0].ReferenceForm);
        Assert.Equal(["Гейн"], entries[0].Renderings);
    }

    [Fact]
    public void Renders_and_stores_the_reference_form()
    {
        var entry = new GlossaryEntry("Gein", ["Гейн"], true, "он, не склоняется", "凯恩");

        Assert.Equal("Gein @凯恩 = Гейн # он, не склоняется", GlossaryText.Render([entry]));

        var back = GlossaryText.Read(GlossaryText.Write([entry]));

        Assert.Equal("凯恩", back[0].ReferenceForm);
        Assert.Equal("он, не склоняется", back[0].Note);
    }

    [Fact]
    public void Keeps_the_first_reference_form_when_a_term_is_written_twice()
    {
        var entries = GlossaryText.Read("Gein @凯恩 = Гейн\nGein @基恩 = Гейн | Кэйн");

        Assert.Single(entries);
        Assert.Equal("凯恩", entries[0].ReferenceForm);
        Assert.Equal(["Гейн", "Кэйн"], entries[0].Renderings);
    }
}
