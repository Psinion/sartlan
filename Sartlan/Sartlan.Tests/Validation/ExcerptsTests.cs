using Sartlan.Application.Glossary;
using Sartlan.Application.Validation;
using Sartlan.Application.Validation.Checks;

namespace Sartlan.Tests.Validation;

public class ExcerptsTests
{
    private static readonly string LongText =
        string.Join(" ", Enumerable.Range(0, 200).Select(index => index % 5 == 0 ? "слово" + index : "слово"));

    [Fact]
    public void Quotes_whole_words_when_a_match_starts_inside_one()
    {
        var text = "Двенадцать слов подряд без разрыва, и ещё один длинный хвост предложения.";

        var excerpts = Excerpts.Of(text, [(5, 10)]);

        Assert.Single(excerpts);
        Assert.StartsWith("Двенадцать", excerpts[0]);
    }

    [Fact]
    public void Keeps_a_quote_inside_its_limit_and_ends_it_at_a_word()
    {
        var text = string.Join(" ", Enumerable.Repeat("слово", 60));

        var excerpts = Excerpts.Of(text, [(0, text.Length)]);

        Assert.Single(excerpts);
        Assert.True(excerpts[0].Length <= Excerpts.MaxChars);
        Assert.EndsWith("слово", excerpts[0]);
    }

    [Fact]
    public void Splits_a_whole_link_into_pieces_a_reader_can_tell_apart()
    {
        var pieces = Excerpts.Pieces(LongText);

        Assert.Equal(Excerpts.MaxCount, pieces.Count);

        Assert.All(pieces, piece => Assert.Contains(piece, LongText, StringComparison.Ordinal));

        Assert.Equal(Excerpts.MaxCount, pieces.Distinct().Count());
    }

    [Fact]
    public void Points_an_echo_finding_at_the_sentence_that_was_copied()
    {
        var tail = "Она оглянулась один раз, а потом пошла дальше. Дорога была длинной и пыльной.";
        var translation = "Она молчала. Дорога была длинной и пыльной, и конца ей не было.";

        var finding = new ContextEchoCheck().Check(
            new TranslationSubject("The road was long.", translation, tail, null));

        Assert.NotNull(finding);
        Assert.NotEmpty(finding!.Excerpts);
        Assert.All(finding.Excerpts!, excerpt => Assert.Contains(excerpt, translation, StringComparison.Ordinal));
        Assert.Contains(finding.Excerpts!, excerpt => excerpt.Contains("Дорога была длинной", StringComparison.Ordinal));
    }

    [Fact]
    public void Points_a_tag_finding_at_the_tag_that_came_back_in_the_answer()
    {
        var translation = "Нормальная фраза. <previous_translation> хвост предыдущего звена.";

        var finding = new ContextEchoCheck().Check(
            new TranslationSubject("Any source.", translation, null, null));

        Assert.NotNull(finding);
        Assert.Contains(finding!.Excerpts!, excerpt => excerpt.Contains("<previous_translation>", StringComparison.Ordinal));
    }

    [Fact]
    public void Quotes_the_translation_when_it_came_back_untranslated()
    {
        var text = string.Join(" ", Enumerable.Repeat("The same English text came back again.", 40));

        var finding = new NotTranslatedCheck().Check(new TranslationSubject(text, text, null, null));

        Assert.NotNull(finding);
        Assert.NotEmpty(finding!.Excerpts!);

        Assert.All(finding.Excerpts!, excerpt => Assert.Contains(excerpt, text, StringComparison.Ordinal));
    }

    [Fact]
    public void Quotes_both_addresses_when_the_link_switches_between_them()
    {
        var translation = "Ты обещал прийти на рассвете, и я ждал у калитки, считая минуты."
                          + " " + string.Join(" ", Enumerable.Repeat("в тишине", 20))
                          + " А вы, сударыня, даже не сочли нужным объяснить, почему вас не было.";

        var finding = new RegisterJumpCheck().Check(new TranslationSubject("Any source.", translation, null, null));

        Assert.NotNull(finding);
        Assert.NotEmpty(finding!.Excerpts!);

        Assert.Contains(finding.Excerpts!, excerpt => excerpt.Contains("Ты", StringComparison.Ordinal));
        Assert.Contains(finding.Excerpts!, excerpt => excerpt.Contains("вы", StringComparison.Ordinal));
    }

    [Fact]
    public void Quotes_nothing_for_a_term_the_translation_never_said()
    {
        var finding = new GlossaryCoverageCheck().Check(
            new TranslationSubject(
                "The Wanderer walked on.",
                "Странник шёл дальше, не оборачиваясь.",
                null,
                null,
                [new GlossaryEntry("Wanderer", ["Скиталец"])]));

        Assert.NotNull(finding);
        Assert.Null(finding!.Excerpts);
    }

    [Fact]
    public void Says_where_in_the_translation_a_repair_was_asked_for()
    {
        var tail = "Она оглянулась один раз, а потом пошла дальше. Дорога была длинной и пыльной.";
        var translation = "Дорога была длинной и пыльной.";

        var verdict = TranslationChecks.Verify(
            new TranslationSubject("The road was long.", translation, tail, null),
            null);

        Assert.Contains(verdict.Complaints, complaint => complaint.Contains("Вот как это выглядит в переводе"));
    }
}
