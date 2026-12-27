using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Sartlan.Data.EF.Access.Contexts;
using Sartlan.Domain.Enums;

namespace Sartlan.View.Extensions;

public static class Migration
{
    public static IHost MigrateDatabase<T>(this IHost webHost) where T : DbContext
    {
        using (var scope = webHost.Services.CreateScope())
        {
            var services = scope.ServiceProvider;
            try
            {
                var db = services.GetRequiredService<T>();
                db.Database.Migrate();
            }
            catch (Exception ex)
            {
                //var logger = services.GetRequiredService<ILogger<Program>>();
                //logger.LogError(ex, "An error occurred while migrating the database.");
            }
        }
        return webHost;
    }

    // Nothing is translating when the app starts. A link left Translating belongs to a request that
    // was interrupted, and a link stored as the retired Error state is not in a Translation State at
    // all — both go back to Pending, so a restart never leaves the Chain stuck.
    public static IHost ResetInterruptedTranslations(this IHost webHost)
    {
        using var scope = webHost.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<MainDbContext>();

        var pending = (int)ChainLinkStatus.Pending;
        var completed = (int)ChainLinkStatus.Completed;

        db.Database.ExecuteSqlRaw($"UPDATE ChainLinks SET Status = {pending} WHERE Status <> {completed}");

        // The same rule for game lines: a batch interrupted mid-request goes back to Pending whole.
        var entryPending = (int)TextEntryStatus.Pending;
        var entryCompleted = (int)TextEntryStatus.Completed;

        db.Database.ExecuteSqlRaw($"UPDATE TextEntries SET Status = {entryPending} WHERE Status <> {entryCompleted}");

        return webHost;
    }
}