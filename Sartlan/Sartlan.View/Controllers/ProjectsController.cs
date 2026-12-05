using Microsoft.AspNetCore.Mvc;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Modules.Projects.Commands;
using Sartlan.Application.Modules.Projects.Commands.Handlers;
using Sartlan.Application.Modules.Projects.Queries;
using Sartlan.Application.Modules.Projects.Queries.Handlers;
using Sartlan.Application.OperationResults.Enums;

namespace Sartlan.View.Controllers;

[Route("api/[controller]")]
[ApiController]
public class ProjectsController : ControllerBase
{
    private readonly IHandlerFactory handlerFactory;
    
    public ProjectsController(IHandlerFactory handlerFactory)
    {
        this.handlerFactory = handlerFactory;
    }
    
    [HttpGet]
    [Route("list")]
    public async Task<ActionResult<ProjectCompactDto>> GetCompactProjectsList()
    {
        var handler = handlerFactory.GetHandler<IGetCompactProjectsHandler>();
        
        var response = await handler.Handle(new GetCompactProjectsQuery());
        
        return Ok(response.Value);
    }
    
    [HttpGet("{projectId}")]
    public async Task<ActionResult<ProjectCompactDto>> GetProject(int projectId)
    {
        var handler = handlerFactory.GetHandler<IGetProjectHandler>();
        
        var response = await handler.Handle(new GetProjectQuery(projectId));
        
        if (response.Error.ErrorType == ErrorType.NotFound)
        {
            return NotFound(response.Error);
        }
        
        return Ok(response.Value);
    }
    
    [HttpPost]
    public async Task<ActionResult<ProjectCompactDto>> CreateProject(CreateProjectCommand request)
    {
        var handler = handlerFactory.GetHandler<ICreateProjectHandler>();
        
        var response = await handler.Handle(request);
        
        return Ok(response.Value);
    }
    
    [HttpPut("{projectId}")]
    public async Task<ActionResult<ProjectCompactDto>> UpdateProject(long projectId, UpdateProjectCommand request)
    {
        request.Id = projectId;
        
        var handler = handlerFactory.GetHandler<IUpdateProjectHandler>();
        
        var response = await handler.Handle(request);
        
        return Ok(response.Value);
    }
    
    // Terms this Project's Chain keeps repeating, offered as a Glossary nobody wrote. They are stored
    // unapproved: nothing about them binds the model or the checks until a person confirms them here.
    [HttpPost("{projectId}/glossary/propose")]
    public async Task<ActionResult<ProjectCompactDto>> ProposeGlossaryEntries(long projectId)
    {
        var handler = handlerFactory.GetHandler<IProposeGlossaryEntriesHandler>();
        
        var response = await handler.Handle(
            new ProposeGlossaryEntriesCommand { ProjectId = projectId },
            HttpContext.RequestAborted);
        
        if (response.Error.ErrorType == ErrorType.NotFound)
        {
            return NotFound(response.Error);
        }
        
        if (!response.IsSuccess)
        {
            return BadRequest(response.Error);
        }
        
        return Ok(response.Value);
    }
}