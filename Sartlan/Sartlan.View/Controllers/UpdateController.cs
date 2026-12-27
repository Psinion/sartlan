using Microsoft.AspNetCore.Mvc;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Updates;
using Sartlan.Application.Modules.Updates.Commands;
using Sartlan.Application.Modules.Updates.Commands.Handlers;
using Sartlan.Application.Modules.Updates.Queries;
using Sartlan.Application.Modules.Updates.Queries.Handlers;

namespace Sartlan.View.Controllers;

// Self-update from GitVerse (docs/adr/0018): read where the service stands, start an update run.
// Only the button is exposed — the update itself happens in a one-shot container that outlives
// this process.
[Route("api/[controller]")]
[ApiController]
public class UpdateController : ControllerBase
{
    private readonly IHandlerFactory handlerFactory;

    public UpdateController(IHandlerFactory handlerFactory)
    {
        this.handlerFactory = handlerFactory;
    }

    [HttpGet]
    public async Task<ActionResult<UpdateStatusDto>> GetStatus()
    {
        var handler = handlerFactory.GetHandler<IGetUpdateStatusHandler>();

        var response = await handler.Handle(new GetUpdateStatusQuery(), HttpContext.RequestAborted);

        return Ok(response.Value);
    }

    [HttpPost]
    public async Task<ActionResult<UpdateRunDto>> Start(StartUpdateCommand request)
    {
        var handler = handlerFactory.GetHandler<IStartUpdateHandler>();

        var response = await handler.Handle(request, HttpContext.RequestAborted);

        return response.IsSuccess ? Ok(response.Value) : BadRequest(response.Error);
    }
}
