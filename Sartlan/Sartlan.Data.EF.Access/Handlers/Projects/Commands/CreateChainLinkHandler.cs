using Microsoft.EntityFrameworkCore;
using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Mappings.Projects;
using Sartlan.Application.Modules.Projects.Commands;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Entities.Projects;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Commands;

public class CreateChainLinkHandler : ICreateChainLinkHandler
{
    private readonly IUnitOfWork unitOfWork;
    private readonly IProjectsRepository projectsRepository;
    private readonly IChainLinksRepository chainLinksRepository;
    
    public CreateChainLinkHandler(
        IUnitOfWork unitOfWork, 
        IProjectsRepository projectsRepository, 
        IChainLinksRepository chainLinksRepository)
    {
        this.unitOfWork = unitOfWork;
        this.chainLinksRepository = chainLinksRepository;
        this.projectsRepository = projectsRepository;
    }

    public async Task<OperationResult<ChainLinkDto>> Handle(CreateChainLinkCommand request, CancellationToken cancellationToken = default)
    {
        var project = await projectsRepository.GetProjectsReadonly().FirstOrDefaultAsync(p => p.Id == request.ProjectId, cancellationToken);
        if (project == null)
        {
            return OperationError.NotFound("Not found such project");
        }
        
        var chainLink = new ChainLink()
        {
            ProjectId = project.Id,
            OrderIndex =  request.OrderIndex,
            Original =  request.Original,
            Translate =  request.Translate,
            Status = request.Status,
            CreatedAt = DateTime.UtcNow
        };

        var newChainLink = await chainLinksRepository.CreateAsync(chainLink, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return newChainLink.ToDto();
    }
}