using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Modules.Projects.Commands;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Entities.Projects;
using Sartlan.Domain.Enums;
using LangChain.Splitters.Text;
using Sartlan.Application.QueryObjects.Projects;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Commands;

public class DivideTextToChainLinksHandler : IDivideTextToChainLinksHandler
{
    // A ChainLink is allowed to be shorter than this; exceeding it is what matters.
    private const int ChunkSizeChars = 2000;

    // Paragraph first, then a sentence end, then a clause, then a word; the empty separator is the
    // last resort for text that has neither paragraphs nor sentences.
    private static readonly string[] Separators =
    [
        "\n\n", "\n", ". ", "! ", "? ", "; ", ", ", " ", ""
    ];

    private readonly IUnitOfWork unitOfWork;
    private readonly IProjectsRepository projectsRepository;
    private readonly IChainLinksRepository chainLinksRepository;
    
    private readonly RecursiveCharacterTextSplitter characterTextSplitter;
    
    public DivideTextToChainLinksHandler(
        IUnitOfWork unitOfWork, 
        IProjectsRepository projectsRepository, 
        IChainLinksRepository chainLinksRepository)
    {
        this.unitOfWork = unitOfWork;
        this.chainLinksRepository = chainLinksRepository;
        this.projectsRepository = projectsRepository;

        // Cutting mid-sentence is what makes a model mistranslate a chunk, so 2000 is a target and
        // not a hard cut; the chunk overlap stays zero because the Context Tail carries the link
        // before instead of repeating part of it.
        characterTextSplitter = new RecursiveCharacterTextSplitter(
            separators: Separators,
            chunkSize: ChunkSizeChars,
            chunkOverlap: 0);
    }

    public async Task<OperationResult<List<ChainLinkDto>>> Handle(DivideTextToChainLinksCommand request, CancellationToken cancellationToken = default)
    {
        var project = await projectsRepository.GetProjectWithChainLinks(request.ProjectId, cancellationToken);
        if (project == null)
        {
            return OperationError.NotFound("Not found such project");
        }
        
        project.ChainLinks.ForEach(chainLink => chainLinksRepository.Delete(chainLink));
        
        var chunks = characterTextSplitter.SplitText(request.Text);

        var chainLinks = new List<ChainLink>();
        
        for (int i = 0; i < chunks.Count; i++)
        {
            var chainLink = new ChainLink()
            {
                ProjectId = project.Id,
                OrderIndex = i,
                Original = chunks[i],
                Translate = null,
                Status = ChainLinkStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };
            chainLinks.Add(chainLink);
            
            await chainLinksRepository.CreateAsync(chainLink, cancellationToken);
        }
        
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return chainLinks.MapChainLinkToDtos();
    }
}