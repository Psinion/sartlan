using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Sartlan.Application.Data;
using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.GameText;
using Sartlan.Application.Modules.Projects.Commands;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Domain.Entities.Projects;
using Sartlan.Domain.Enums;

namespace Sartlan.View.Workers;

// Drives the Translation Runs the database says are Running: the Chain is translated by the server
// for itself, so closing a browser tab stops nothing. A Run left Running by a container restart is
// picked up here too — that is the whole resume story.
public class TranslationRunWorker : BackgroundService
{
    // How long a Run waits before sending the same link again after the model server or the model
    // itself failed. The tries are not counted: the person watching decides when enough is enough.
    private static readonly TimeSpan RetryPause = TimeSpan.FromSeconds(30);

    // How often the worker looks for Running rows to drive.
    private static readonly TimeSpan WatchInterval = TimeSpan.FromSeconds(2);

    private readonly IServiceScopeFactory scopeFactory;

    // The Runs this process is driving right now: one cancellation per Project, so a Stop request
    // reaches the request that is in flight instead of waiting for the next link.
    private readonly ConcurrentDictionary<long, CancellationTokenSource> driving = new();

    public TranslationRunWorker(IServiceScopeFactory scopeFactory)
    {
        this.scopeFactory = scopeFactory;
    }

    // Called after a person stopped the Run: the stored status ends the loop anyway, this only makes
    // the interruption immediate.
    public void Cancel(long projectId)
    {
        if (driving.TryGetValue(projectId, out var cancellation))
        {
            cancellation.Cancel();
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await StartMissingDrivesAsync(stoppingToken);

            try
            {
                await Task.Delay(WatchInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task StartMissingDrivesAsync(CancellationToken stoppingToken)
    {
        List<TranslationRun> runs;

        using (var scope = scopeFactory.CreateScope())
        {
            var runsRepository = scope.ServiceProvider.GetRequiredService<ITranslationRunsRepository>();

            runs = await runsRepository.GetRunningRunsAsync(stoppingToken);
        }

        foreach (var run in runs)
        {
            var projectId = run.ProjectId;

            if (driving.ContainsKey(projectId))
            {
                continue;
            }

            // Shutdown cancels the in-flight link the way a reader stopping the Run does: the
            // handler rolls it back to Pending, and the next start resumes the Run.
            var cancellation = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);

            if (driving.TryAdd(projectId, cancellation))
            {
                _ = Task.Run(() => DriveAsync(projectId, cancellation, stoppingToken));
            }
        }
    }

    // One driver per Run: take the next link a Run should have, hand it to the ordinary one-link
    // command, keep going until the Chain is done or the Run is stopped.
    private async Task DriveAsync(long projectId, CancellationTokenSource cancellation, CancellationToken stoppingToken)
    {
        try
        {
            while (!cancellation.IsCancellationRequested && !stoppingToken.IsCancellationRequested)
            {
                // A fresh scope per link: the driver never holds a DbContext across the pause between
                // links, and re-reading the Run lets a Stop written by an HTTP request land.
                using var scope = scopeFactory.CreateScope();

                var runsRepository = scope.ServiceProvider.GetRequiredService<ITranslationRunsRepository>();
                var chainLinksRepository = scope.ServiceProvider.GetRequiredService<IChainLinksRepository>();
                var projectsRepository = scope.ServiceProvider.GetRequiredService<IProjectsRepository>();
                var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
                var handlerFactory = scope.ServiceProvider.GetRequiredService<IHandlerFactory>();
                var translateHandler = handlerFactory.GetHandler<ITranslateChainLinkHandler>();

                // Stopped from outside while this loop was between links.
                var run = await runsRepository.GetRunningRunAsync(projectId, stoppingToken);

                if (run == null)
                {
                    break;
                }

                // A Game Text Run drives the same loop a batch at a time (ADR 0017): the next run of
                // Pending lines packed into one Entry Batch, translated by the ordinary batch
                // command — the Run changes only who asks, never how a line is translated.
                var project = await projectsRepository.GetProject(projectId, stoppingToken);

                // A Re-check Run (ADR 0019) walks the same queue logic over finished Translations:
                // the next run of not-yet-re-checked Completed lines, read by the re-check command.
                // Nothing it does can change a Translation, so a stopped one leaves nothing to roll
                // back — an entry is simply still unchecked.
                if (project != null && project.Kind == ProjectKind.GameText
                    && run.Kind == TranslationRunKind.Recheck)
                {
                    var textEntriesRepository = scope.ServiceProvider.GetRequiredService<ITextEntriesRepository>();
                    var recheckHandler = handlerFactory.GetHandler<IRecheckTextEntryBatchHandler>();

                    var recheckable = await textEntriesRepository.GetNextRecheckableAsync(
                        projectId, GametextBatchPacker.MaxEntries * 3, stoppingToken);

                    if (recheckable.Count == 0)
                    {
                        run.Status = TranslationRunStatus.Completed;
                        run.LastError = null;
                        run.UpdatedAt = DateTime.UtcNow;

                        await unitOfWork.SaveChangesAsync(stoppingToken);

                        break;
                    }

                    var recheckBatch = GametextBatchPacker.Pack(recheckable, project.SourceLanguage)[0];

                    var recheckResult = await recheckHandler.Handle(
                        new RecheckTextEntryBatchCommand
                        {
                            EntryIds = recheckBatch.Select(entry => entry.Id).ToList()
                        },
                        cancellation.Token);

                    if (cancellation.IsCancellationRequested)
                    {
                        break;
                    }

                    if (!recheckResult.IsSuccess)
                    {
                        run.LastError = string.IsNullOrWhiteSpace(recheckResult.Error.Description)
                            ? "Перепроверка пачки строк не получилась"
                            : recheckResult.Error.Description;
                        run.UpdatedAt = DateTime.UtcNow;

                        await unitOfWork.SaveChangesAsync(stoppingToken);

                        try
                        {
                            await Task.Delay(RetryPause, cancellation.Token);
                        }
                        catch (OperationCanceledException)
                        {
                            break;
                        }
                    }

                    continue;
                }

                if (project != null && project.Kind == ProjectKind.GameText)
                {
                    var textEntriesRepository = scope.ServiceProvider.GetRequiredService<ITextEntriesRepository>();
                    var translateBatchHandler = handlerFactory.GetHandler<ITranslateTextEntryBatchHandler>();

                    // Duplicates never surface here: they wait on their representative and are
                    // filled as it lands. Nothing Pending means the table is done.
                    var pending = await textEntriesRepository.GetNextPendingAsync(
                        projectId, GametextBatchPacker.MaxEntries * 3, stoppingToken);

                    if (pending.Count == 0)
                    {
                        run.Status = TranslationRunStatus.Completed;
                        run.LastError = null;
                        run.UpdatedAt = DateTime.UtcNow;

                        await unitOfWork.SaveChangesAsync(stoppingToken);

                        break;
                    }

                    var batch = GametextBatchPacker.Pack(pending, project.SourceLanguage)[0];

                    var batchResult = await translateBatchHandler.Handle(
                        new TranslateTextEntryBatchCommand
                        {
                            EntryIds = batch.Select(entry => entry.Id).ToList()
                        },
                        cancellation.Token);

                    if (cancellation.IsCancellationRequested)
                    {
                        break;
                    }

                    if (!batchResult.IsSuccess)
                    {
                        run.LastError = string.IsNullOrWhiteSpace(batchResult.Error.Description)
                            ? "Перевод пачки строк не получился"
                            : batchResult.Error.Description;
                        run.UpdatedAt = DateTime.UtcNow;

                        await unitOfWork.SaveChangesAsync(stoppingToken);

                        try
                        {
                            await Task.Delay(RetryPause, cancellation.Token);
                        }
                        catch (OperationCanceledException)
                        {
                            break;
                        }
                    }

                    continue;
                }

                // Every Pending link with Source Text, oldest first; a link without text is passed
                // over, never a failure. Nothing left means the Chain is done.
                var link = await chainLinksRepository.GetNextPendingLinkAsync(projectId, stoppingToken);

                if (link == null)
                {
                    run.Status = TranslationRunStatus.Completed;
                    run.LastError = null;
                    run.UpdatedAt = DateTime.UtcNow;

                    await unitOfWork.SaveChangesAsync(stoppingToken);

                    break;
                }

                // The whole one-link command, retries and passes inside it: the Run changes nothing
                // about how a link is translated, only about who asks.
                var result = await translateHandler.Handle(
                    new TranslateChainLinkCommand { ChainLinkId = link.Id },
                    cancellation.Token);

                // A stopped Run has rolled its link back through the handler; the stored status is
                // already Stopped, and this driver retires.
                if (cancellation.IsCancellationRequested)
                {
                    break;
                }

                if (!result.IsSuccess)
                {
                    // The reason lives on the Run, never on the link: after the pause the same
                    // Pending link is tried again, as many times as the person lets the Run live.
                    run.LastError = string.IsNullOrWhiteSpace(result.Error.Description)
                        ? "Перевод звена не получился"
                        : result.Error.Description;
                    run.UpdatedAt = DateTime.UtcNow;

                    await unitOfWork.SaveChangesAsync(stoppingToken);

                    try
                    {
                        await Task.Delay(RetryPause, cancellation.Token);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                }
            }
        }
        catch (Exception)
        {
            // Whatever broke — the database, a shutdown — a Run whose driver died stays Running in
            // the database, and the next watch pass starts a fresh driver for it.
        }
        finally
        {
            driving.TryRemove(projectId, out _);
            cancellation.Dispose();
        }
    }
}
