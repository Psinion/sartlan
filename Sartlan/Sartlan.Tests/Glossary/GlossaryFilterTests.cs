using Sartlan.Application.Glossary;

namespace Sartlan.Tests.Glossary;

public class GlossaryFilterTests
{
    private static GlossaryEntry Entry(string term, params string[] renderings)
        => new(term, renderings);

    [Fact]
    public void Keeps_only_the_terms_this_link_names()
    {
        var kept = GlossaryFilter.ForSource(
            [Entry("сигма", "сигма"), Entry("кварк", "кварк")],
            "Только сигма.");

        Assert.Equal(["сигма"], kept.Select(entry => entry.Term));
    }

    [Fact]
    public void Keeps_nobody_unapproved()
    {
        var kept = GlossaryFilter.ForSource(
            [new GlossaryEntry("сигма", ["сигма"], Approved: false)],
            "Сигма.");

        Assert.Empty(kept);
    }

    [Fact]
    public void Puts_the_more_specific_term_first_when_both_are_named_once()
    {
        var kept = GlossaryFilter.ForSource(
            [Entry("путь", "путь"), Entry("тёмный путь", "тёмный путь")],
            "Тёмный путь открыт.");

        Assert.Equal("тёмный путь", kept[0].Term);
    }

    [Fact]
    public void Puts_the_more_mentioned_term_first()
    {
        var kept = GlossaryFilter.ForSource(
            [Entry("сигма", "сигма"), Entry("кварк", "кварк")],
            "Сигма, сигма и один кварк.");

        Assert.Equal("сигма", kept[0].Term);
    }

    [Fact]
    public void Stops_at_the_cap_a_request_can_carry()
    {
        var entries = Enumerable.Range(0, 40)
            .Select(number => Entry("термин" + number, "вариант" + number))
            .ToList();

        var source = string.Join(" ", entries.Select(entry => entry.Term));

        Assert.Equal(GlossaryFilter.MaxEntriesPerRequest, GlossaryFilter.ForSource(entries, source).Count);
    }

    // The global ChainLink count is only a tie-break: two terms this chunk names once each are put in
    // the order the whole Chain leans on them, so a core name is not pushed behind one-off slang.
    [Fact]
    public void Breaks_a_tie_by_how_many_chain_links_mention_the_term()
    {
        var counts = new Dictionary<string, int> { ["кварк"] = 9, ["сигма"] = 2 };

        var kept = GlossaryFilter.ForSource(
            [Entry("сигма", "сигма"), Entry("кварк", "кварк")],
            "Сигма и кварк.",
            counts);

        Assert.Equal("кварк", kept[0].Term);
    }

    // A huge global count cannot carry in a term this Source Text never names: the presence gate comes
    // before the ordering, so a core term stays core and an unrelated one stays out.
    [Fact]
    public void Never_carries_a_term_this_chunk_does_not_name_however_global_it_is()
    {
        var counts = new Dictionary<string, int> { ["скиталец"] = 500 };

        var kept = GlossaryFilter.ForSource(
            [Entry("скиталец", "Скиталец"), Entry("сигма", "сигма")],
            "Только сигма.",
            counts);

        Assert.Equal(["сигма"], kept.Select(entry => entry.Term));
    }

    [Fact]
    public void Finds_the_terms_of_an_edit_by_their_renderings()
    {
        var entries = new[] { Entry("скиталец", "Странник", "Скиталец"), Entry("ядро", "Ядро") };

        var kept = GlossaryFilter.ForTranslation(entries, "Странник ушёл. Ядро осталось.");

        Assert.Equal(["скиталец", "ядро"], kept.Select(entry => entry.Term));
    }

    [Fact]
    public void Keeps_nobody_whose_rendering_is_not_in_the_text()
    {
        var kept = GlossaryFilter.ForTranslation(
            [Entry("скиталец", "Странник")],
            "Бродяга ушёл.");

        Assert.Empty(kept);
    }
}
