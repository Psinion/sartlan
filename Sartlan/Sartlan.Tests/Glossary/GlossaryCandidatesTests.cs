using Sartlan.Application.Glossary;

namespace Sartlan.Tests.Glossary;

public class GlossaryCandidatesTests
{
    private static GlossaryEntry Entry(string term) => new(term, [term]);

    [Fact]
    public void Finds_a_name_that_keeps_coming_back()
    {
        var candidates = GlossaryCandidates.Find(["Он сказал, что Урсум Кал устал. Потом Урсум Кал ушёл."]);

        var candidate = Assert.Single(candidates);

        Assert.Equal("Урсум Кал", candidate.Term);
        Assert.Equal(2, candidate.Occurrences);
    }

    [Fact]
    public void Counts_a_name_over_the_whole_Chain_not_per_link()
    {
        var candidates = GlossaryCandidates.Find(
            ["Он слышал про Урсум Кал однажды.", "А потом про Урсум Кал ещё раз."]);

        Assert.Equal(2, Assert.Single(candidates).Occurrences);
    }

    [Fact]
    public void Ignores_a_capital_that_only_begins_a_sentence()
    {
        Assert.Empty(GlossaryCandidates.Find(["Мария пришла. Мария ушла."]));
    }

    [Fact]
    public void Ignores_a_capital_that_only_follows_a_dash()
    {
        Assert.Empty(GlossaryCandidates.Find(["он крикнул — Мария ушёл; он крикнул — Мария ждала."]));
    }

    [Fact]
    public void Takes_a_phrase_the_author_marked_off_as_a_term()
    {
        var candidates = GlossaryCandidates.Find(
            ["Он звал её «Малая земля».", "Потом повторил «Малая земля»."]);

        Assert.Equal("Малая земля", Assert.Single(candidates).Term);
    }

    [Fact]
    public void Keeps_nobody_named_once()
    {
        Assert.Empty(GlossaryCandidates.Find(["Он сказал, что Урсум Кал ушёл."]));
    }

    [Fact]
    public void Keeps_no_number_or_date()
    {
        Assert.Empty(GlossaryCandidates.Find(["В 2024 году он ушёл. В 2024 году она вернулась."]));
    }

    [Fact]
    public void Keeps_no_term_the_Glossary_already_pins_down()
    {
        var candidates = GlossaryCandidates.Find(
            ["Он сказал, что Урсум Кал устал. Потом Урсум Кал ушёл."],
            [Entry("Урсум Кал")]);

        Assert.Empty(candidates);
    }

    [Fact]
    public void Keeps_a_possessive_from_splitting_a_name()
    {
        var candidates = GlossaryCandidates.Find(
            ["It was Johnson's car, and Johnson's sister rode with him, and Johnson laughed."]);

        var candidate = Assert.Single(candidates);

        Assert.Equal("Johnson", candidate.Term);
        Assert.Equal(3, candidate.Occurrences);
    }

    [Fact]
    public void Shows_where_a_term_stands()
    {
        var candidates = GlossaryCandidates.Find(["Он сказал, что Урсум Кал устал. Потом Урсум Кал ушёл."]);

        var snippets = Assert.Single(candidates).Snippets;

        Assert.NotEmpty(snippets);
        Assert.All(snippets, snippet => Assert.Contains("Урсум Кал", snippet));
    }
}
