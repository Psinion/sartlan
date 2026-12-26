using Sartlan.Application.Data.Repositories.Translationese;
using Sartlan.Application.DTOs.Translationese;
using Sartlan.Application.Mappings.Translationese;
using Sartlan.Application.Modules.Translationese.Queries;
using Sartlan.Application.Modules.Translationese.Queries.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Application.Validation;

namespace Sartlan.Data.EF.Access.Handlers.Translationese.Queries;

// The Watchlist with its statistics. A stored Verdict already names the entries that fired, so the
// numbers are not gathered as they go — they are counted back out of the Verdicts whenever a person
// opens the page to decide what to add and what to cut.
public class GetTranslationeseEntriesHandler : IGetTranslationeseEntriesHandler
{
    private readonly ITranslationeseRepository translationeseRepository;

    public GetTranslationeseEntriesHandler(ITranslationeseRepository translationeseRepository)
    {
        this.translationeseRepository = translationeseRepository;
    }

    public async Task<OperationResult<List<TranslationeseEntryDto>>> Handle(
        GetTranslationeseEntriesQuery request,
        CancellationToken cancellationToken = default)
    {
        var entries = await translationeseRepository.GetAllAsync(cancellationToken);
        var verdicts = await translationeseRepository.GetStoredVerdictsAsync(cancellationToken);

        var hits = new Dictionary<string, int>();

        foreach (var json in verdicts)
        {
            foreach (var finding in TranslationVerdict.Read(json).Findings)
            {
                if (finding.Entries is null)
                {
                    continue;
                }

                foreach (var code in finding.Entries)
                {
                    hits.TryGetValue(code, out var count);
                    hits[code] = count + 1;
                }
            }
        }

        return entries
            .Select(entry => entry.ToDto(hits.GetValueOrDefault(entry.Id.ToString(), 0)))
            .ToList();
    }
}
