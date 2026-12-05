using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Projects;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Mappings.Projects;
using Sartlan.Application.Modules.Projects.Commands;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.OperationResults;

namespace Sartlan.Data.EF.Access.Handlers.Projects.Commands;

// Dismissing changes only whether a person has looked at the Verdict: the findings stay on the
// ChainLink and the Translation is left exactly as it is.
public class DismissVerdictHandler : IDismissVerdictHandler
{
    private readonly IUnitOfWork unitOfWork;
    private readonly IChainLinksRepository chainLinksRepository;

    public DismissVerdictHandler(IUnitOfWork unitOfWork, IChainLinksRepository chainLinksRepository)
    {
        this.unitOfWork = unitOfWork;
        this.chainLinksRepository = chainLinksRepository;
    }

    public async Task<OperationResult<ChainLinkDto>> Handle(
        DismissVerdictCommand request,
        CancellationToken cancellationToken = default)
    {
        var chainLink = await chainLinksRepository.GetChainLinkAsync(request.ChainLinkId, cancellationToken);

        if (chainLink == null)
        {
            return OperationError.NotFound("not_found", "Not found such chain link");
        }

        // Nothing to answer for while the link carries no findings.
        if (string.IsNullOrWhiteSpace(chainLink.Verdict))
        {
            return chainLink.ToDto();
        }

        chainLink.IsReviewed = request.Dismissed;
        chainLink.UpdatedAt = DateTime.UtcNow;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return chainLink.ToDto();
    }
}
