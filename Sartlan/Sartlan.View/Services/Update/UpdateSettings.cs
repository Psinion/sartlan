using Microsoft.Extensions.Configuration;

namespace Sartlan.View.Services.Update;

// Where to fetch the code from and where the daemon answers. Everything comes from the
// environment (compose sets it); nothing about updating is app data, so nothing lives in the
// database — see docs/adr/0018.
public sealed class UpdateSettings
{
    public const string DefaultApi = "https://api.gitverse.ru";

    public UpdateSettings(IConfiguration configuration)
    {
        // Flat keys, exactly the environment names compose sets — no section, no surprises.
        ApiBase = configuration.GetValue("GITVERSE_API", DefaultApi);
        Repo = configuration.GetValue<string>("GITVERSE_REPO") ?? string.Empty;
        Branch = configuration.GetValue("GITVERSE_BRANCH", "main");
        Token = configuration.GetValue<string>("GITVERSE_TOKEN") ?? string.Empty;
        SocketPath = configuration.GetValue("DOCKER_SOCKET", "/var/run/docker.sock");
        UpdaterImage = configuration.GetValue("SARTLAN_UPDATER_IMAGE", "sartlan-updater");
    }

    public string ApiBase { get; }

    // "owner/repo" on GitVerse, watched branch; empty Repo switches the whole feature off.
    public string Repo { get; }
    public string Branch { get; }
    public string Token { get; }

    public string SocketPath { get; }
    public string UpdaterImage { get; }

    // Updater containers are named by this prefix — the one signal that finds them again.
    public string UpdateNamePrefix { get; } = "sartlan-update-";

    public bool Ready => Repo.Length > 0 && Token.Length > 0;

    // Anonymous fetch first: a public repo needs no secret in a URL that rides in a container's
    // environment. The token URL is only the retry, and the token is read-only by contract.
    public string GitPlainUrl => $"https://gitverse.ru/{Repo}.git";

    public string GitTokenUrl => $"https://oauth2:{Token}@gitverse.ru/{Repo}.git";
}
