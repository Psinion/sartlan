namespace Sartlan.Application.DTOs.Updates;

// What the person sees in the Update page: the commit the service runs on, what the watched
// branch has on top of it, and how the last (or current) update run went.
public record UpdateStatusDto
{
    // The update machinery works only in the container, with the token configured and the
    // Docker socket mounted; in dev it is simply off.
    public bool Configured { get; init; }

    // The commit this image was built from; "unknown" when version.txt was not baked in.
    public string CurrentSha { get; init; } = "unknown";

    // The newest commit of the watched branch as of the last check; null when no check has
    // answered yet. The check is the updater image in check mode — plain git, no API.
    public string? LatestSha { get; init; }

    // When the last check answered; null when the server has not checked since it started.
    public DateTimeOffset? CheckedAt { get; init; }

    // How many commits stand between the running one and the newest; null when not computable
    // (unknown running version, or the running commit is not in the fetched history).
    public int? CommitsBehind { get; init; }

    // The commits the person would get, newest first — empty when up to date.
    public List<UpdateCommitDto> NewCommits { get; init; } = [];

    // The updater container right now: the one running, or the last finished one.
    public UpdateRunDto? Update { get; init; }
}

public record UpdateCommitDto(string Sha, string Message, string Author, DateTimeOffset Date)
{
}

public record UpdateRunDto(string Name, string State, int? ExitCode, DateTimeOffset? StartedAt, string LogTail)
{
}
