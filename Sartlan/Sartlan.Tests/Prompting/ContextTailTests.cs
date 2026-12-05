using Sartlan.Application.Prompting;
using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Tests.Prompting;

public class ContextTailTests
{
    private static ChainLink Link(string original, string? translate, int orderIndex = 0)
        => new()
        {
            ProjectId = 1,
            OrderIndex = orderIndex,
            Original = original,
            Translate = translate
        };

    [Fact]
    public void Carries_nothing_without_a_predecessor()
    {
        Assert.Null(ContextTail.Render(null, 4000));
    }

    [Fact]
    public void Carries_nothing_when_the_budget_is_zero()
    {
        var predecessor = Link("Первый абзац исходника.", "Первый абзац перевода.");

        Assert.Null(ContextTail.Render(predecessor, 0));
        Assert.Null(ContextTail.Render(predecessor, -1));
    }

    [Fact]
    public void Carries_the_link_without_a_translation_as_source_only()
    {
        var block = ContextTail.Render(Link("Первый абзац исходника.", null), 4000);

        Assert.NotNull(block);
        Assert.Contains("<previous_source>", block);
        Assert.Contains("Первый абзац исходника.", block);
        Assert.DoesNotContain("<previous_translation>", block);
    }

    [Fact]
    public void Carries_nothing_when_the_predecessor_holds_no_text()
    {
        Assert.Null(ContextTail.Render(Link("   ", null), 4000));
    }

    [Fact]
    public void Carries_both_the_source_and_the_translation_when_they_fit()
    {
        var block = ContextTail.Render(Link("Прошлая река.", "Прошлая река осталась видна.", 3), 4000);

        Assert.NotNull(block);
        Assert.StartsWith("<context_previous>", block);
        Assert.EndsWith("</context_previous>", block);
        Assert.Contains("Прошлая река.", block);
        Assert.Contains("Прошлая река осталась видна.", block);
    }

    [Fact]
    public void Keeps_the_end_of_a_tail_that_is_too_long()
    {
        var original = string.Concat(Enumerable.Repeat("а", 30));
        var translation = "Начало, " + string.Concat(Enumerable.Repeat("б", 60));

        var block = ContextTail.Render(Link(original, translation), 40);

        Assert.NotNull(block);
        Assert.Contains(string.Concat(Enumerable.Repeat("б", 40)), block);
        Assert.DoesNotContain("Начало", block);
    }

    [Fact]
    public void Starts_a_trimmed_tail_at_the_next_line()
    {
        var translation = "Первая строка, потерянная.\nВторая строка, которую надо оставить.";

        var block = ContextTail.Render(Link("Исходник.", translation), 40);

        Assert.NotNull(block);
        Assert.Contains("Вторая строка, которую надо оставить.", block);
        Assert.DoesNotContain("Первая строка", block);
    }

    [Fact]
    public void Gives_the_budget_to_the_translation_before_the_source()
    {
        var block = ContextTail.Render(Link("Исходник предыдущего звена.", "Перевод предыдущего звена."), 31);

        Assert.NotNull(block);
        Assert.Contains("Перевод предыдущего звена.", block);
        Assert.DoesNotContain("<previous_source>", block);
    }

    [Fact]
    public void Drops_a_source_that_no_longer_fits_next_to_the_translation()
    {
        var block = ContextTail.Render(Link(new string('а', 30), new string('б', 30)), 50);

        Assert.NotNull(block);
        Assert.Contains(new string('б', 30), block);
        Assert.DoesNotContain("<previous_source>", block);
    }
}
