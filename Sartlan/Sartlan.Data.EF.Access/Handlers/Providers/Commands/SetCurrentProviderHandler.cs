using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Providers;
using Sartlan.Application.DTOs.Providers;
using Sartlan.Application.Mappings.Providers;
using Sartlan.Application.Modules.Providers.Commands;
using Sartlan.Application.Modules.Providers.Commands.Handlers;
using Sartlan.Application.OperationResults;

namespace Sartlan.Data.EF.Access.Handlers.Providers.Commands;

public class SetCurrentProviderHandler : ISetCurrentProviderHandler
{
    private readonly IUnitOfWork unitOfWork;
    private readonly IProvidersRepository providersRepository;

    public SetCurrentProviderHandler(IUnitOfWork unitOfWork, IProvidersRepository providersRepository)
    {
        this.unitOfWork = unitOfWork;
        this.providersRepository = providersRepository;
    }

    public async Task<OperationResult<ProviderDto>> Handle(
        SetCurrentProviderCommand request,
        CancellationToken cancellationToken = default)
    {
        var providers = await providersRepository.GetAllAsync(cancellationToken);

        var target = providers.FirstOrDefault(provider => provider.Type == request.Type);

        if (target == null)
        {
            return OperationError.NotFound("not_found", "Такой провайдер ещё не настроен");
        }

        foreach (var provider in providers)
        {
            if (provider != target)
            {
                provider.StepAside();
            }
        }

        target.MakeCurrent();

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return target.ToDto();
    }
}
