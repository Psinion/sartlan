using Microsoft.Extensions.Configuration;

namespace Sartlan.View.Services.Update;

// Where to fetch the code from and where the daemon answers. Everything comes from the
// environment (compose sets it); nothing about updating is app data, so nothing lives in the
// database — see docs/adr/0018.
public sealed class UpdateSettings
{
    public UpdateSettings(IConfiguration configuration)
    {
        // Flat keys, exactly the environment names compose sets — no section, no surprises.
        Repo = configuration.GetValue<string>("GITVERSE_REPO") ?? string.Empty;
        Branch = configuration.GetValue("GITVERSE_BRANCH", "main");
        Token = configuration.GetValue<string>("GITVERSE_TOKEN") ?? string.Empty;
        SocketPath = configuration.GetValue("DOCKER_SOCKET", "/var/run/docker.sock");
        UpdaterImage = configuration.GetValue("SARTLAN_UPDATER_IMAGE", "sartlan-updater");
    }

    // "owner/repo" on GitVerse, watched branch; empty Repo switches the whole feature off.
    public string Repo { get; }
    public string Branch { get; }

    // Optional since the check reads the branch through plain git: GitVerse's API demanded a
    // token even for a public repo, so the API is gone and the token is only the fetch retry
    // for a checkout that becomes private one day.
    public string Token { get; }

    public string SocketPath { get; }
    public string UpdaterImage { get; }

    // Updater containers are named by this prefix — the one signal that finds them again.
    public string UpdateNamePrefix { get; } = "sartlan-update-";

    // Short-lived check containers carry their own prefix, so they never pose as update runs.
    public string CheckNamePrefix { get; } = "sartlan-check-";

    public bool Ready => Repo.Length > 0;

    // Anonymous fetch first: a public repo needs no secret in a URL that rides in a container's
    // environment. The token URL is only the retry, and the token is read-only by contract.
    public string GitPlainUrl => $"https://gitverse.ru/{Repo}.git";
    public string GitTokenUrl => $"https://oauth2:{Token}@gitverse.ru/{Repo}.git";
}
