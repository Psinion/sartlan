using Sartlan.Application.Prompting;
using Xunit;

namespace Sartlan.Tests.Prompting;

public class GametextPromptTests
{
    [Fact]
    public void Reads_the_answer_back_in_line_order()
    {
        var (ok, bodies) = GametextPrompt.Parse(
            "<l n=\"1\">Стой.</l>\n<l n=\"2\">Идём.</l>",
            2);

        Assert.True(ok);
        Assert.Equal(new[] { "Стой.", "Идём." }, bodies);
    }

    [Fact]
    public void A_number_used_twice_is_no_answer_at_all()
    {
        var (ok, _) = GametextPrompt.Parse(
            "<l n=\"1\">Стой.</l>\n<l n=\"1\">Ещё раз.</l>",
            2);

        Assert.False(ok);
    }

    [Fact]
    public void A_missing_line_is_no_answer_at_all()
    {
        var (ok, _) = GametextPrompt.Parse("<l n=\"1\">Стой.</l>", 2);

        Assert.False(ok);
    }

    [Fact]
    public void An_empty_line_is_no_answer_at_all()
    {
        var (ok, _) = GametextPrompt.Parse("<l n=\"1\"></l>\n<l n=\"2\">Идём.</l>", 2);

        Assert.False(ok);
    }

    [Fact]
    public void A_line_the_batch_never_asked_for_is_no_answer_at_all()
    {
        var (ok, _) = GametextPrompt.Parse("<l n=\"1\">Стой.</l>\n<l n=\"3\">Куда?</l>", 2);

        Assert.False(ok);
    }

    [Fact]
    public void Extra_words_outside_the_tags_survive_as_long_as_the_lines_are_there()
    {
        var (ok, bodies) = GametextPrompt.Parse(
            "Готово:\n<l n=\"1\" who=\"Gein\">Стой.</l>\n<l n=\"2\">Идём.</l>",
            2);

        Assert.True(ok);
        Assert.Equal("Стой.", bodies[0]);
    }
}
