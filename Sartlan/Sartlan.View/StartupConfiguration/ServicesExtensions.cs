using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sartlan.Application.Data;
using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.Modules.Projects.Queries.Handlers;
using Sartlan.Data.EF.Access.Handlers.Projects.Commands;
using Sartlan.Data.EF.Access.Handlers.Projects.Queries;
using Sartlan.Data.EF.Access.Repositories;
using Sartlan.Data.EF.Access.Repositories.Projects;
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
        
        return services;
    }
}