using Sartlan.Application.Glossary;
using Sartlan.Application.Validation;
using Sartlan.Application.Validation.Checks;

namespace Sartlan.Tests.Validation;

public class TranslationChecksTests
{
    private const string Source = "She looked back once, then walked on. The road was long.";

    private const string ManySentences = "One. Two. Three. Four. Five. Six.";

    private static TranslationSubject Subject(
        string translation,
        string source = Source,
        string? tail = null,
        string? finishReason = null,
        IReadOnlyList<GlossaryEntry>? glossary = null)
        => new(source, translation, tail, finishReason, glossary);

    private static TranslationFinding? Run(ITranslationCheck check, TranslationSubject subject)
        => check.Check(subject);

    [Fact]
    public void Reports_an_answer_with_no_translation_in_it()
    {
        var check = new EmptyOutputCheck();

        Assert.NotNull(Run(check, Subject("   ")));
        Assert.NotNull(Run(check, Subject("Я не могу переводить этот текст.")));
        Assert.Null(Run(check, Subject("Она оглянулась и пошла дальше.")));
    }

    [Fact]
    public void Reports_an_answer_cut_at_the_token_ceiling_without_asking_for_another_one()
    {
        var finding = Run(new TruncatedCheck(), Subject("Половина фразы оборвалась", finishReason: "length"));

        Assert.NotNull(finding);
        Assert.Equal(TranslationCheckSeverity.Violation, finding!.Severity);
        Assert.False(finding.Repairable);
        Assert.Null(Run(new TruncatedCheck(), Subject("Целая фраза.", finishReason: "stop")));
    }

    [Fact]
    public void Reports_a_translation_that_repeats_the_end_of_the_context_tail()
    {
        var tail = "Она оглянулась один раз, а потом пошла дальше. Дорога была длинной и пыльной.";

        var finding = Run(new ContextEchoCheck(), Subject("Дорога была длинной и пыльной.", tail: tail));

        Assert.NotNull(finding);
        Assert.Equal(TranslationCheckSeverity.Violation, finding!.Severity);

        Assert.Null(Run(new ContextEchoCheck(), Subject("Она шла дальше, не оборачиваясь.", tail: tail)));
    }

    [Fact]
    public void Reports_service_tags_left_inside_the_translation()
    {
        var finding = Run(new ContextEchoCheck(), Subject("<previous_translation>Дорога.</previous_translation>"));

        Assert.NotNull(finding);
    }

    [Fact]
    public void Reports_a_translation_that_is_the_source_again()
    {
        var finding = Run(new NotTranslatedCheck(), Subject("she looked back once, then walked on! the road was long"));

        Assert.NotNull(finding);
        Assert.Null(Run(new NotTranslatedCheck(), Subject("Она оглянулась один раз и пошла дальше.")));
    }

    [Fact]
    public void Reports_the_address_switching_between_links()
    {
        var finding = Run(
            new RegisterJumpCheck(),
            Subject("Вы шли дальше, не оборачиваясь.", tail: "Ты оглянулся один раз, потом пошёл дальше."));

        Assert.NotNull(finding);
        Assert.Equal(TranslationCheckSeverity.Warning, finding!.Severity);
    }

    [Fact]
    public void Reports_the_address_switching_inside_one_link()
    {
        Assert.NotNull(Run(new RegisterJumpCheck(), Subject("Ты шёл вперёд. Вы шли вперёд.")));
        Assert.Null(Run(new RegisterJumpCheck(), Subject("Вы шли вперёд, не оборачиваясь.")));
    }

    [Fact]
    public void Reports_a_translation_grown_out_of_proportion()
    {
        Assert.NotNull(Run(new LengthRatioCheck(), Subject("Коротко.")));

        Assert.Null(Run(new LengthRatioCheck(), Subject("Она оглянулась один раз, а потом пошла дальше. Дорога была длинная.")));
    }

    [Fact]
    public void Reports_sentences_lost_between_the_source_and_the_translation()
    {
        Assert.NotNull(Run(new SentenceCountCheck(), Subject("Она оглянулась.", source: ManySentences)));

        Assert.Null(Run(new SentenceCountCheck(), Subject("Она оглянулась один раз. Потом она пошла дальше.")));
    }

    [Fact]
    public void A_violation_earns_the_link_one_repair_pass()
    {
        var verdict = TranslationChecks.Verify(Subject(string.Empty));

        Assert.True(verdict.NeedsRepair);
        Assert.False(verdict.IsEmpty);
        Assert.Contains("Модель не вернула перевода.", verdict.Complaints);
    }

    [Fact]
    public void A_warning_does_not_earn_the_link_a_repair_pass()
    {
        var verdict = TranslationChecks.Verify(Subject("Коротко."));

        Assert.False(verdict.NeedsRepair);
        Assert.Contains(verdict.Findings, finding => finding.Code == "length_ratio");
    }

    [Fact]
    public void A_project_can_switch_a_check_off()
    {
        var verdict = TranslationChecks.Verify(Subject("Она оглянулась.", source: ManySentences), ["sentence_count", "length_ratio"]);

        Assert.NotEmpty(TranslationChecks.Verify(Subject("Она оглянулась.", source: ManySentences)).Findings);
        Assert.Empty(verdict.Findings);
    }

    [Fact]
    public void The_verdict_is_stored_and_read_back_as_the_same_findings()
    {
        var verdict = TranslationChecks.Verify(Subject("Она оглянулась."));

        var restored = TranslationVerdict.Read(verdict.ToJson());

        Assert.Equal(verdict.Findings, restored.Findings);
        Assert.True(TranslationVerdict.Read("не json").IsEmpty);
        Assert.True(TranslationVerdict.Read(null).IsEmpty);
    }

    [Fact]
    public void Reports_a_glossary_term_that_came_back_as_something_else()
    {
        var glossary = new GlossaryEntry[] { new("Wanderer", ["Странник", "Скиталец"]) };

        var finding = Run(
            new GlossaryCoverageCheck(),
            Subject("Бродяга пошёл дальше.", source: "The Wanderer walked on.", glossary: glossary));

        Assert.NotNull(finding);
        Assert.Equal(TranslationCheckSeverity.Violation, finding!.Severity);
        Assert.Contains("Wanderer", finding.Message);
    }

    [Fact]
    public void Accepts_any_of_the_allowed_renderings()
    {
        var glossary = new GlossaryEntry[] { new("Wanderer", ["Странник", "Скиталец"]) };

        Assert.Null(Run(
            new GlossaryCoverageCheck(),
            Subject("Скиталец пошёл дальше.", source: "The Wanderer walked on.", glossary: glossary)));
    }

    [Fact]
    public void Enforces_a_term_only_where_the_link_uses_it()
    {
        var glossary = new GlossaryEntry[] { new("Wanderer", ["Странник"]) };

        Assert.Null(Run(new GlossaryCoverageCheck(), Subject("Дорога была длинной.", glossary: glossary)));
    }

    [Fact]
    public void Does_not_let_a_longer_word_stand_in_for_the_term()
    {
        var glossary = new GlossaryEntry[] { new("mushroom", ["гриб"]) };

        Assert.NotNull(Run(
            new GlossaryCoverageCheck(),
            Subject("Грибочек вырос.", source: "A mushroom grew.", glossary: glossary)));
    }

    [Fact]
    public void Binds_nobody_with_a_term_that_waits_for_approval()
    {
        var glossary = new GlossaryEntry[] { new("Wanderer", ["Странник"], Approved: false) };

        Assert.Null(Run(
            new GlossaryCoverageCheck(),
            Subject("Бродяга пошёл дальше.", source: "The Wanderer walked on.", glossary: glossary)));
    }
}
