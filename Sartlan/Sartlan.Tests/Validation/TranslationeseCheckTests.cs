using Sartlan.Application.Validation;
using Sartlan.Application.Validation.Checks;

namespace Sartlan.Tests.Validation;

public class TranslationeseCheckTests
{
    private static TranslationFinding? Run(string translation)
        => new TranslationeseCheck().Check(new TranslationSubject("She was a danger.", translation, null, null));

    [Fact]
    public void Reports_a_watched_construction_as_a_warning_and_quotes_it()
    {
        var finding = Run("Она представляла собой угрозу для всех вокруг.");

        Assert.NotNull(finding);
        Assert.Equal(TranslationCheckSeverity.Warning, finding!.Severity);
        Assert.Contains("представляла собой угрозу", finding.Excerpts![0]);
        Assert.Contains("stands_for", finding.Entries!);
    }

    [Fact]
    public void Reads_both_the_letter_yo_and_the_plain_one()
    {
        // The Watchlist is written without ё; the pattern must not care which one the text uses.
        Assert.NotNull(Run("Проект был утвержден советом."));
        Assert.NotNull(Run("Проект был утверждён советом."));
    }

    [Fact]
    public void Does_not_report_a_word_that_merely_contains_a_watched_construction()
    {
        // «явление» carries the letters of «является», and «осуществление» is what «осуществляет»
        // would nominalize — neither is the construction the Watchlist means.
        Assert.Null(Run("Явление было странным."));
        Assert.Null(Run("Осуществление задумки заняло годы."));
    }

    [Fact]
    public void Names_every_fired_construction_by_code_and_the_message_by_its_note()
    {
        var finding = Run("В рамках встречи он не мог не заметить критики со стороны начальника.");

        Assert.NotNull(finding);
        Assert.Contains("within_the_framework_of", finding!.Entries!);
        Assert.Contains("could_not_but", finding.Entries!);
        Assert.Contains("from_the_side_of", finding.Entries!);
        Assert.Contains("на встрече", finding.Message);
    }

    [Fact]
    public void Stays_quiet_on_text_that_reads_as_Russian()
    {
        Assert.Null(Run("Она оглянулась один раз и пошла дальше. Угрозы в её голосе не было."));
    }

    [Fact]
    public void The_watchlist_compiles_and_stays_a_construction_list_not_a_phrase_list()
    {
        Assert.InRange(TranslationeseWatchlist.All.Count, 1, TranslationeseWatchlist.MaxEntries);

        Assert.Equal(
            TranslationeseWatchlist.All.Count,
            TranslationeseWatchlist.All.Select(construction => construction.Code).Distinct().Count());

        Assert.All(TranslationeseWatchlist.All, construction =>
        {
            Assert.False(string.IsNullOrWhiteSpace(construction.Note));
            Assert.NotNull(construction.Regex);
        });
    }
}
