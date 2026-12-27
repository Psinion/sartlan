using Sartlan.Application.DTOs.Updates;
using Sartlan.Application.Modules.Updates;
using Sartlan.Application.Modules.Updates.Commands;
using Sartlan.Application.Modules.Updates.Queries;
using Sartlan.Application.OperationResults;

namespace Sartlan.View.Services.Update;

// The whole self-update story (docs/adr/0018): where the service stands, what GitVerse has on
// top, and how an update gets started. The rebuilding itself happens in a one-shot updater
// container — the service cannot rebuild the image it is running from — so nothing here waits.
public sealed class SelfUpdateService
{
    private readonly UpdateSettings settings;
    private readonly GitVerseClient gitVerse;
    private readonly DockerDaemon docker;

    public SelfUpdateService(UpdateSettings settings, GitVerseClient gitVerse, DockerDaemon docker)
    {
        this.settings = settings;
        this.gitVerse = gitVerse;
        this.docker = docker;
    }

    public async Task<OperationResult<UpdateStatusDto>> GetStatus(GetUpdateStatusQuery query, CancellationToken cancellationToken)
    {
        var currentSha = ReadCurrentSha();
        var update = docker.Available ? await docker.DescribeLatestUpdater(cancellationToken) : null;

        // GitVerse is worth asking only with a token; without one the page is a notice, not a list.
        var commits = settings.Ready ? await gitVerse.GetCommits(cancellationToken) : null;
        var (count, list) = commits is { Count: > 0 }
            ? UpdateCommits.Behind(commits, currentSha)
            : (null, new List<UpdateCommitDto>());

        return new UpdateStatusDto
        {
            Configured = settings.Ready && docker.Available,
            CurrentSha = currentSha,
            LatestSha = commits is { Count: > 0 } ? commits[0].Sha : null,
            CommitsBehind = count,
            NewCommits = list,
            Update = update
        };
    }

    public async Task<OperationResult<UpdateRunDto>> Start(StartUpdateCommand command, CancellationToken cancellationToken)
    {
        if (!settings.Ready)
        {
            return OperationError.Failure("update_not_configured",
                "Интеграция с GitVerse не настроена: задайте GITVERSE_TOKEN и GITVERSE_REPO в .env рядом с compose.yaml.");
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

        if (await docker.FindRunningUpdaterId(cancellationToken) is not null)
        {
            return OperationError.Failure("update_running", "Обновление уже идёт — дождитесь, пока оно закончится.");
        }

        var name = settings.UpdateNamePrefix + DateTime.UtcNow.ToString("yyyyMMddHHmmss");

        var id = await docker.CreateUpdater(
            name,
            new List<string>
            {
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

        return id is null
            ? OperationError.Failure("updater_missing",
                $"Образ {settings.UpdaterImage} не собран — выполните один раз docker build -t {settings.UpdaterImage} updater/ на сервере.")
            : new UpdateRunDto(name, "running", null, DateTimeOffset.UtcNow, string.Empty);
    }

    // The build bakes its own commit into version.txt; in dev there is none, and "unknown" is
    // exactly the honest answer.
    private static string ReadCurrentSha()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "version.txt");

        return File.Exists(path) ? File.ReadAllText(path).Trim() : "unknown";
    }
}
