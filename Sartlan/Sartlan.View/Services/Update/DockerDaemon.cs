using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Sartlan.Application.DTOs.Updates;
using Sartlan.Application.Modules.Updates;

namespace Sartlan.View.Services.Update;

// A hand-rolled client for the Docker Engine HTTP API over its unix socket — no SDK, no package
// (docs/adr/0018). It does exactly this: look at this very container to learn where the
// repository and the socket live on the host, list the service's one-shot containers, run one,
// wait for it, read its log and throw it away.
public sealed class DockerDaemon
{
    private readonly UpdateSettings settings;
    private readonly HttpClient http;

    public DockerDaemon(UpdateSettings settings)
    {
        this.settings = settings;

        http = new HttpClient(new SocketsHttpHandler
        {
            ConnectCallback = async (context, cancellationToken) =>
            {
                // The socket must be AF_UNIX itself: an AF_INET socket rejects a unix endpoint
                // (the old Windows-era trick no longer connects on .NET 10 on Linux).
                var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
                await socket.ConnectAsync(new UnixDomainSocketEndPoint(settings.SocketPath), cancellationToken);
                return new NetworkStream(socket, ownsSocket: true);
            }
        })
        {
            // Every call passes a bare path, so the client needs a base to turn it into a URI;
            // the authority is never dialed — the handler always connects to the socket.
            BaseAddress = new Uri("http://docker"),
            // The daemon speaks HTTP/1.1 only: the .NET default of HTTP/2 over cleartext gets a 505.
            DefaultRequestVersion = HttpVersion.Version11,
            DefaultVersionPolicy = HttpVersionPolicy.RequestVersionOrLower,
            // The daemon answers instantly; a long request would only be a stuck container.
            Timeout = TimeSpan.FromSeconds(20)
        };
    }

    public bool Available => File.Exists(settings.SocketPath);

    // This container's own record: where compose put the host's repository checkout. The bind's
    // source is a host path, and that is the only way this process can learn it.
    public async Task<string?> FindRepoDir(CancellationToken cancellationToken)
    {
        var self = await GetJson($"/containers/{Environment.MachineName}/json", cancellationToken);
        if (self is null)
        {
            return null;
        }

        var dataMount = FindBindSource(self.RootElement, "/app/data");
        self.Dispose();

        // compose binds ./data — its host folder sits inside the very checkout to pull.
        return dataMount is null ? null : UpdateHost.HostDirectoryOf(dataMount);
    }

    // The newest run container of the given kind, running or finished: name, state and the tail
    // of its log. Kind is an UpdateNamePrefix/CheckNamePrefix style prefix.
    public async Task<UpdateRunDto?> DescribeLatestRun(string prefix, CancellationToken cancellationToken)
    {
        var entries = await ListRuns(prefix, cancellationToken);
        if (entries.Count == 0)
        {
            return null;
        }

        var entry = entries.OrderByDescending(e => e.Created).First();
        var id = entry.Id;

        var state = "created";
        int? exitCode = null;
        DateTimeOffset? startedAt = null;

        using (var inspect = await GetJson($"/containers/{id}/json", cancellationToken))
        {
            if (inspect?.RootElement.TryGetProperty("State", out var containerState) == true)
            {
                startedAt = ParseStamp(ReadString(containerState, "StartedAt"));
                exitCode = containerState.TryGetProperty("ExitCode", out var code) && code.TryGetInt32(out var value)
                    ? value
                    : null;

                state = ReadString(containerState, "Status") switch
                {
                    "running" or "restarting" => "running",
                    "exited" => exitCode == 0 ? "succeeded" : "failed",
                    _ => state
                };
            }
        }

        return new UpdateRunDto(
            FirstName(entry.Element) ?? id,
            state,
            exitCode,
            startedAt,
            UpdateHost.RedactCredentials(await ReadLog(id, 60, cancellationToken)));
    }

    public async Task<string?> FindRunningId(string prefix, CancellationToken cancellationToken)
    {
        var entries = await ListRuns(prefix, cancellationToken);
        return entries.FirstOrDefault(e => ReadString(e.Element, "State") == "running").Id;
    }

    // Finished one-shots of this kind — check containers pile up by the second otherwise.
    public async Task<List<string>> ListFinishedRunIds(string prefix, CancellationToken cancellationToken)
    {
        var entries = await ListRuns(prefix, cancellationToken);
        return entries
            .Where(e => ReadString(e.Element, "State") is not "running" and not "restarting")
            .Select(e => e.Id)
            .ToList();
    }

    // One-shot container of the updater image: the checkout mounted at the same absolute path it
    // has on the host, so the compose run inside it resolves its relative bind mounts to the
    // real host folders. Update and check modes differ only by name and environment.
    public async Task<string?> CreateRun(string name, IReadOnlyList<string> env, string repoDir, CancellationToken cancellationToken)
    {
        var body = new
        {
            Image = settings.UpdaterImage,
            Env = env,
            Labels = new Dictionary<string, string> { ["sartlan.update"] = "1" },
            HostConfig = new
            {
                Binds = new List<string> { $"{repoDir}:{repoDir}", $"{settings.SocketPath}:{settings.SocketPath}" },
                AutoRemove = false,
                NetworkMode = "bridge"
            }
        };

        var created = await PostJson($"/containers/create?name={Uri.EscapeDataString(name)}", body, cancellationToken);
        if (created is null)
        {
            return null;
        }

        var id = ReadString(created.RootElement, "Id");
        created.Dispose();
        if (id is null)
        {
            return null;
        }

        // start answers 204 with no body — only the status code matters.
        return (await Post($"/containers/{id}/start", null, cancellationToken)).Ok ? id : null;
    }

    // Poll the container record until it stops; the exit code, or null when it never did inside
    // the wait. The check run is seconds — a long wait means the fetch or the daemon is sick.
    public async Task<int?> WaitExit(string id, TimeSpan wait, CancellationToken cancellationToken)
    {
        var until = DateTime.UtcNow + wait;
        while (DateTime.UtcNow < until)
        {
            using var inspect = await GetJson($"/containers/{id}/json", cancellationToken);
            if (inspect?.RootElement.TryGetProperty("State", out var state) == true)
            {
                var status = ReadString(state, "Status");
                if (status is "exited" or "dead")
                {
                    return state.TryGetProperty("ExitCode", out var code) && code.TryGetInt32(out var value)
                        ? value
                        : null;
                }
            }

            await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
        }

        return null;
    }

    // Throw a finished one-shot away; a leftover is not worth a failed call.
    public async Task Remove(string id, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.DeleteAsync($"/containers/{id}?v=0", cancellationToken);
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException)
        {
        }
    }

    public async Task<string> ReadLog(string id, int tailLines, CancellationToken cancellationToken)
    {
        try
        {
            var response = await http.GetAsync($"/containers/{id}/logs?stdout=1&stderr=1&tail={tailLines}", cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return string.Empty;
            }

            // A non-tty log stream is framed: an 8-byte header before every chunk.
            var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            var text = new StringBuilder();
            var at = 0;
            while (at + 8 <= bytes.Length)
            {
                var size = (bytes[at + 4] << 24) | (bytes[at + 5] << 16) | (bytes[at + 6] << 8) | bytes[at + 7];
                var start = at + 8;
                text.Append(Encoding.UTF8.GetString(bytes, start, Math.Min(size, bytes.Length - start)));
                at = start + size;
            }

            // The check run prints its machine lines from the first one; a small tail would cut
            // the GV TIP off before UpdateCheck can read it.
            var tail = text.ToString();
            return tail.Length > 64000 ? tail[^64000..] : tail;
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException)
        {
            return string.Empty;
        }
    }

    private async Task<List<(JsonElement Element, string Id, long Created)>> ListRuns(string prefix, CancellationToken cancellationToken)
    {
        // The name filter is a substring match — the shared prefix is what marks these containers.
        var filters = Uri.EscapeDataString($"{{\"name\":[\"{prefix}\"]}}");

        using var document = await GetJson($"/containers/json?all=true&filters={filters}", cancellationToken);
        var result = new List<(JsonElement, string, long)>();
        if (document?.RootElement.ValueKind != JsonValueKind.Array)
        {
            return result;
        }

        foreach (var item in document.RootElement.EnumerateArray())
        {
            var id = ReadString(item, "Id");
            if (id is not null)
            {
                // Clone: the document dies when this method returns, the elements outlive it.
                result.Add((item.Clone(), id, item.TryGetProperty("Created", out var created) ? created.GetInt64() : 0));
            }
        }

        return result;
    }

    private async Task<JsonDocument?> GetJson(string path, CancellationToken cancellationToken)
    {
        try
        {
            var response = await http.GetAsync(path, cancellationToken);
            return response.IsSuccessStatusCode
                ? JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken))
                : null;
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or JsonException)
        {
            return null;
        }
    }

    // A POST against the daemon: success is the status code, the body is whatever the endpoint says.
    private async Task<(bool Ok, string Body)> Post(string path, object? body, CancellationToken cancellationToken)
    {
        try
        {
            using var content = body is null
                ? new StringContent(string.Empty)
                : new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

            var response = await http.PostAsync(path, content, cancellationToken);
            return (response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync(cancellationToken));
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException)
        {
            return (false, string.Empty);
        }
    }

    private async Task<JsonDocument?> PostJson(string path, object? body, CancellationToken cancellationToken)
    {
        var (ok, text) = await Post(path, body, cancellationToken);
        if (!ok)
        {
            return null;
        }

        try
        {
            return JsonDocument.Parse(text);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? FindBindSource(JsonElement inspect, string destination)
    {
        if (inspect.TryGetProperty("HostConfig", out var hostConfig) &&
            hostConfig.TryGetProperty("Binds", out var binds) &&
            binds.ValueKind == JsonValueKind.Array)
        {
            foreach (var bind in binds.EnumerateArray())
            {
                var parsed = UpdateHost.ParseBind(bind.GetString());
                if (parsed?.Destination == destination)
                {
                    return parsed.Value.Source;
                }
            }
        }

        return null;
    }

    private static string? FirstName(JsonElement listed)
    {
        if (listed.TryGetProperty("Names", out var names) && names.ValueKind == JsonValueKind.Array)
        {
            foreach (var name in names.EnumerateArray())
            {
                return name.GetString()?.TrimStart('/');
            }
        }

        return null;
    }

    private static string? ReadString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    // Docker stamps nanoseconds; DateTimeOffset understands only seven fractional digits.
    private static DateTimeOffset? ParseStamp(string? stamp)
    {
        if (stamp is null || stamp.StartsWith("0001-01-01"))
        {
            return null;
        }

        return DateTimeOffset.TryParse(stamp, out var parsed)
            ? parsed
            : DateTimeOffset.TryParse(Regex.Replace(stamp, @"[.,]\d+", string.Empty), out var trimmed)
                ? trimmed
                : null;
    }
}
