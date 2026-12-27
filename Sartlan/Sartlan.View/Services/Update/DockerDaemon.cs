using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Sartlan.Application.DTOs.Updates;
using Sartlan.Application.Modules.Updates;

namespace Sartlan.View.Services.Update;

// A hand-rolled client for the Docker Engine HTTP API over its unix socket — no SDK, no package
// (docs/adr/0018). It does exactly four things: look at this very container to learn where the
// repository and the socket live on the host, list updater containers, run one, and read its log.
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
                var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.IP);
                await socket.ConnectAsync(new UnixDomainSocketEndPoint(settings.SocketPath), cancellationToken);
                return new NetworkStream(socket, ownsSocket: true);
            }
        })
        {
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

    // The newest updater container, running or finished: name, state and the tail of its log.
    public async Task<UpdateRunDto?> DescribeLatestUpdater(CancellationToken cancellationToken)
    {
        var entries = await ListUpdaters(cancellationToken);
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
            UpdateHost.RedactCredentials(await TailLog(id, cancellationToken)));
    }

    public async Task<string?> FindRunningUpdaterId(CancellationToken cancellationToken)
    {
        var entries = await ListUpdaters(cancellationToken);
        return entries.FirstOrDefault(e => ReadString(e.Element, "State") == "running").Id;
    }

    // One-shot updater: the checkout mounted at the same absolute path it has on the host, so the
    // compose run inside it resolves its relative bind mounts to the real host folders.
    public async Task<string?> CreateUpdater(string name, IReadOnlyList<string> env, string repoDir, CancellationToken cancellationToken)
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

        return id is not null && await PostJson($"/containers/{id}/start", null, cancellationToken) is not null ? id : null;
    }

    private async Task<List<(JsonElement Element, string Id, long Created)>> ListUpdaters(CancellationToken cancellationToken)
    {
        // The name filter is a substring match — the shared prefix is what marks these containers.
        var filters = Uri.EscapeDataString($"{{\"name\":[\"{settings.UpdateNamePrefix}\"]}}");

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
                result.Add((item, id, item.TryGetProperty("Created", out var created) ? created.GetInt64() : 0));
            }
        }

        return result;
    }

    private async Task<string> TailLog(string id, CancellationToken cancellationToken)
    {
        try
        {
            var response = await http.GetAsync($"/containers/{id}/logs?stdout=1&stderr=1&tail=60", cancellationToken);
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

            var tail = text.ToString();
            return tail.Length > 4000 ? tail[^4000..] : tail;
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException)
        {
            return string.Empty;
        }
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

    private async Task<JsonDocument?> PostJson(string path, object? body, CancellationToken cancellationToken)
    {
        try
        {
            using var content = body is null
                ? new StringContent(string.Empty)
                : new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

            var response = await http.PostAsync(path, content, cancellationToken);
            return response.IsSuccessStatusCode
                ? JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken))
                : null;
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or JsonException)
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
