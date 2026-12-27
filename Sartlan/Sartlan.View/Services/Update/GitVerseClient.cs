using System.Text.Json;
using Sartlan.Application.DTOs.Updates;

namespace Sartlan.View.Services.Update;

// GitVerse's public API speaks GitHub's shapes: GET /repos/{owner}/{repo}/commits with a Bearer
// token, newest first. A null answer just means "GitVerse did not answer in shape" — the Update
// page degrades to showing what it knows instead of failing.
public sealed class GitVerseClient
{
    private readonly HttpClient http;
    private readonly UpdateSettings settings;

    public GitVerseClient(UpdateSettings settings, HttpClient? http = null)
    {
        this.settings = settings;
        this.http = http ?? new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
    }

    public async Task<List<UpdateCommitDto>?> GetCommits(CancellationToken cancellationToken = default)
    {
        var url = $"{settings.ApiBase}/repos/{settings.Repo}/commits?sha={Uri.EscapeDataString(settings.Branch)}&per_page=30";

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.TryAddWithoutValidation("Authorization", $"Bearer {settings.Token}");
        request.Headers.TryAddWithoutValidation("Accept", "application/vnd.gitverse.object+json;version=latest");

        try
        {
            using var response = await http.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            var commits = new List<UpdateCommitDto>();
            foreach (var item in document.RootElement.EnumerateArray())
            {
                var sha = ReadString(item, "sha");
                if (sha is null)
                {
                    continue;
                }

                // GitHub's shape nests the message and the author under "commit"; be forgiving
                // about what GitVerse leaves out.
                var commit = item.TryGetProperty("commit", out var c) ? c : item;
                var author = commit.TryGetProperty("author", out var a) ? a : commit;

                commits.Add(new UpdateCommitDto(
                    sha,
                    ReadString(commit, "message") ?? string.Empty,
                    ReadString(author, "name") ?? string.Empty,
                    DateTimeOffset.TryParse(ReadString(author, "date"), out var date) ? date : DateTimeOffset.MinValue));
            }

            return commits;
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or JsonException)
        {
            return null;
        }
    }

    private static string? ReadString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
