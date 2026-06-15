using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Sartlan.Application.Data;
using Sartlan.Application.Data.DbAccesses;
using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.Modules.Projects.Queries.Handlers;
using Sartlan.Data.EF.Access.DbAccesses;
using Sartlan.Data.EF.Access.Handlers.Projects;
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
    
    public static IServiceCollection AddDbAccesses(this IServiceCollection services)
    {
        services.AddScoped<IProjectsDbAccess, ProjectsDbAccess>();

        return services;
    }
    
    public static IServiceCollection AddRepositories(this IServiceCollection services)
    {
        services.AddScoped<IProjectsRepository, ProjectsRepository>();
        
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
        
        return services;
    }
}