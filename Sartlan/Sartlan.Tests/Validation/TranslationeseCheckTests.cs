using Sartlan.Application.Validation;
using Sartlan.Application.Validation.Checks;
using Sartlan.Domain.Enums;

namespace Sartlan.Tests.Validation;

public class TranslationeseCheckTests
{
    // The check reads whatever the Watchlist rows compile into; the tests carry their own few rows
    // the way the check receives the loaded ones.
    private static readonly IReadOnlyList<WatchedConstruction> Watchlist =
    [
        new(1, TranslationeseMatchKind.Phrase, "представля* собой", "заменить простым глаголом"),
        new(2, TranslationeseMatchKind.Phrase, "явля*", "убрать или заменить сказуемым"),
        new(3, TranslationeseMatchKind.Phrase, "не мо* не", "сказать прямо"),
        new(4, TranslationeseMatchKind.Regex,
            @"(?:был|была|было|были) (?:сделан[а-я]*|утвержден[а-я]*)",
            "построить активную фразу")
    ];

    private static TranslationFinding? Run(string translation)
        => new TranslationeseCheck().Check(
            new TranslationSubject("She was a danger.", translation, null, null, null, Watchlist));

    [Fact]
    public void Reports_a_watched_construction_as_a_warning_and_quotes_it()
    {
        var finding = Run("Она представляла собой угрозу для всех вокруг.");

        Assert.NotNull(finding);
        Assert.Equal(TranslationCheckSeverity.Warning, finding!.Severity);
        Assert.Contains("представляла собой угрозу", finding.Excerpts![0]);
        Assert.Contains("1", finding.Entries!);
        Assert.Contains("заменить простым глаголом", finding.Message);
    }

    [Fact]
    public void Reads_both_the_letter_yo_and_the_plain_one()
    {
        // The regex rows are written without ё; the text may use either.
        Assert.NotNull(Run("Проект был утвержден советом."));
        Assert.NotNull(Run("Проект был утверждён советом."));
    }

    [Fact]
    public void Does_not_report_a_word_that_merely_begins_like_a_stem()
    {
        // «явление» looks like the stem «явля» but is not that word — stems stay whole words.
        Assert.Null(Run("Явление было странным."));
        Assert.Null(Run("Она шла дальше, не оборачиваясь."));
    }

    [Fact]
    public void Names_every_fired_row_by_id()
    {
        var finding = Run("Всё являлось понятным, и он не мог не заметить.");

        Assert.NotNull(finding);
        Assert.Contains("2", finding!.Entries!);
        Assert.Contains("3", finding.Entries!);
    }

    [Fact]
    public void Stays_quiet_on_text_that_reads_as_Russian()
    {
        Assert.Null(Run("Она оглянулась один раз и пошла дальше. Угрозы в её голосе не было."));
    }

    [Fact]
    public void A_row_that_cannot_compile_is_carried_but_never_fires()
    {
        var broken = new WatchedConstruction(9, TranslationeseMatchKind.Regex, "(вот [такая", "любая");

        Assert.Null(broken.Regex);

        var finding = new TranslationeseCheck().Check(
            new TranslationSubject("a", "Она представляла собой угрозу.", null, null, null, [broken]));

        Assert.Null(finding);
    }
}
