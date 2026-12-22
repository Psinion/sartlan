using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Commands.Handlers;

public interface IStartTranslationRunHandler : ICommandHandler<StartTranslationRunCommand, OperationResult<TranslationRunDto>>
{
}
