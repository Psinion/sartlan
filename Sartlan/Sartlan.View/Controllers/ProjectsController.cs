using Microsoft.AspNetCore.Mvc;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Modules.Projects.Queries;
using Sartlan.Application.Modules.Projects.Queries.Handlers;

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
}