using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Sartlan.Data.EF.Access.Contexts;
using Sartlan.View.Extensions;
using Sartlan.View.StartupConfiguration;

namespace Sartlan.View;

// The app is one self-hosted web service: this process serves the built frontend, the API and the
// Translation Runs together. The browser is a reader, never a host — see docs/adr/0012.
class Program
{
    static void Main(string[] args)
    {
        CreateHostBuilder(args)
            .Build()
            .MigrateDatabase<MainDbContext>()
            .ResetInterruptedTranslations()
            .Run();
    }
    
    public static IHostBuilder CreateHostBuilder(string[] args)
    {
        return Host.CreateDefaultBuilder(args)
            .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder.UseStartup<Startup>();
                    
                    #if DEBUG
                        // Development keeps the fixed port the Vite proxy and the browser bookmarks expect.
                        // Everywhere else ASPNETCORE_URLS says where to listen — the container, and only
                        // the container, publishes it to the LAN.
                        webBuilder.UseUrls("http://localhost:5000");
                    #endif
                }
            );
    }
}
