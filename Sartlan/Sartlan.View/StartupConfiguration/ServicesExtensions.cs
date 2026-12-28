using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sartlan.Application.Data;
using Sartlan.Application.Data.Providers;
using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.Data.Repositories.Providers;
using Sartlan.Application.Data.Repositories.Translationese;
using Sartlan.Application.Modules.LlmLog.Commands.Handlers;
using Sartlan.Application.Modules.LlmLog.Queries.Handlers;
using Sartlan.Application.Modules.Projects;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.Modules.Projects.Queries.Handlers;
using Sartlan.Application.Modules.Providers.Commands.Handlers;
using Sartlan.Application.Modules.Providers.Queries.Handlers;
using Sartlan.Application.Modules.Translationese.Commands.Handlers;
using Sartlan.Application.Modules.Translationese.Queries.Handlers;
using Sartlan.Application.Modules.Updates.Commands.Handlers;
using Sartlan.Application.Modules.Updates.Queries.Handlers;
using Sartlan.Data.EF.Access.Handlers.Projects.Commands;
using Sartlan.Data.EF.Access.Handlers.Projects.Queries;
using Sartlan.Data.EF.Access.Handlers.Providers.Commands;
using Sartlan.Data.EF.Access.Handlers.Providers.Queries;
using Sartlan.Data.EF.Access.Handlers.Translationese.Commands;
using Sartlan.Data.EF.Access.Handlers.Translationese.Queries;
using Sartlan.Data.EF.Access.Repositories;
using Sartlan.Data.EF.Access.Repositories.Projects;
using Sartlan.Data.EF.Access.Repositories.Providers;
using Sartlan.Data.EF.Access.Repositories.Translationese;
using Sartlan.Llm.Access;
using Sartlan.View.Factories;
using Sartlan.View.Handlers.Updates;
using Sartlan.View.Services;
using Sartlan.View.Services.LlmLog;
using Sartlan.View.Services.Update;
using Sartlan.View.Workers;

namespace Sartlan.View.StartupConfiguration;

public static class ServicesExtensions
{
    public static IServiceCollection AddConfigurations(this IServiceCollection services, IConfiguration configuration)
    {
        return services;
    }
    
    public static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<IProjectsRepository, ProjectsRepository>();
        services.AddScoped<IChainLinksRepository, ChainLinksRepository>();
        services.AddScoped<ITextEntriesRepository, TextEntriesRepository>();
        services.AddScoped<ITranslationRunsRepository, TranslationRunsRepository>();
        services.AddScoped<IProvidersRepository, ProvidersRepository>();
        services.AddScoped<ITranslationeseRepository, TranslationeseRepository>();
        
        return services;
    }
    
    public static IServiceCollection AddServices(this IServiceCollection services)
    {
        services.AddTransient<IUnitOfWork, UnitOfWork>();
        services.AddTransient<IHandlerFactory, HandlerFactory>();

        // One live progress readout shared by the request running a Glossary Map pass and the UI polling it.
        services.AddSingleton<IGlossaryScanProgressTracker, GlossaryScanProgressTracker>();
        services.AddSingleton<ISynopsisProgressTracker, SynopsisProgressTracker>();
        
        return services;
    }
    
    public static IServiceCollection AddHandlers(this IServiceCollection services)
    {
        services.AddScoped<IGetCompactProjectsHandler, GetCompactProjectsHandler>();
        services.AddScoped<IGetProjectHandler, GetProjectHandler>();
        services.AddScoped<ICreateProjectHandler, CreateProjectHandler>();
        services.AddScoped<IUpdateProjectHandler, UpdateProjectHandler>();
        services.AddScoped<ICreateChainLinkHandler, CreateChainLinkHandler>();
        services.AddScoped<IUpdateChainLinkHandler, UpdateChainLinkHandler>();
        services.AddScoped<IGetChainedLinksByProjectHandler, GetChainedLinksByProjectHandler>();
        services.AddScoped<IDivideTextToChainLinksHandler, DivideTextToChainLinksHandler>();
        services.AddScoped<ITranslateChainLinkHandler, TranslateChainLinkHandler>();
        services.AddScoped<IRewriteChainLinkHandler, RewriteChainLinkHandler>();
        services.AddScoped<IDismissVerdictHandler, DismissVerdictHandler>();
        services.AddScoped<IProposeGlossaryEntriesHandler, ProposeGlossaryEntriesHandler>();
        services.AddScoped<IGetGlossaryScanProgressHandler, GetGlossaryScanProgressHandler>();
        services.AddScoped<IComposeSynopsisHandler, ComposeSynopsisHandler>();
        services.AddScoped<IGetSynopsisProgressHandler, GetSynopsisProgressHandler>();
        services.AddScoped<IStartTranslationRunHandler, StartTranslationRunHandler>();
        services.AddScoped<IStopTranslationRunHandler, StopTranslationRunHandler>();
        services.AddScoped<IGetCurrentTranslationRunHandler, GetCurrentTranslationRunHandler>();

        // Game Text (ADR 0017): import and export at the boundary, the table read, a hand edit of
        // one line, and the batch the Run drives.
        services.AddScoped<IGametextImportHandler, GametextImportHandler>();
        services.AddScoped<IGetGametextEntriesHandler, GetGametextEntriesHandler>();
        services.AddScoped<IGetGametextSummaryHandler, GetGametextSummaryHandler>();
        services.AddScoped<IGametextExportHandler, GametextExportHandler>();
        services.AddScoped<IUpdateTextEntryHandler, UpdateTextEntryHandler>();
        services.AddScoped<ITranslateTextEntryBatchHandler, TranslateTextEntryBatchHandler>();
        services.AddScoped<IRecheckTextEntryBatchHandler, RecheckTextEntryBatchHandler>();
        
        services.AddScoped<IGetProvidersHandler, GetProvidersHandler>();
        services.AddScoped<IUpdateProviderHandler, UpdateProviderHandler>();
        services.AddScoped<ISetCurrentProviderHandler, SetCurrentProviderHandler>();
        services.AddScoped<IGetProviderModelsHandler, GetProviderModelsHandler>();

        services.AddScoped<IGetTranslationeseEntriesHandler, GetTranslationeseEntriesHandler>();
        services.AddScoped<IGetTranslationeseCandidatesHandler, GetTranslationeseCandidatesHandler>();
        services.AddScoped<ICreateTranslationeseEntryHandler, CreateTranslationeseEntryHandler>();
        services.AddScoped<IUpdateTranslationeseEntryHandler, UpdateTranslationeseEntryHandler>();
        services.AddScoped<IDeleteTranslationeseEntryHandler, DeleteTranslationeseEntryHandler>();
        
        return services;
    }
    
    // Self-update from GitVerse (docs/adr/0018). It touches no data and no database: the status
    // arithmetic and the updater container live with the composition root, hence its handlers
    // are registered here rather than in AddHandlers.
    public static IServiceCollection AddSelfUpdate(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = new UpdateSettings(configuration);

        services.AddSingleton(settings);
        services.AddSingleton<DockerDaemon>();
        services.AddSingleton<SelfUpdateService>();

        services.AddScoped<IGetUpdateStatusHandler, GetUpdateStatusHandler>();
        services.AddScoped<ICheckUpdateHandler, CheckUpdateHandler>();
        services.AddScoped<IStartUpdateHandler, StartUpdateHandler>();

        return services;
    }

    // The Chain is translated by the server for itself: one driver per Running Translation Run,
    // resumed after a restart because the Run itself lives in the database.
    public static IServiceCollection AddTranslationRunWorker(this IServiceCollection services)
    {
        services.AddSingleton<TranslationRunWorker>();
        services.AddHostedService(sp => sp.GetRequiredService<TranslationRunWorker>());
        
        return services;
    }
    
    // Model servers are reached from the backend only; what is left of them speaks OpenAI HTTP.
    public static IServiceCollection AddLlmClients(this IServiceCollection services, IConfiguration configuration)
    {
        var options = new LlmClientOptions
        {
            RequestTimeout = configuration.GetValue("Llm:RequestTimeout", TimeSpan.FromMinutes(10)),
            ConnectTimeout = configuration.GetValue("Llm:ConnectTimeout", TimeSpan.FromSeconds(10)),
            ModelsTimeout = configuration.GetValue("Llm:ModelsTimeout", TimeSpan.FromSeconds(15))
        };
        
        services.AddSingleton(options);

        // The journal of model calls: a ring of the newest completions, in memory only. The client
        // is wrapped so every translation, repair, scan and rewrite passes through it — the reader
        // can watch the black box think.
        services.AddSingleton<ILlmCallJournal, LlmCallJournal>();
        services.AddScoped<IGetLlmLogHandler, GetLlmLogHandler>();
        services.AddScoped<IClearLlmLogHandler, ClearLlmLogHandler>();

        // The connect timeout belongs to the handler: it bounds the TCP handshake itself,
        // while the HttpClient timeout keeps bounding the answer.
        services.AddSingleton<OpenAiCompatibleClient>(_ => new OpenAiCompatibleClient(
            new HttpClient(new SocketsHttpHandler { ConnectTimeout = options.ConnectTimeout })
            {
                Timeout = options.RequestTimeout
            },
            options));
        services.AddSingleton<ILLMClient>(sp => new JournalingLlmClient(
            sp.GetRequiredService<OpenAiCompatibleClient>(),
            sp.GetRequiredService<ILlmCallJournal>()));
        services.AddSingleton<ILLMClientFactory, LlmClientFactory>();
        
        return services;
    }
}