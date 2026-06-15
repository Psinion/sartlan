using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Sartlan.Application.Data;
using Sartlan.Application.Data.DbAccesses;
using Sartlan.Application.Modules.Projects.Queries.Handlers;
using Sartlan.Data.EF.Access.Contexts;
using Sartlan.Data.EF.Access.Handlers.Projects;
using Sartlan.View.Factories;

namespace Sartlan.View.StartupConfiguration;

public class Startup
{
    private readonly IConfiguration configuration;
    private readonly IWebHostEnvironment environment;

    public Startup(IConfiguration configuration, IWebHostEnvironment environment)
    {
        this.configuration = configuration;
        this.environment = environment;
    }
    
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddCors(options =>
        {
            var origins = configuration.GetValue<string>("AllowedOrigins");
            options.AddDefaultPolicy(builder =>
            {
                builder.WithOrigins(origins)
                    .AllowAnyHeader()
                    .AllowAnyMethod();
            });
        });
        
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        var dbPath = Path.Combine(environment.ContentRootPath, "data", "app.db");
        var directory = Path.GetDirectoryName(dbPath);
        if (!Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory!);
        }
        
        services.AddDbContext<MainDbContext>((serviceProvider, options) =>
        {
            options.UseSqlite(
                connectionString ?? $"Data Source={dbPath}",
                sqliteOptions =>
                {
                    sqliteOptions.CommandTimeout(30);
                    sqliteOptions.UseQuerySplittingBehavior(QuerySplittingBehavior.SingleQuery);
                    
                    sqliteOptions.MigrationsAssembly(typeof(MainDbContext).Assembly.FullName);
                });
            
            if (environment.IsDevelopment())
            {
                options.EnableSensitiveDataLogging();
                options.EnableDetailedErrors();
                options.LogTo(Console.WriteLine, LogLevel.Information);
            }
            else
            {
                options.EnableSensitiveDataLogging(false);
                options.EnableDetailedErrors(false);
            }
        });
        
        services.AddSwaggerGen(); 
        
        services.AddControllers()
            .AddJsonOptions(options =>
            {
                options
                    .JsonSerializerOptions
                    .ReferenceHandler = ReferenceHandler.IgnoreCycles;
            });
        
        services.AddProblemDetails();

        services
            .AddDbAccesses()
            .AddRepositories()
            .AddServices()
            .AddHandlers();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        if (env.IsDevelopment())
        {
            //app.UseDeveloperExceptionPage();
            app.UseSwagger();
            app.UseSwaggerUI(c =>
            {
                c.SwaggerEndpoint("/swagger/swagger.json", "Sartlan API");
                c.RoutePrefix = "swagger";
            });
        }
        
        using (var scope = app.ApplicationServices.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<MainDbContext>();
            
            dbContext.Database.EnsureCreated();
            dbContext.Database.Migrate();
            
            dbContext.EnsureTriggersCreated();
        }
        
        app.UseExceptionHandler();
        
        app.UseStaticFiles(); 
        
        app.UseRouting();

        app.UseCors();
        
        app.UseEndpoints(endpoints =>
            endpoints.MapControllers()
        );
    }
}
