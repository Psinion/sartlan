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

        characterTextSplitter = new RecursiveCharacterTextSplitter(chunkSize: 2000, chunkOverlap: 0);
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