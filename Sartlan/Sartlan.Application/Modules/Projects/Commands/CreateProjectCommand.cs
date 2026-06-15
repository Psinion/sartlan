using System.ComponentModel.DataAnnotations;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Modules.Projects.Commands;

public record CreateProjectCommand : ICommand<OperationResult<ProjectDto>>
{
    [Required]
    [StringLength(64)] 
    public string Title { get; init; } = "";
}