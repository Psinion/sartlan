using Sartlan.Application.DTOs.Updates;
using Sartlan.Application.Modules.Updates;
using Xunit;

namespace Sartlan.Tests.Updates;

public class UpdateCommitsTests
{
    private static List<UpdateCommitDto> Branch(int count)
        => Enumerable.Range(0, count)
            .Select(at => new UpdateCommitDto(at.ToString().PadLeft(40, '0'), $"commit {at}", "author", DateTimeOffset.UtcNow))
            .ToList();

    [Fact]
    public void The_running_commit_at_the_head_leaves_nothing_to_offer()
    {
        var commits = Branch(5);

        var (count, list) = UpdateCommits.Behind(commits, commits[0].Sha);

        Assert.Equal(0, count);
        Assert.Empty(list);
    }

    [Fact]
    public void The_commits_above_the_running_one_are_offered_newest_first()
    {
        var commits = Branch(5);

        var (count, list) = UpdateCommits.Behind(commits, commits[3].Sha);

        Assert.Equal(3, count);
        Assert.Equal([commits[0].Sha, commits[1].Sha, commits[2].Sha], list.Select(commit => commit.Sha));
    }

    [Fact]
    public void A_running_commit_outside_the_fetched_window_is_not_counted_but_newest_are_shown()
    {
        var commits = Branch(5);

        var (count, list) = UpdateCommits.Behind(commits, "f".PadLeft(40, '0'));

        Assert.Null(count);
        Assert.Equal(5, list.Count);
    }

    [Fact]
    public void An_unknown_running_version_shows_a_bounded_preview_instead_of_a_count()
    {
        var (count, list) = UpdateCommits.Behind(Branch(30), "unknown");

        Assert.Null(count);
        Assert.Equal(UpdateCommits.UnknownVersionPreview, list.Count);
    }
}
