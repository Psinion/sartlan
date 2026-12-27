using Sartlan.Application.GameText;
using Sartlan.Domain.Entities.Projects;
using Xunit;

namespace Sartlan.Tests.GameText;

public class GametextDedupTests
{
    private static TextEntry Line(long id, long order, string source, string? reference = null)
        => new()
        {
            Id = id,
            ProjectId = 1,
            ExternalId = $"line-{id}",
            OrderIndex = order,
            Sources = GametextSources.Write(reference is null
                ? new Dictionary<string, string> { ["en"] = source }
                : new Dictionary<string, string> { ["en"] = source, ["zh"] = reference })
        };

    [Fact]
    public void The_earliest_line_of_a_group_leads_and_the_rest_point_at_it()
    {
        var entries = new List<TextEntry>
        {
            Line(3, 30, "Wait for me."),
            Line(1, 10, "Wait for me."),
            Line(2, 20, "Let's go.")
        };

        var result = GametextDedup.Assign(entries, "en", null);

        Assert.Equal(1, result.Collapsed);
        Assert.Equal(1, entries.Single(entry => entry.Id == 1).Id);
        Assert.Null(entries.Single(entry => entry.Id == 1).DuplicateOfId);
        Assert.Equal(1, entries.Single(entry => entry.Id == 3).DuplicateOfId);
    }

    [Fact]
    public void A_fresh_copy_of_an_already_translated_line_is_filled_at_import()
    {
        var leader = Line(1, 10, "Wait for me.");
        leader.Translation = "Подожди меня.";
        leader.DraftTranslation = "Подожди меня.";
        leader.Status = Domain.Enums.TextEntryStatus.Completed;

        var fresh = Line(2, 20, "Wait for me.");

        var result = GametextDedup.Assign(new List<TextEntry> { leader, fresh }, "en", null);

        Assert.Equal(1, result.Collapsed);
        Assert.Equal(1, result.Filled);
        Assert.Equal("Подожди меня.", fresh.Translation);
        Assert.Equal(Domain.Enums.TextEntryStatus.Completed, fresh.Status);
    }

    [Fact]
    public void The_same_english_over_a_different_original_is_not_the_same_line()
    {
        var first = Line(1, 10, "Spring.", "春");
        var second = Line(2, 20, "Spring.", "泉");

        var result = GametextDedup.Assign(new List<TextEntry> { first, second }, "en", "zh");

        Assert.Equal(0, result.Collapsed);
        Assert.Null(second.DuplicateOfId);
    }

    [Fact]
    public void The_same_english_over_the_same_original_still_collapses()
    {
        var first = Line(1, 10, "Spring.", "春");
        var second = Line(2, 20, "Spring.", "春");

        var result = GametextDedup.Assign(new List<TextEntry> { first, second }, "en", "zh");

        Assert.Equal(1, result.Collapsed);
        Assert.Equal(1, second.DuplicateOfId);
    }

    [Fact]
    public void A_line_a_person_collapsed_earlier_stays_collapsed()
    {
        var leader = Line(1, 10, "Wait for me.");
        var follower = Line(2, 20, "Wait for me.");
        follower.DuplicateOfId = 1;

        var result = GametextDedup.Assign(new List<TextEntry> { leader, follower }, "en", null);

        Assert.Equal(0, result.Collapsed);
        Assert.Equal(1, follower.DuplicateOfId);
    }
}
