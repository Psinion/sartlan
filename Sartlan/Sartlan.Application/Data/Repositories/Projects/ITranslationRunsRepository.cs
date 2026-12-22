using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Application.Data.Repositories.Projects;

public interface ITranslationRunsRepository
{
    // The Run this Project is having right now, or null when nobody is driving its Chain.
    Task<TranslationRun?> GetRunningRunAsync(long projectId, CancellationToken cancellationToken = default);

    // Every Run the server is supposed to be driving — what a restart resumes.
    Task<List<TranslationRun>> GetRunningRunsAsync(CancellationToken cancellationToken = default);

    // The newest Run of this Project whatever it ended as: what the UI reads.
    Task<TranslationRun?> GetLatestRunAsync(long projectId, CancellationToken cancellationToken = default);

    Task<TranslationRun> CreateAsync(TranslationRun item, CancellationToken cancellationToken = default);
}
