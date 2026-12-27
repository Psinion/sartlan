using Sartlan.Application.DTOs.Updates;
using Sartlan.Application.Modules.Updates;
using Sartlan.Application.Modules.Updates.Commands;
using Sartlan.Application.Modules.Updates.Queries;
using Sartlan.Application.OperationResults;

namespace Sartlan.View.Services.Update;

// The whole self-update story (docs/adr/0018): where the service stands, what the watched branch
// has on top, and how an update gets started. Both reading the branch and rebuilding happen in
// one-shot containers of the updater image — the service cannot rebuild the image it runs from,
// and GitVerse's API asks for a token even for a public repo, so plain git answers both. Nothing
// here waits for the rebuild itself.
public sealed class SelfUpdateService
{
    private readonly UpdateSettings settings;
    private readonly DockerDaemon docker;

    // What the last check found, kept in memory only: after a restart the page simply asks again.
    private readonly object gate = new();
    private int checking;
    private List<UpdateCommitDto>? checkedCommits;
    private string? checkedTip;
    private DateTimeOffset? checkedAt;

    public SelfUpdateService(UpdateSettings settings, DockerDaemon docker)
    {
        this.settings = settings;
        this.docker = docker;
    }

    public async Task<OperationResult<UpdateStatusDto>> GetStatus(GetUpdateStatusQuery query, CancellationToken cancellationToken)
    {
        var currentSha = ReadCurrentSha();
        var update = docker.Available ? await docker.DescribeLatestRun(settings.UpdateNamePrefix, cancellationToken) : null;

        List<UpdateCommitDto> commits;
        string? tip;
        DateTimeOffset? at;
        lock (gate)
        {
            commits = checkedCommits ?? [];
            tip = checkedTip;
            at = checkedAt;
        }

        var (count, list) = commits.Count > 0
            ? UpdateCommits.Behind(commits, currentSha)
            : (null, new List<UpdateCommitDto>());

        return new UpdateStatusDto
        {
            Configured = settings.Ready && docker.Available,
            CurrentSha = currentSha,
            LatestSha = tip,
            CheckedAt = at,
            CommitsBehind = count,
            NewCommits = list,
            Update = update
        };
    }

    // Fetch the branch and list its newest commits — the updater image in check mode, so the
    // answer comes from the same git transport the update itself will later use. Seconds long.
    public async Task<OperationResult<UpdateStatusDto>> Check(CheckUpdateCommand command, CancellationToken cancellationToken)
    {
        if (!settings.Ready)
        {
            return OperationError.Failure("update_not_configured",
                "Обновления не настроены: задайте GITVERSE_REPO в .env рядом с compose.yaml.");
        }

        if (!docker.Available)
        {
            return OperationError.Failure("docker_unavailable", "Docker-сокет не примонтирован — проверка доступна только в контейнере.");
        }

        if (Interlocked.CompareExchange(ref checking, 1, 0) != 0)
        {
            return OperationError.Failure("check_running", "Проверка уже идёт — дождитесь её.");
        }

        try
        {
            return await RunCheck(cancellationToken);
        }
        finally
        {
            Interlocked.Exchange(ref checking, 0);
        }
    }

    private async Task<OperationResult<UpdateStatusDto>> RunCheck(CancellationToken cancellationToken)
    {
        bool fresh;
        lock (gate)
        {
            // The page reloads its status from several places at once; a check from the last
            // seconds answers already, no second container needed.
            fresh = checkedAt > DateTimeOffset.UtcNow - TimeSpan.FromSeconds(10);
        }

        if (fresh)
        {
            return await GetStatus(new GetUpdateStatusQuery(), cancellationToken);
        }

        var repoDir = await docker.FindRepoDir(cancellationToken);
        if (repoDir is null)
        {
            return OperationError.Failure("repo_mount_missing",
                "Сервер не нашёл, где на хосте лежит checkout: проверка работает, когда ./data примонтирован из репозитория.");
        }

        if (await docker.FindRunningId(settings.CheckNamePrefix, cancellationToken) is not null)
        {
            return OperationError.Failure("check_running", "Проверка уже идёт — дождитесь, пока она закончится.");
        }

        var name = settings.CheckNamePrefix + DateTime.UtcNow.ToString("yyyyMMddHHmmss");

        var id = await docker.CreateRun(
            name,
            new List<string>
            {
                "MODE=check",
                $"REPO_DIR={repoDir}",
                $"GIT_BRANCH={settings.Branch}",
                $"GIT_URL_PLAIN={settings.GitPlainUrl}",
                // The token URL rides only as the retry for a private checkout; the container's
                // log redacts credentials anyway.
                $"GIT_URL_TOKEN={settings.GitTokenUrl}"
            },
            repoDir,
            cancellationToken);

        if (id is null)
        {
            return OperationError.Failure("updater_missing",
                $"Образ {settings.UpdaterImage} не собран — выполните один раз docker build -t {settings.UpdaterImage} updater/ на сервере.");
        }

        try
        {
            var exit = await docker.WaitExit(id, TimeSpan.FromSeconds(120), cancellationToken);
            var log = await docker.ReadLog(id, 200, cancellationToken);
            var (tip, commits) = UpdateCheck.Parse(log);

            if (exit != 0 || tip is null)
            {
                return OperationError.Failure("check_failed",
                    $"Проверка не ответила (код {(exit?.ToString() ?? "?" )}). {UpdateHost.RedactCredentials(log)}");
            }

            lock (gate)
            {
                checkedCommits = commits;
                checkedTip = tip;
                checkedAt = DateTimeOffset.UtcNow;
            }
        }
        finally
        {
            await docker.Remove(id, CancellationToken.None);
            await PruneOldChecks(cancellationToken);
        }

        return await GetStatus(new GetUpdateStatusQuery(), cancellationToken);
    }
    public async Task<OperationResult<UpdateRunDto>> Start(StartUpdateCommand command, CancellationToken cancellationToken)
    {
        if (!settings.Ready)
        {
            return OperationError.Failure("update_not_configured",
                "Обновления не настроены: задайте GITVERSE_REPO в .env рядом с compose.yaml.");
        }

        if (!docker.Available)
        {
            return OperationError.Failure("docker_unavailable", "Docker-сокет не примонтирован — обновление доступно только в контейнере.");
        }

        var repoDir = await docker.FindRepoDir(cancellationToken);
        if (repoDir is null)
        {
            return OperationError.Failure("repo_mount_missing",
                "Сервер не нашёл, где на хосте лежит checkout: обновление работает, когда ./data примонтирован из репозитория.");
        }

        if (await docker.FindRunningId(settings.UpdateNamePrefix, cancellationToken) is not null)
        {
            return OperationError.Failure("update_running", "Обновление уже идёт — дождитесь, пока оно закончится.");
        }

        var name = settings.UpdateNamePrefix + DateTime.UtcNow.ToString("yyyyMMddHHmmss");

        var id = await docker.CreateRun(
            name,
            new List<string>
            {
                "MODE=update",
                $"REPO_DIR={repoDir}",
                $"GIT_BRANCH={settings.Branch}",
                $"GIT_URL_PLAIN={settings.GitPlainUrl}",
                // The token URL rides only as the retry for a private checkout; the updater's
                // log redacts credentials anyway.
                $"GIT_URL_TOKEN={settings.GitTokenUrl}",
                $"UPDATER_IMAGE={settings.UpdaterImage}"
            },
            repoDir,
            cancellationToken);

        if (id is null)
        {
            return OperationError.Failure("updater_missing",
                $"Образ {settings.UpdaterImage} не собран — выполните один раз docker build -t {settings.UpdaterImage} updater/ на сервере.");
        }

        // The check result just served its purpose: the branch moved on by a whole build.
        lock (gate)
        {
            checkedCommits = null;
            checkedTip = null;
            checkedAt = null;
        }

        return new UpdateRunDto(name, "running", null, DateTimeOffset.UtcNow, string.Empty);
    }

    // Check containers are one-shots: drop every finished one of this kind, newest kept only by
    // the caller's own Remove, so the daemon does not fill up with seconds-long containers.
    private async Task PruneOldChecks(CancellationToken cancellationToken)
    {
        if (!docker.Available)
        {
            return;
        }

        foreach (var old in await docker.ListFinishedRunIds(settings.CheckNamePrefix, cancellationToken))
        {
            await docker.Remove(old, CancellationToken.None);
        }
    }

    // The build bakes its own commit into version.txt; in dev there is none, and "unknown" is
    // exactly the honest answer.
    private static string ReadCurrentSha()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "version.txt");

        return File.Exists(path) ? File.ReadAllText(path).Trim() : "unknown";
    }
}
