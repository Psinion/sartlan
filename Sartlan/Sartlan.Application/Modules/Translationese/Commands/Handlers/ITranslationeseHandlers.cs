using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Translationese;
using Sartlan.Application.Modules.Translationese.Commands;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Translationese.Commands.Handlers;

public interface ICreateTranslationeseEntryHandler : ICommandHandler<CreateTranslationeseEntryCommand, OperationResult<TranslationeseEntryDto>>
{
}

public interface IUpdateTranslationeseEntryHandler : ICommandHandler<UpdateTranslationeseEntryCommand, OperationResult<TranslationeseEntryDto>>
{
}

public interface IDeleteTranslationeseEntryHandler : ICommandHandler<DeleteTranslationeseEntryCommand, OperationResult>
{
}
