using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Queries.Handlers;

public interface IGetCurrentTranslationRunHandler : IQueryHandler<GetCurrentTranslationRunQuery, OperationResult<TranslationRunDto>>
{
}
