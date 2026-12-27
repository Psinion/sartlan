using Sartlan.Application.DTOs.Updates;

namespace Sartlan.Application.Modules.Updates;

// Where the running commit sits in the branch history decides what the person is offered.
// Pure so the arithmetic is testable without a daemon or an HTTP call.
public static class UpdateCommits
{
    // When the running commit cannot be matched, show this many newest ones rather than nothing.
    public const int UnknownVersionPreview = 10;

    // The commits newer than the running one, newest first. Null count means "not computable":
    // the running version is unknown or absent from the fetched history — then a newest-first
    // preview is shown instead, and the button is up to the person to judge.
    public static (int? Count, List<UpdateCommitDto> List) Behind(IReadOnlyList<UpdateCommitDto> newestFirst, string currentSha)
    {
        if (string.IsNullOrWhiteSpace(currentSha) || currentSha == "unknown")
        {
            return (null, newestFirst.Take(UnknownVersionPreview).ToList());
        }

        var at = 0;
        while (at < newestFirst.Count && !string.Equals(newestFirst[at].Sha, currentSha, StringComparison.OrdinalIgnoreCase))
        {
            at += 1;
        }

        if (at == newestFirst.Count)
        {
            // The running commit is older than the fetched window, or not on this branch.
            return (null, newestFirst.Take(UnknownVersionPreview).ToList());
        }

        return (at, newestFirst.Take(at).ToList());
    }
}
