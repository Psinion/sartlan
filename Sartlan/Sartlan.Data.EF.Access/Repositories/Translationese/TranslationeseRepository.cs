using Microsoft.EntityFrameworkCore;
using Sartlan.Application.Data.Repositories.Translationese;
using Sartlan.Data.EF.Access.Contexts;
using Sartlan.Domain.Entities.Translationese;

namespace Sartlan.Data.EF.Access.Repositories.Translationese;

public class TranslationeseRepository : ITranslationeseRepository
{
    private readonly MainDbContext context;

    public TranslationeseRepository(MainDbContext context)
    {
        this.context = context;
    }

    public async Task<List<TranslationeseEntry>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await context.TranslationeseEntries
            .OrderBy(entry => entry.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<TranslationeseEntry>> GetEnabledAsync(string language, CancellationToken cancellationToken = default)
    {
        return await context.TranslationeseEntries
            .Where(entry => entry.IsEnabled && entry.Language == language)
            .OrderBy(entry => entry.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<TranslationeseEntry?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return context.TranslationeseEntries.FirstOrDefaultAsync(entry => entry.Id == id, cancellationToken);
    }

    public Task<int> CountEnabledAsync(CancellationToken cancellationToken = default)
    {
        return context.TranslationeseEntries.CountAsync(entry => entry.IsEnabled, cancellationToken);
    }

    public async Task<TranslationeseEntry> CreateAsync(TranslationeseEntry item, CancellationToken cancellationToken = default)
    {
        await context.AddAsync(item, cancellationToken);

        return item;
    }

    public Task RemoveAsync(TranslationeseEntry item, CancellationToken cancellationToken = default)
    {
        context.Remove(item);

        return Task.CompletedTask;
    }

    public async Task<List<string>> GetStoredVerdictsAsync(CancellationToken cancellationToken = default)
    {
        // Verdict JSON only, every Project at once: the Watchlist counts itself over the whole
        // corpus, and the statistics are read by a person, not on the hot path.
        return await context.ChainLinks
            .Where(link => link.Verdict != null)
            .Select(link => link.Verdict!)
            .ToListAsync(cancellationToken);
    }
}
