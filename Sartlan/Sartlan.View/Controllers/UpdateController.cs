using Microsoft.AspNetCore.Mvc;
using Sartlan.Application.Data;
using Sartlan.Application.DTOs.Updates;
using Sartlan.Application.Modules.Updates.Commands;
using Sartlan.Application.Modules.Updates.Commands.Handlers;
using Sartlan.Application.Modules.Updates.Queries;
using Sartlan.Application.Modules.Updates.Queries.Handlers;

namespace Sartlan.View.Controllers;

// Self-update from GitVerse (docs/adr/0018): read where the service stands, ask the branch what
// it has on top, start an update run. Only the buttons are exposed — the reading and the
// rebuilding itself happen in one-shot containers that outlive any single request.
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

    // Runs the updater image in check mode and answers the refreshed status; seconds, not a build.
    [HttpPost("check")]
    public async Task<ActionResult<UpdateStatusDto>> Check()
    {
        var handler = handlerFactory.GetHandler<ICheckUpdateHandler>();

        var response = await handler.Handle(new CheckUpdateCommand(), HttpContext.RequestAborted);

        return response.IsSuccess ? Ok(response.Value) : BadRequest(response.Error);
    }

    [HttpPost]
    public async Task<ActionResult<UpdateRunDto>> Start(StartUpdateCommand request)
    {
        var handler = handlerFactory.GetHandler<IStartUpdateHandler>();

        var response = await handler.Handle(request, HttpContext.RequestAborted);

        return response.IsSuccess ? Ok(response.Value) : BadRequest(response.Error);
    }
}
