using Microsoft.AspNetCore.Mvc;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Projects;
using Sartlan.Application.Modules.Projects.Commands;
using Sartlan.Application.Modules.Projects.Commands.Handlers;

namespace Sartlan.View.Controllers;

[Route("api/[controller]")]
[ApiController]
public class ChainLinksController : ControllerBase
{
    private readonly IHandlerFactory handlerFactory;
    
    public ChainLinksController(IHandlerFactory handlerFactory)
    {
        this.handlerFactory = handlerFactory;
    }
    
    [HttpPost]
    public async Task<ActionResult<ChainLinkDto>> CreateChainLink(CreateChainLinkCommand request)
    {
        var handler = handlerFactory.GetHandler<ICreateChainLinkHandler>();
        
        var response = await handler.Handle(request);
        
        return Ok(response.Value);
    }
}