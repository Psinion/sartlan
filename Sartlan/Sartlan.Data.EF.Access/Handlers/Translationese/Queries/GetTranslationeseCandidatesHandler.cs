using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.Data.Repositories.Translationese;
using Sartlan.Application.DTOs.Translationese;
using Sartlan.Application.Modules.Translationese.Queries;
using Sartlan.Application.Modules.Translationese.Queries.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Application.Validation;

namespace Sartlan.Data.EF.Access.Handlers.Translationese.Queries;

// Turns hand-finished draft pairs into candidate Watchlist entries. Three refusals keep the list a
// list of constructions: a phrase has to repeat, repeat across Projects unless the corpus is one
// Project deep, and not be something the Watchlist already catches. The result is never stored —
// it is recomputed from the drafts each time the page asks.
public class GetTranslationeseCandidatesHandler : IGetTranslationeseCandidatesHandler
{
    // A phrase has to be deleted at least this often to be a habit rather than one rewording.
    // Two, not three: fragments of one habit split around different kept words already thin the
    // count, and a candidate binds nothing anyway — the Watchlist only gains what a person accepts.
    private const int MinOccurrences = 2;

    // And it has to repeat in this many Projects — unless the corpus itself is that narrow, in
    // which case the page labels what it shows.
    private const int MinProjects = 2;

    private const int MaxCandidates = 50;

    private readonly IChainLinksRepository chainLinksRepository;
    private readonly ITranslationeseRepository translationeseRepository;

    public GetTranslationeseCandidatesHandler(
        IChainLinksRepository chainLinksRepository,
        ITranslationeseRepository translationeseRepository)
    {
        this.chainLinksRepository = chainLinksRepository;
        this.translationeseRepository = translationeseRepository;
    }

    public async Task<OperationResult<List<TranslationeseCandidateDto>>> Handle(
        GetTranslationeseCandidatesQuery request,
        CancellationToken cancellationToken = default)
    {
        var edits = await chainLinksRepository.GetHandFinishedDraftsAsync(cancellationToken);

        var mined = TranslationeseCandidates.Mine(edits);

        // A candidate the Watchlist already fires on is not news.
        var covered = (await translationeseRepository.GetEnabledAsync(TranslationeseWatchlist.TargetLanguage, cancellationToken))
            .Select(entry => new WatchedConstruction(entry.Id, entry.Kind, entry.Pattern, entry.Note))
            .Where(construction => construction.Regex is not null)
            .ToList();

        var projectCount = edits.Select(edit => edit.ProjectId).Distinct().Count();
        var neededProjects = projectCount >= MinProjects ? MinProjects : 1;

        return mined
            .Where(candidate => candidate.Occurrences >= MinOccurrences
                                && candidate.Projects >= neededProjects)
            .Where(candidate => !covered.Any(construction => construction.Regex!.IsMatch(candidate.Phrase)))
            .Take(MaxCandidates)
            .Select(candidate => new TranslationeseCandidateDto
            {
                Phrase = candidate.Phrase,
                Occurrences = candidate.Occurrences,
                Projects = candidate.Projects
            })
            .ToList();
    }
}
