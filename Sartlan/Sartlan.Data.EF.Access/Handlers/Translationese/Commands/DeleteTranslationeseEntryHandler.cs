using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Translationese;
using Sartlan.Application.Modules.Translationese.Commands;
using Sartlan.Application.Modules.Translationese.Commands.Handlers;
using Sartlan.Application.OperationResults;

namespace Sartlan.Data.EF.Access.Handlers.Translationese.Commands;

public class DeleteTranslationeseEntryHandler : IDeleteTranslationeseEntryHandler
{
    private readonly IUnitOfWork unitOfWork;
    private readonly ITranslationeseRepository translationeseRepository;

    public DeleteTranslationeseEntryHandler(
        IUnitOfWork unitOfWork,
        ITranslationeseRepository translationeseRepository)
    {
        this.unitOfWork = unitOfWork;
        this.translationeseRepository = translationeseRepository;
    }

    public async Task<OperationResult> Handle(
        DeleteTranslationeseEntryCommand request,
        CancellationToken cancellationToken = default)
    {
        var entry = await translationeseRepository.GetByIdAsync(request.Id, cancellationToken);

        if (entry is null)
        {
            return new OperationResult(OperationError.NotFound());
        }

        translationeseRepository.RemoveAsync(entry, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new OperationResult();
    }
}
