using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Sartlan.View.StartupConfiguration;

public class Startup
{
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddCors(options =>
        {
            options.AddDefaultPolicy(builder =>
            {
                builder.WithOrigins("http://localhost:5173")
                    .AllowAnyHeader()
                    .AllowAnyMethod();
            });
        });
        
        services.AddControllers();
        
        services.AddSwaggerGen(); 
        
        services.AddControllersWithViews()
            .AddJsonOptions(options =>
            {
                options
                    .JsonSerializerOptions
                    .ReferenceHandler = ReferenceHandler.IgnoreCycles;
            });
        
        services.AddProblemDetails();

        //services
        //    .AddRepositories()
        //    .AddServices()
        //    .AddHandlers();
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        if (env.IsDevelopment())
        {
            //app.UseDeveloperExceptionPage();
            app.UseSwagger();
            app.UseSwaggerUI();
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
