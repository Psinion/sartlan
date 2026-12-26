using Sartlan.Domain.Entities.Translationese;

namespace Sartlan.Application.Data.Repositories.Translationese;

public interface ITranslationeseRepository
{
    Task<List<TranslationeseEntry>> GetAllAsync(CancellationToken cancellationToken = default);

    // The entries a check reads against: enabled only, in the same order the page shows them.
    Task<List<TranslationeseEntry>> GetEnabledAsync(CancellationToken cancellationToken = default);

    Task<TranslationeseEntry?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    Task<int> CountEnabledAsync(CancellationToken cancellationToken = default);

    Task<TranslationeseEntry> CreateAsync(TranslationeseEntry item, CancellationToken cancellationToken = default);

    Task RemoveAsync(TranslationeseEntry item, CancellationToken cancellationToken = default);

    // Every stored Verdict that still describes a Translation, Verdict JSON only: this is where the
    // Watchlist statistics are counted, because a finding already names the rows that fired.
    Task<List<string>> GetStoredVerdictsAsync(CancellationToken cancellationToken = default);
}
