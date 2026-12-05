using Sartlan.Application.Data.Providers;
using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.Data.Repositories.Providers;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Glossary;
using Sartlan.Application.Mappings.Projects;
using Sartlan.Application.Modules.Projects.Commands;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Application.Prompting;
using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Commands;

// Fills in the Glossary a person never got around to writing: terms the Chain repeats are found by
// code, the model only says how they should read, and every answer is stored as a proposal that binds
// nobody until someone confirms it in the Project's settings.
public class ProposeGlossaryEntriesHandler : IProposeGlossaryEntriesHandler
{
    private readonly IUnitOfWork unitOfWork;
    private readonly IProjectsRepository projectsRepository;
    private readonly IProvidersRepository providersRepository;
    private readonly ILLMClientFactory llmClientFactory;

    public ProposeGlossaryEntriesHandler(
        IUnitOfWork unitOfWork,
        IProjectsRepository projectsRepository,
        IProvidersRepository providersRepository,
        ILLMClientFactory llmClientFactory)
    {
        this.unitOfWork = unitOfWork;
        this.projectsRepository = projectsRepository;
        this.providersRepository = providersRepository;
        this.llmClientFactory = llmClientFactory;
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

        // Terms are chosen over the whole Chain at once: a term that appears twice is worth a row, and
        // whether it appears twice is a question about the whole text, not about one link.
        var candidates = GlossaryCandidates.Find(
            project.ChainLinks.OrderBy(link => link.OrderIndex).Select(link => link.Original),
            stored);

        if (candidates.Count == 0)
        {
            return OperationError.Failure(
                "no_candidates",
                "В тексте не нашлось повторяющихся терминов, которые стоило бы внести в глоссарий");
        }

        var answered = new List<GlossaryEntry>();

        foreach (var batch in candidates.Chunk(GlossaryProposalPrompt.CandidatesPerRequest))
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            var answer = await client.Value!.CompleteAsync(
                new LlmCompletionRequest(
                    provider.Type,
                    provider.ApiUrl,
                    provider.Model,
                    GlossaryProposalPrompt.Build(batch, project.SystemPrompt),
                    // Never Thinking: an answer to read line by line has to stay line by line.
                    provider.Parameters with { Thinking = false }),
                cancellationToken);

            if (answer.IsSuccess)
            {
                answered.AddRange(GlossaryProposalPrompt.ReadAnswer(answer.Value!.Text));
            }
        }

        var added = Merge(stored, answered, candidates);

        if (added == 0)
        {
            return OperationError.Failure("no_proposals", "Модель не предложила ни одного варианта");
        }

        project.Glossary = GlossaryText.Write(stored);

        projectsRepository.Update(project);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return project.ToDto();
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
                        .ToList()
                };

                changed += 1;
                continue;
            }

            stored.Add(proposal);
            changed += 1;
        }

        return changed;
    }

    private static HashSet<string> TermsOf(IEnumerable<GlossaryEntry> entries) => TermsOf(
        entries.Select(entry => entry.Term));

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
