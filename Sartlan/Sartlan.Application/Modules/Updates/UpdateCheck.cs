using Sartlan.Application.DTOs.Updates;

namespace Sartlan.Application.Modules.Updates;

// The check container (docs/adr/0018) answers its log in two machine lines:
//
//   GV TIP <sha>
//   GV C <sha>␟author␟iso-date␟subject
//
// where ␟ is the unit separator (%x1f) — a byte that never appears in a commit subject.
// Everything else the container prints (git noise, hints) is not a GV line and passes by.
// Parsing is pure so it is testable without a daemon.
public static class UpdateCheck
{
    public const string Marker = "GV ";
    public const char FieldSeparator = '\u001f';

    // (null, empty) means the log carried no report at all — a failed or truncated run.
    public static (string? Tip, List<UpdateCommitDto> Commits) Parse(string log)
    {
        string? tip = null;
        var commits = new List<UpdateCommitDto>();

        foreach (var line in log.Split('\n'))
        {
            if (!line.StartsWith(Marker, StringComparison.Ordinal))
            {
                continue;
            }

            var report = line[Marker.Length..];

            if (report.StartsWith("TIP ", StringComparison.Ordinal))
            {
                var sha = report[4..].Trim();
                if (sha.Length > 0)
                {
                    tip = sha;
                }

                continue;
            }

            if (!report.StartsWith("C ", StringComparison.Ordinal))
            {
                continue;
            }

            var fields = report[2..].Split(FieldSeparator);
            if (fields.Length != 4)
            {
                continue;
            }

            // An unparsable date is not worth dropping a whole commit over — the DTO carries the
            // minimum DateTimeOffset, and the page hides a date it cannot read.
            DateTimeOffset.TryParse(fields[2], out var date);
            commits.Add(new UpdateCommitDto(fields[0].Trim(), fields[3], fields[1], date));
        }

        return (tip, commits);
    }
}
