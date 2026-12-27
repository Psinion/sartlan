using Sartlan.Application.Modules.Updates;
using Xunit;

namespace Sartlan.Tests.Updates;

public class UpdateCheckTests
{
    private const char Us = '\u001f';

    [Fact]
    public void The_tip_and_the_commit_lines_come_back_as_the_report()
    {
        var log = string.Join('\n',
            "Sartlan updater: fetching main from GitVerse",
            $"GV TIP {new string('a', 40)}",
            $"GV C {new string('b', 40)}{Us}Anna{Us}2026-01-05T10:00:00+07:00{Us}Add a thing",
            $"GV C {new string('c', 40)}{Us}Борис{Us}2026-01-04T09:00:00+07:00{Us}Исправить другое");

        var (tip, commits) = UpdateCheck.Parse(log);

        Assert.Equal(new string('a', 40), tip);
        Assert.Equal(2, commits.Count);
        Assert.Equal(new string('b', 40), commits[0].Sha);
        Assert.Equal("Add a thing", commits[0].Message);
        Assert.Equal("Anna", commits[0].Author);
        Assert.Equal(2026, commits[0].Date.Year);
        Assert.Equal("Борис", commits[1].Author);
    }

    [Fact]
    public void A_log_without_report_lines_is_no_report_at_all()
    {
        var (tip, commits) = UpdateCheck.Parse("Anonymous fetch failed — retrying with the read token\nfatal: bad repository");

        Assert.Null(tip);
        Assert.Empty(commits);
    }

    [Fact]
    public void A_malformed_commit_line_is_dropped_but_the_rest_survives()
    {
        var log = $"GV TIP {new string('a', 40)}\nGV C brokenline{Us}only-two\nGV C {new string('b', 40)}{Us}Anna{Us}not-a-date{Us}kept";

        var (tip, commits) = UpdateCheck.Parse(log);

        Assert.NotNull(tip);
        Assert.Single(commits);
        Assert.Equal("kept", commits[0].Message);
    }

    [Fact]
    public void An_unparsable_date_does_not_hide_a_real_commit()
    {
        var (tip, commits) = UpdateCheck.Parse($"GV C {new string('b', 40)}{Us}Anna{Us}yesterday{Us}kept");

        Assert.Null(tip);
        Assert.Single(commits);
        Assert.Equal(DateTimeOffset.MinValue, commits[0].Date);
    }

    [Fact]
    public void A_subject_carrying_a_tab_or_a_percent_needs_no_escaping()
    {
        var log = $"GV TIP {new string('a', 40)}\nGV C {new string('b', 40)}{Us}Anna{Us}2026-01-05T10:00:00+07:00{Us}fix 100% of\ttabs";

        var (_, commits) = UpdateCheck.Parse(log);

        Assert.Equal("fix 100% of\ttabs", commits[0].Message);
    }
}
