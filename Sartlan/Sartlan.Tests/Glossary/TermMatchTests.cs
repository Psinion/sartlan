using Sartlan.Application.Glossary;

namespace Sartlan.Tests.Glossary;

public class TermMatchTests
{
    [Fact]
    public void Counts_a_term_only_when_it_stands_as_its_own_words()
    {
        Assert.Equal(1, TermMatch.CountStrict("сигма волна", "сигма"));
        Assert.Equal(0, TermMatch.CountStrict("сигмаволна", "сигма"));
    }

    [Fact]
    public void Lets_a_long_term_begin_a_longer_word_when_selecting_for_a_request()
    {
        Assert.Equal(1, TermMatch.CountGenerous("это сигмаволна", "сигма"));
        Assert.Equal(0, TermMatch.CountStrict("это сигмаволна", "сигма"));
    }

    [Fact]
    public void Refuses_to_let_a_short_term_begin_a_longer_word()
    {
        Assert.Equal(0, TermMatch.CountGenerous("он ел омлет", "ом"));
    }

    [Fact]
    public void Ignores_case_and_punctuation()
    {
        Assert.Equal(1, TermMatch.CountStrict("Сигма-волна!", "СИГМА"));
    }

    [Fact]
    public void Counts_every_occurrence_not_only_the_first()
    {
        Assert.Equal(2, TermMatch.CountGenerous("Иван и снова Иван.", "иван"));
    }

    [Fact]
    public void Keeps_a_possessive_attached_to_the_name()
    {
        Assert.Equal(1, TermMatch.CountGenerous("it was Johnson's idea", "Johnson"));
    }
}
