using Microsoft.EntityFrameworkCore;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Data.EF.Access.Contexts;
using Sartlan.Domain.Entities.Projects;
using Sartlan.Domain.Enums;

namespace Sartlan.Data.EF.Access.Repositories.Projects;

public class TranslationRunsRepository : ITranslationRunsRepository
{
    private MainDbContext context;
    
    public TranslationRunsRepository(MainDbContext context) 
    {
        this.context = context;
    }
    
    public Task<TranslationRun?> GetRunningRunAsync(long projectId, CancellationToken cancellationToken = default)
    {
        return context.TranslationRuns
            .Where(x => x.ProjectId == projectId && x.Status == TranslationRunStatus.Running)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<TranslationRun>> GetRunningRunsAsync(CancellationToken cancellationToken = default)
    {
        return await context.TranslationRuns
            .Where(x => x.Status == TranslationRunStatus.Running)
            .ToListAsync(cancellationToken);
    }

    public Task<TranslationRun?> GetLatestRunAsync(long projectId, CancellationToken cancellationToken = default)
    {
        return context.TranslationRuns
            .Where(x => x.ProjectId == projectId)
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<TranslationRun> CreateAsync(TranslationRun item, CancellationToken cancellationToken = default)
    {
        await context.AddAsync(item, cancellationToken);

        return item;
    }
}
