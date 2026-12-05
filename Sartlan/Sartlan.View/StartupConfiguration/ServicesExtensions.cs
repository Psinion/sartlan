using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sartlan.Application.Data;
using Sartlan.Application.Data.Providers;
using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.Data.Repositories.Providers;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.Modules.Projects.Queries.Handlers;
using Sartlan.Application.Modules.Providers.Commands.Handlers;
using Sartlan.Application.Modules.Providers.Queries.Handlers;
using Sartlan.Data.EF.Access.Handlers.Projects.Commands;
using Sartlan.Data.EF.Access.Handlers.Projects.Queries;
using Sartlan.Data.EF.Access.Handlers.Providers.Commands;
using Sartlan.Data.EF.Access.Handlers.Providers.Queries;
using Sartlan.Data.EF.Access.Repositories;
using Sartlan.Data.EF.Access.Repositories.Projects;
using Sartlan.Data.EF.Access.Repositories.Providers;
using Sartlan.Llm.Access;
using Sartlan.View.Factories;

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
        services.AddScoped<IProvidersRepository, ProvidersRepository>();
        
        return services;
    }
    
    public static IServiceCollection AddServices(this IServiceCollection services)
    {
        services.AddTransient<IUnitOfWork, UnitOfWork>();
        services.AddTransient<IHandlerFactory, HandlerFactory>();
        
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
        
        services.AddScoped<IGetProvidersHandler, GetProvidersHandler>();
        services.AddScoped<IUpdateProviderHandler, UpdateProviderHandler>();
        services.AddScoped<ISetCurrentProviderHandler, SetCurrentProviderHandler>();
        services.AddScoped<IGetProviderModelsHandler, GetProviderModelsHandler>();
        
        return services;
    }
    
    // Model servers are reached from the backend only; what is left of them speaks OpenAI HTTP.
    public static IServiceCollection AddLlmClients(this IServiceCollection services, IConfiguration configuration)
    {
        var options = new LlmClientOptions
        {
            RequestTimeout = configuration.GetValue("Llm:RequestTimeout", TimeSpan.FromMinutes(10))
        };
        
        services.AddSingleton(options);
        
        services.AddSingleton<ILLMClient>(_ => new OpenAiCompatibleClient(new HttpClient { Timeout = options.RequestTimeout }, options));
        services.AddSingleton<ILLMClientFactory, LlmClientFactory>();
        
        return services;
    }
}