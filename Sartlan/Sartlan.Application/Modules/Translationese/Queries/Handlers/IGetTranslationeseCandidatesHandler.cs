using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Translationese;
using Sartlan.Application.Modules.Translationese.Queries;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Translationese.Queries.Handlers;

public interface IGetTranslationeseCandidatesHandler : IQueryHandler<GetTranslationeseCandidatesQuery, OperationResult<List<TranslationeseCandidateDto>>>
{
}
