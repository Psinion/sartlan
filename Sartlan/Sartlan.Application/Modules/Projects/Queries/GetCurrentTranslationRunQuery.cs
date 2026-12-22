using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Queries;

public record GetCurrentTranslationRunQuery : IQuery<OperationResult<TranslationRunDto>>
{
    public long ProjectId { get; init; }
    
    public GetCurrentTranslationRunQuery(long projectId)
    {
        ProjectId = projectId;
    }
}
