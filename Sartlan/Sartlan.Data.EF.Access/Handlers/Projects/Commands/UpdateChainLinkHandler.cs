using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Mappings.Projects;
using Sartlan.Application.Modules.Projects.Commands;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.OperationResults;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Commands;

public class UpdateChainLinkHandler : IUpdateChainLinkHandler
{
    private readonly IUnitOfWork unitOfWork;
    private readonly IChainLinksRepository chainLinksRepository;
    
    public UpdateChainLinkHandler(
        IUnitOfWork unitOfWork, 
        IChainLinksRepository chainLinksRepository)
    {
        this.unitOfWork = unitOfWork;
        this.chainLinksRepository = chainLinksRepository;
    }

    public async Task<OperationResult<ChainLinkDto>> Handle(UpdateChainLinkCommand request, CancellationToken cancellationToken = default)
    {
        var chain = await chainLinksRepository.GetChainLinkAsync(request.Id, cancellationToken);

        if (chain == null)
        {
            return OperationError.NotFound();
        }
        
        chain.OrderIndex = request.OrderIndex;
        chain.Original = request.Original;
        chain.Translate = request.Translate;
        chain.Status = request.Status;
        chain.Duration = request.Duration;
        
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return chain.ToDto();
    }
}