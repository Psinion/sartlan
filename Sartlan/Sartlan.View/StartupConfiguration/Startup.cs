using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Sartlan.Data.EF.Access.Contexts;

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
            // Without appsettings.json (wrong working directory) the value is null and
            // AddDefaultPolicy would fail with an unhelpful ArgumentNullException.
            var origins = configuration.GetValue<string>("AllowedOrigins") ?? "*";
            options.AddDefaultPolicy(builder =>
            {
                builder.WithOrigins(origins)
                    .AllowAnyHeader()
                    .AllowAnyMethod();
            });
        });
        
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        var dbPath = Path.Combine(environment.ContentRootPath, "data", "sartlan.db");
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
            .AddRepositories()
            .AddServices()
            .AddHandlers()
            .AddLlmClients(configuration);
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        app.UseSwagger();
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/v1/swagger.json", "Sartlan API");
            c.RoutePrefix = string.Empty;
        });
        
        app.UseExceptionHandler();
        
        app.UseStaticFiles(); 
        
        app.UseRouting();

        app.UseCors();
        
        app.UseEndpoints(endpoints =>
            endpoints.MapControllers()
        );
    }
}
