using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Providers;
using Sartlan.Application.DTOs.Providers;
using Sartlan.Application.Mappings.Providers;
using Sartlan.Application.Modules.Providers.Commands;
using Sartlan.Application.Modules.Providers.Commands.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Domain.Entities.Providers;

namespace Sartlan.Data.EF.Access.Handlers.Providers.Commands;

public class UpdateProviderHandler : IUpdateProviderHandler
{
    private readonly IUnitOfWork unitOfWork;
    private readonly IProvidersRepository providersRepository;

    public UpdateProviderHandler(IUnitOfWork unitOfWork, IProvidersRepository providersRepository)
    {
        this.unitOfWork = unitOfWork;
        this.providersRepository = providersRepository;
    }

    public async Task<OperationResult<ProviderDto>> Handle(
        UpdateProviderCommand request,
        CancellationToken cancellationToken = default)
    {
        var apiUrl = request.ApiUrl.Trim().TrimEnd('/');

        if (string.IsNullOrWhiteSpace(apiUrl))
        {
            return OperationError.Failure("empty_url", "Адрес сервера не может быть пустым");
        }

        if (!request.HasParametersInRange())
        {
            return OperationError.Failure("invalid_parameters", "Параметры модели вне допустимого диапазона");
        }

        var parameters = request.ToModelParameters();
        var contextTailBudgetChars = request.ContextTailBudgetChars ?? Provider.DefaultContextTailBudgetChars;
        var glossaryScanBatchSize = request.GlossaryScanBatchSize ?? Provider.DefaultGlossaryScanBatchSize;

        var providers = await providersRepository.GetAllAsync(cancellationToken);

        var provider = providers.FirstOrDefault(stored => stored.Type == request.Type);

        if (provider == null)
        {
            // The first provider the user configures becomes the one translations use.
            provider = await providersRepository.CreateAsync(Provider.Configure(
                request.Type,
                apiUrl,
                request.Model,
                parameters,
                contextTailBudgetChars,
                glossaryScanBatchSize,
                providers.Count == 0), cancellationToken);
        }
        else
        {
            provider.Reconfigure(apiUrl, request.Model, parameters, contextTailBudgetChars, glossaryScanBatchSize);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return provider.ToDto();
    }
}
