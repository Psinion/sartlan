using Sartlan.Application.Data.Providers;
using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.Data.Repositories.Providers;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Glossary;
using Sartlan.Application.GameText;
using Sartlan.Application.Mappings.Projects;
using Sartlan.Application.Modules.Projects;
using Sartlan.Application.Modules.Projects.Commands;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Application.Prompting;
using Sartlan.Domain.Entities.Projects;
using Sartlan.Domain.Enums;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Commands;

// Fills in the Glossary a person never got around to writing: terms the Chain repeats are found by
// code, a model scans each ChainLink for the entities and the gender, voice and register a frequency
// count cannot see, the model only says how the terms should read, and every answer is stored as a
// proposal that binds nobody until someone confirms it in the Project's settings (ADR 0008, ADR 0014).
public class ProposeGlossaryEntriesHandler : IProposeGlossaryEntriesHandler
{
    private readonly IUnitOfWork unitOfWork;
    private readonly IProjectsRepository projectsRepository;
    private readonly IProvidersRepository providersRepository;
    private readonly ITextEntriesRepository textEntriesRepository;
    private readonly ILLMClientFactory llmClientFactory;
    private readonly IGlossaryScanProgressTracker progressTracker;

    public ProposeGlossaryEntriesHandler(
        IUnitOfWork unitOfWork,
        IProjectsRepository projectsRepository,
        IProvidersRepository providersRepository,
        ITextEntriesRepository textEntriesRepository,
        ILLMClientFactory llmClientFactory,
        IGlossaryScanProgressTracker progressTracker)
    {
        this.unitOfWork = unitOfWork;
        this.projectsRepository = projectsRepository;
        this.providersRepository = providersRepository;
        this.textEntriesRepository = textEntriesRepository;
        this.llmClientFactory = llmClientFactory;
        this.progressTracker = progressTracker;
    }

    public async Task<OperationResult<ProjectDto>> Handle(
        ProposeGlossaryEntriesCommand request,
        CancellationToken cancellationToken = default)
    {
        var project = await projectsRepository.GetProjectWithChainLinks(request.ProjectId, cancellationToken);

        if (project == null)
        {
            return OperationError.NotFound("not_found", "Not found such project");
        }

        var provider = await providersRepository.GetCurrentAsync(cancellationToken);

        if (provider == null || string.IsNullOrWhiteSpace(provider.ApiUrl))
        {
            return OperationError.Failure("no_provider", "Провайдер перевода не настроен");
        }

        var client = llmClientFactory.GetClient(provider.Type);

        if (!client.IsSuccess)
        {
            return new OperationResult<ProjectDto>(client.Error);
        }

        var stored = GlossaryText.Read(project.Glossary).ToList();

        // What the scan reads: a Chain gives its links' Source Texts; a Game Text table gives the
        // Source Texts of its representative rows — duplicates repeat the same words and would only
        // pad the frequencies the candidates are ranked by, and the same text is scanned once.
        List<string?> chainSources;
        List<string> scannable;

        if (project.Kind == ProjectKind.GameText)
        {
            chainSources = (await textEntriesRepository.GetAllByProjectAsync(project.Id, cancellationToken))
                .Where(entry => entry.DuplicateOfId == null)
                .Select(entry => GametextSources.Of(GametextSources.Read(entry.Sources), project.SourceLanguage))
                .ToList();

            scannable = chainSources
                .Where(source => !string.IsNullOrWhiteSpace(source))
                .Select(source => source!)
                .Distinct(StringComparer.Ordinal)
                .ToList();
        }
        else
        {
            var chainLinks = project.ChainLinks.OrderBy(link => link.OrderIndex).ToList();

            chainSources = chainLinks.Select(link => link.Original).ToList();
            scannable = chainLinks
                .Where(link => !string.IsNullOrWhiteSpace(link.Original))
                .Select(link => link.Original!)
                .ToList();
        }

        // Floor: terms are chosen over the whole Chain at once — whether a term repeats is a question
        // about the whole text, not one link. A model never picks which terms exist (ADR 0008).
        var candidates = GlossaryCandidates.Find(chainSources, stored).ToList();

        // Map: ChainLinks are scanned in batches for what a count cannot see — an entity the frequency
        // finder missed, a first-person voice, a slang register. This expensive half honours the caller's
        // token, so pressing Отмена stops the scan where it is; the cheap half below still runs to the
        // end, so a stopped pass offers the terms it had already found (ADR 0014).
        progressTracker.Start(project.Id, scannable.Count);

        try
        {
            await ScanLinksAsync(
                client.Value!, provider, project, scannable, chainSources, candidates, TermsOf(stored), project.Id,
                cancellationToken);

            if (candidates.Count == 0)
            {
                return OperationError.Failure(
                    "no_candidates",
                    "В тексте не нашлось повторяющихся терминов, которые стоило бы внести в глоссарий");
            }

            var answered = new List<GlossaryEntry>();

            // Rendering the gathered candidates is bounded by their number, not the Chain length, so it runs
            // to completion even after a cancel: it is what turns the scanned terms into real proposals.
            foreach (var batch in candidates.Chunk(GlossaryProposalPrompt.CandidatesPerRequest))
            {
                var answer = await client.Value!.CompleteAsync(
                    new LlmCompletionRequest(
                        provider.Type,
                        provider.ApiUrl,
                        provider.Model,
                        GlossaryProposalPrompt.Build(batch, project.SystemPrompt),
                        // Never Thinking: an answer to read line by line has to stay line by line.
                        provider.Parameters with { Thinking = false }),
                    CancellationToken.None);

                if (answer.IsSuccess)
                {
                    answered.AddRange(GlossaryProposalPrompt.ReadAnswer(answer.Value!.Text));
                }
            }

            var added = Merge(stored, GlossaryProposalPrompt.RankByFrequency(answered, candidates), candidates);

            if (added == 0)
            {
                return OperationError.Failure("no_proposals", "Модель не предложила ни одного варианта");
            }

            project.Glossary = GlossaryText.Write(stored);

            projectsRepository.Update(project);
            // Saved with a token of its own: a pass the reader stopped still stores the proposals it reached.
            await unitOfWork.SaveChangesAsync(CancellationToken.None);

            return project.ToDto();
        }
        finally
        {
            // Only now does the pass report itself over, so a cancelled pass still shows as running while the
            // render and the save finish behind the stopped scan.
            progressTracker.Complete(project.Id);
        }
    }

    // The Map half, run here (not awaited in the caller) so a book of any length stays one command.
    // ChainLinks are scanned in batches of Provider.GlossaryScanBatchSize, one model request per batch.
    // Only a term that stands whole-word somewhere in the Chain survives the scan: the model is asked
    // what it saw, not what exists, and a term it invented outside the source is dropped (ADR 0008).
    // A term the Glossary already carries — approved or still an unanswered proposal — is never offered
    // again: Find left it out on purpose, and a rediscovery by the scan would put the old row back in
    // front of the person and grow its renderings one pass at a time.
    // The first non-empty Note a term earns is kept; a later scan never overwrites it.
    private async Task ScanLinksAsync(
        ILLMClient client,
        Sartlan.Domain.Entities.Providers.Provider provider,
        Project project,
        IReadOnlyList<string> scannable,
        IReadOnlyList<string?> chainSources,
        List<GlossaryCandidate> candidates,
        HashSet<string> storedTerms,
        long projectId,
        CancellationToken cancellationToken)
    {
        var byTerm = candidates
            .Where(candidate => TermMatch.Normalize(candidate.Term) is not null)
            .ToDictionary(candidate => TermMatch.Normalize(candidate.Term)!, StringComparer.Ordinal);

        var batchSize = provider.GlossaryScanBatchSize < 1 ? 1 : provider.GlossaryScanBatchSize;
        var scanned = 0;

        foreach (var batch in scannable.Chunk(batchSize))
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            var scan = await client.CompleteAsync(
                new LlmCompletionRequest(
                    provider.Type,
                    provider.ApiUrl,
                    provider.Model,
                    GlossaryScanPrompt.Build(batch, project.SystemPrompt),
                    // Never Thinking: a scan read back as JSON has to stay JSON.
                    provider.Parameters with { Thinking = false })
                {
                    Label = LlmCallLabels.GlossaryScan,
                    ProjectId = project.Id
                },
                cancellationToken);

            scanned += batch.Length;
            progressTracker.Advance(projectId, scanned);

            if (!scan.IsSuccess)
            {
                continue;
            }

            foreach (var found in GlossaryScanPrompt.ReadAnswer(scan.Value!.Text))
            {
                var term = TermMatch.Normalize(found.Term);

                if (term is null)
                {
                    continue;
                }

                if (byTerm.TryGetValue(term, out var known))
                {
                    // First non-empty note wins: a later scan never overwrites one already earned, and
                    // byTerm is kept pointing at the object still in the list so a third scan finds it.
                    if (string.IsNullOrWhiteSpace(known.Note) && !string.IsNullOrWhiteSpace(found.Note))
                    {
                        var updated = known with { Note = found.Note };
                        candidates[candidates.IndexOf(known)] = updated;
                        byTerm[term] = updated;
                    }

                    continue;
                }

                if (storedTerms.Contains(term))
                {
                    continue;
                }

                var links = chainSources.Count(source => TermMatch.CountStrict(source, found.Term) > 0);

                if (links == 0)
                {
                    continue;
                }

                var added = new GlossaryCandidate(
                    found.Term,
                    links,
                    GlossaryCandidates.Snippets(chainSources, found.Term),
                    found.Note);

                candidates.Add(added);
                byTerm[term] = added;
            }
        }
    }

    // What the model was told to translate, not what it said: only a term from the offered list gets a
    // row, so a model that answers with terms it finds in itself cannot fill the Glossary with them.
    // A proposal that collides with an approved term is dropped rather than merged — the rendering a
    // person vouched for is not amended by a guess.
    private static int Merge(
        List<GlossaryEntry> stored,
        IEnumerable<GlossaryEntry> answered,
        IReadOnlyList<GlossaryCandidate> candidates)
    {
        var offered = TermsOf(candidates);
        var approved = TermsOf(stored.Where(entry => entry.Approved));

        // A scanned candidate carries what the Map pass learned about the term; it rides into the
        // stored row as its Note, the first one written for a term being the one kept (ADR 0010).
        var notes = NotesByTerm(candidates);

        var changed = 0;

        foreach (var proposal in answered)
        {
            var term = TermMatch.Normalize(proposal.Term);

            if (term is null || approved.Contains(term) || !offered.Contains(term))
            {
                continue;
            }

            var position = stored.FindIndex(
                entry => string.Equals(entry.Term, proposal.Term, StringComparison.OrdinalIgnoreCase));

            if (position >= 0)
            {
                // The same proposal twice in one run adds its variant to the row already there.
                var existing = stored[position];

                stored[position] = existing with
                {
                    Approved = false,
                    Renderings = existing.Renderings
                        .Concat(proposal.Renderings)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList(),
                    Note = existing.Note ?? notes.GetValueOrDefault(term)
                };

                changed += 1;
                continue;
            }

            stored.Add(proposal with { Note = notes.GetValueOrDefault(term) });
            changed += 1;
        }

        return changed;
    }

    private static HashSet<string> TermsOf(IEnumerable<GlossaryEntry> entries) => TermsOf(
        entries.Select(entry => entry.Term));

    private static Dictionary<string, string?> NotesByTerm(IEnumerable<GlossaryCandidate> candidates)
    {
        var notes = new Dictionary<string, string?>(StringComparer.Ordinal);

        foreach (var candidate in candidates)
        {
            var term = TermMatch.Normalize(candidate.Term);

            if (term is not null && !string.IsNullOrWhiteSpace(candidate.Note))
            {
                notes[term] = candidate.Note;
            }
        }

        return notes;
    }

    private static HashSet<string> TermsOf(IEnumerable<GlossaryCandidate> candidates) => TermsOf(
        candidates.Select(candidate => candidate.Term));

    private static HashSet<string> TermsOf(IEnumerable<string?> terms)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);

        foreach (var term in terms)
        {
            var normalized = TermMatch.Normalize(term);

            if (normalized is not null)
            {
                set.Add(normalized);
            }
        }

        return set;
    }
}
