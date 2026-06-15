using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Data.Services.Projects;

public interface IProjectsService : IDisposable
{
    Task<OperationResult<List<ProjectCompactDto>>> GetProjectsListAsync();
}