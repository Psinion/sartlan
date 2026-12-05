using System.Drawing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Photino.NET;
using Photino.NET.Server;
using Sartlan.Data.EF.Access.Contexts;
using Sartlan.View.Extensions;
using Sartlan.View.StartupConfiguration;

namespace Sartlan.View;

//NOTE: To hide the console window, go to the project properties and change the Output Type to Windows Application.
// Or edit the .csproj file and change the <OutputType> tag from "WinExe" to "Exe".
class Program
{
    public const string ProjectTitle = "Sartlan";
    
    [STAThread]
    static void Main(string[] args)
    {
        // ASP.NET
        CreateHostBuilder(args)
            .Build()
            .MigrateDatabase<MainDbContext>()
            .ResetInterruptedTranslations()
            .StartAsync();
        
        // The appUrl is set to the local development server when in debug mode.
        // This helps with hot reloading and debugging.
        
        var window = new PhotinoWindow()
            .SetTitle(ProjectTitle)
            // Resize to a percentage of the main monitor work area
            //.Resize(50, 50, "%")
            .SetUseOsDefaultSize(false)
            .SetMinSize(1280, 800)
            .SetSize(new Size(1280, 800))
            // Center window in the middle of the screen
            .Center()
            // Users can resize windows by default.
            // Let's make this one fixed instead.
            .SetResizable(true)
            .SetZoom(125);
        
        #if DEBUG
            string appUrl = "http://localhost:5173";
        #else
            _ = PhotinoServer
                .CreateStaticFileServer(args, out var baseUrl)
                .RunAsync();

            string appUrl = $"{baseUrl}";
        #endif

        window
            .Load(appUrl)
            .Show();
    }
    
    public static IHostBuilder CreateHostBuilder(string[] args)
    {
        return Host.CreateDefaultBuilder(args)
            .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder.UseStartup<Startup>();
                    webBuilder.UseUrls("http://localhost:5000");
                }
            );
    }
}