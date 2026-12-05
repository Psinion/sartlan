using Sartlan.Application.Validation;

namespace Sartlan.Tests.Validation;

public class SwitchedOffChecksTests
{
    [Fact]
    public void Reads_the_codes_a_project_stopped()
    {
        Assert.Equal(["length_ratio", "sentence_count"], SwitchedOffChecks.Read("""["length_ratio","sentence_count"]"""));
    }

    [Fact]
    public void Reads_nothing_from_a_column_that_is_not_a_list_of_codes()
    {
        Assert.Empty(SwitchedOffChecks.Read("length_ratio"));
        Assert.Empty(SwitchedOffChecks.Read(null));
        Assert.Empty(SwitchedOffChecks.Read("[]"));
    }

    [Fact]
    public void Writes_nothing_when_nothing_is_switched_off()
    {
        Assert.Null(SwitchedOffChecks.Write(null));
        Assert.Null(SwitchedOffChecks.Write([]));
        Assert.Null(SwitchedOffChecks.Write(["  "]));
    }

    [Fact]
    public void Writes_each_code_once()
    {
        var stored = SwitchedOffChecks.Write(["length_ratio", "length_ratio", "truncated"]);

        Assert.Equal(["length_ratio", "truncated"], SwitchedOffChecks.Read(stored));
    }
}
