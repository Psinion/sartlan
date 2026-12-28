using Sartlan.Application.Prompting;
using Xunit;

namespace Sartlan.Tests.Prompting;

public class GametextRecheckPromptTests
{
    [Fact]
    public void Empty_tags_are_a_clean_answer()
    {
        var (ok, notes) = GametextRecheckPrompt.Parse(
            "<l n=\"1\"></l>\n<l n=\"2\"></l>",
            2);

        Assert.True(ok);
        Assert.All(notes, note => Assert.Null(note));
    }

    [Fact]
    public void A_body_is_the_reason_to_flag_the_line()
    {
        var (ok, notes) = GametextRecheckPrompt.Parse(
            "<l n=\"1\"></l>\n<l n=\"2\">Имя перепутано с «Милнер».</l>",
            2);

        Assert.True(ok);
        Assert.Null(notes[0]);
        Assert.Equal("Имя перепутано с «Милнер».", notes[1]);
    }

    [Fact]
    public void A_missing_line_is_no_answer_at_all()
    {
        var (ok, _) = GametextRecheckPrompt.Parse("<l n=\"1\"></l>", 2);

        Assert.False(ok);
    }

    [Fact]
    public void A_number_used_twice_is_no_answer_at_all()
    {
        var (ok, _) = GametextRecheckPrompt.Parse(
            "<l n=\"1\"></l>\n<l n=\"1\">Что-то не так.</l>",
            2);

        Assert.False(ok);
    }

    [Fact]
    public void A_quoted_piece_only_counts_when_the_translation_really_has_it()
    {
        var excerpts = GametextRecheckPrompt.QuotedIn(
            "Смысл перевёрнут в «он отказался помочь».",
            "Он отказался помочь.");

        Assert.Equal(new[] { "он отказался помочь" }, excerpts);
    }

    [Fact]
    public void A_paraphrased_quote_points_at_nothing()
    {
        var excerpts = GametextRecheckPrompt.QuotedIn(
            "Смысл перевёрнут в «он не захотел помогать».",
            "Он отказался помочь.");

        Assert.Empty(excerpts);
    }
}
