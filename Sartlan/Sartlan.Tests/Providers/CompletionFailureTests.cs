using Sartlan.Application.Data.Providers;

namespace Sartlan.Tests.Providers;

public class CompletionFailureTests
{
    [Theory]
    [InlineData(CompletionFailure.Unreachable)]
    [InlineData(CompletionFailure.Timeout)]
    [InlineData(CompletionFailure.Empty)]
    public void Repeats_only_a_request_that_never_got_an_answer(string code)
    {
        Assert.True(CompletionFailure.IsRetryable(code));
    }

    [Theory]
    [InlineData("model_server_error")]
    [InlineData("empty_url")]
    [InlineData(CompletionFailure.Cancelled)]
    [InlineData("")]
    public void Does_not_repeat_a_request_the_server_answered_or_the_reader_stopped(string code)
    {
        Assert.False(CompletionFailure.IsRetryable(code));
    }
}
